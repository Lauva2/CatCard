using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCard
{
    // Keep only the seed and original actions for each stage. Selected cards,
    // screen positions and intermediate scores are reconstructed when viewed.
    [Serializable]
    internal sealed class ReplayBook
    {
        internal const int Capacity = 5;
        [SerializeField] private List<ReplayRun> runs = new List<ReplayRun>();

        // A newly dealt hand already has an order, but is not a replay yet.
        private int Offset => runs.Count > 0 && runs[0].Steps == 0 ? 1 : 0;
        internal int Count => runs.Count - Offset;
        internal ReplayRun Latest => runs.Count > 0 && Offset == 0 ? runs[0] : null;
        internal ReplayRun this[int index] => runs[index + Offset];

        internal void Restore(RoundSave checkpoint, int[] order, HandSort sorting)
        {
            runs ??= new List<ReplayRun>();
            if (runs.Count > Capacity + 1) runs.RemoveRange(Capacity + 1, runs.Count - Capacity - 1);
            // Damage in an optional past run must not invalidate a usable save.
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                var run = runs[i];
                if (run == null || !run.Validate() || i > 0 && run.Steps == 0) runs.RemoveAt(i);
            }
            if (Count > Capacity) runs.RemoveAt(runs.Count - 1);
            // Saves predating the history contain only their current stage.
            if (RummyRound.TryRestore(checkpoint, out var round)) Remember(round, order, sorting);
        }

        internal void Remember(RummyRound round, IReadOnlyList<int> order, HandSort sorting)
        {
            var current = runs.Count == 0 ? null : runs[0];
            if (current == null || !current.Continues(round))
            {
                if (current != null && current.Steps == 0) runs.RemoveAt(0);
                current = new ReplayRun(current, round);
                runs.Insert(0, current);
            }
            current.Record(round, order, sorting);
            if (Count > Capacity) runs.RemoveAt(runs.Count - 1);
        }
    }

    [Serializable]
    internal sealed class ReplayRun
    {
        [SerializeField] private long started;
        [SerializeField] private List<ReplayStage> stages = new List<ReplayStage>();
        private ReplayStage Last => stages[stages.Count - 1];
        internal int Stage => Last.End.Stage;
        internal RoundStatus Status => Last.Status;
        internal int Score => Last.End.Score;
        internal int TotalScore { get; private set; }
        internal DateTime? Started => started == 0 ? (DateTime?)null :
            new DateTime(started, DateTimeKind.Utc).ToLocalTime();
        internal int Steps { get; private set; }
        internal int Best { get; private set; }

        internal ReplayRun(ReplayRun previous, RummyRound round)
        {
            // An older save imported partway through play has no start date.
            if (round.ActionCount == 0) started = DateTime.UtcNow.Ticks;
            // A retry branches from the last successful stage. The completed
            // prefix is immutable, and the abandoned attempt stays available.
            if (previous == null || previous.Stage != round.Stage || !round.SameDeal(previous.Last.End)) return;
            for (int i = 0; i + 1 < previous.stages.Count; i++) stages.Add(previous.stages[i]);
        }

        internal bool Continues(RummyRound round)
        {
            if (!round.SameDeal(Last.End)) return false;
            if (round.Stage == Stage + 1) return Status == RoundStatus.Passed;
            return round.Stage == Stage && round.Follows(Last.End.Actions);
        }

        internal void Record(RummyRound round, IReadOnlyList<int> order, HandSort sorting)
        {
            if (stages.Count == 0 || Stage != round.Stage) stages.Add(new ReplayStage());
            if (Last.Record(round, order, sorting)) Summarize();
        }

        internal bool Validate()
        {
            if (started < 0 || started > DateTime.MaxValue.Ticks || stages == null ||
                stages.Count == 0 || stages.Count > RummyRound.Locations.Length) return false;
            ReplayStage previous = null;
            foreach (var stage in stages)
            {
                if (stage == null || !RummyRound.TryRestore(stage.End, out var round)) return false;
                if (previous != null && (previous.Status != RoundStatus.Passed ||
                    round.Stage != previous.End.Stage + 1 || !round.SameDeal(previous.End))) return false;
                stage.Restore(round);
                previous = stage;
            }
            Summarize();
            return true;
        }

        private void Summarize()
        {
            Best = 0;
            Steps = 0;
            TotalScore = 0;
            foreach (var stage in stages)
            {
                Best = Math.Max(stage.Best, Best);
                Steps += stage.End.Actions.Length;
                TotalScore += stage.End.Score;
            }
        }

        // Results request the best hand of their stage. The archive requests
        // the highest hand of the entire run, keeping the earliest tie.
        internal ReplaySession Open(bool bestOnly, int stage = -1)
        {
            if (Steps == 0) return null;
            if (!bestOnly) return new ReplaySession(stages.ToArray(), 0, Steps + stages.Count - 1);
            foreach (var item in stages)
            {
                if (item.Best == 0 || (stage < 0 ? item.Best != Best : item.End.Stage != stage)) continue;
                var probe = RummyRound.ReplayOpening(item.End);
                for (int i = 0; i < item.End.Actions.Length; i++)
                {
                    if (!probe.ApplyRecorded(item.End.Actions[i])) return null;
                    if (probe.BestScore == item.Best)
                        return new ReplaySession(new[] { item }, i, i + 1, bestOnly: true);
                }
            }
            return null;
        }
    }

    [Serializable]
    internal sealed class ReplayStage
    {
        [SerializeField] private RoundSave end;
        [SerializeField] private int[] orders;
        internal RoundSave End => end;
        internal int Best { get; private set; }
        internal RoundStatus Status { get; private set; }

        internal void Restore(RummyRound round)
        {
            Best = round.BestScore;
            Status = round.Status;
            if (orders == null || orders.Length != end.Actions.Length + 1) orders = new int[end.Actions.Length + 1];
        }

        internal bool Record(RummyRound round, IReadOnlyList<int> order, HandSort sorting)
        {
            bool changed = end == null || end.Actions.Length != round.ActionCount;
            if (changed)
            {
                end = round.Capture();
                end.Selected = 0;
                Array.Resize(ref orders, end.Actions.Length + 1);
                Restore(round);
            }
            orders[end.Actions.Length] = EncodeOrder(round.Hand, order, sorting);
            return changed;
        }

        // Hand slots fit in three bits each. One integer per step keeps the
        // full display order without saving the same eight IDs over and over.
        private static int EncodeOrder(List<int> hand, IReadOnlyList<int> order, HandSort sorting)
        {
            if (order == null || order.Count != hand.Count || sorting < HandSort.Manual || sorting > HandSort.Suit)
                return 0;
            int packed = (int)sorting + 1;
            int seen = 0;
            for (int i = 0; i < order.Count; i++)
            {
                int slot = hand.IndexOf(order[i]);
                if (slot < 0 || (seen & (1 << slot)) != 0) return 0;
                seen |= 1 << slot;
                packed = (packed << 3) | slot;
            }
            return packed;
        }

        internal HandSort ReadOrder(int step, List<int> hand, out int[] order)
        {
            order = null;
            int packed = orders[step], seen = 0;
            if (packed <= 0) return HandSort.Manual;
            var ids = new int[hand.Count];
            for (int i = hand.Count - 1; i >= 0; i--)
            {
                int slot = packed & 7;
                if (slot >= hand.Count || (seen & (1 << slot)) != 0) return HandSort.Manual;
                ids[i] = hand[slot];
                seen |= 1 << slot;
                packed >>= 3;
            }
            if (packed <= 0 || packed > (int)HandSort.Suit + 1) return HandSort.Manual;
            order = ids;
            return (HandSort)(packed - 1);
        }
    }
}
