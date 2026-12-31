namespace CatCard
{
    // Only take a fresh board from a validated stage. Both automatic and
    // directed turns go through the same decoder as loading a checkpoint.
    public sealed partial class RummyRound
    {
        internal int ActionCount => actions.Count;
        internal static RummyRound ReplayOpening(RoundSave save) => new RummyRound(save.Seeds, save.Stage);
        internal bool ApplyRecorded(int action) => Replay(action);

        internal bool SameDeal(RoundSave save)
        {
            for (int i = 0; i < seeds.Length; i++) if (save.Seeds[i] != seeds[i]) return false;
            return true;
        }

        internal bool Follows(int[] prefix)
        {
            if (prefix.Length > actions.Count) return false;
            for (int i = 0; i < prefix.Length; i++) if (prefix[i] != actions[i]) return false;
            return true;
        }
    }

    internal sealed class ReplaySession
    {
        private readonly ReplayStage[] stages;
        private readonly int first, last;
        private readonly bool bestOnly;
        private int stage, step, cursor;
        private ReplayStage Current => stages[stage];
        private int[] Actions => Current.End.Actions;

        internal RummyRound Round { get; private set; }
        internal HandSort Sorting { get; private set; }
        internal int[] Order { get; private set; }
        internal bool Playing { get; set; } = true;
        internal float Speed { get; set; } = 1;
        internal int Position => cursor - first;
        internal int Length => last - first;
        internal bool HasPrevious => cursor > first;
        internal bool HasNext => cursor < last;
        internal bool NextStage => HasNext && step == Actions.Length;

        private int Next => !HasNext || NextStage ? 0 : Actions[step];
        private int NextPair => (Next >> RummyRound.HandSize) - 1;
        internal int NextMask => Next < 0 ? -Next : Next & ((1 << RummyRound.HandSize) - 1);
        internal int NextDrag => NextPair < 0 ? -1 : NextPair / RummyRules.DeckSize;
        internal int NextTarget => NextPair < 0 ? -1 : NextPair % RummyRules.DeckSize;
        internal bool NextIsSwap => HasNext && !NextStage && Next <= 0;
        internal string Label
        {
            get
            {
                if (bestOnly) return "最佳一手";
                if (!HasPrevious) return "起手";
                if (step == 0) return "开局";
                int action = Actions[step - 1];
                if (action == 0) return "重抽";
                if (action < 0) return "换牌";
                return action >> RummyRound.HandSize > 0 ? "指定同组" : "出牌";
            }
        }

        internal ReplaySession(ReplayStage[] stages, int first, int last, bool bestOnly = false)
        {
            this.stages = stages;
            this.first = first;
            this.last = last;
            this.bestOnly = bestOnly;
            Restart();
        }

        private void ReadOrder()
        {
            Sorting = Current.ReadOrder(step, Round.Hand, out var order);
            Order = order;
        }

        // Rebuild the destination stage only. A seek crosses at most seven
        // actions, even when stepping back at the end of a three-stage run.
        private bool Seek(int position)
        {
            int target = 0, count = position;
            while (count > stages[target].End.Actions.Length)
                count -= stages[target++].End.Actions.Length + 1;
            var end = stages[target].End;
            var board = RummyRound.ReplayOpening(end);
            for (int i = 0; i < count; i++) if (!board.ApplyRecorded(end.Actions[i])) return false;
            cursor = position;
            step = count;
            stage = target;
            Round = board;
            ReadOrder();
            return true;
        }

        internal bool Restart() => Seek(first);
        internal bool Back() => HasPrevious && Seek(cursor - 1);

        // Ordinary forward steps keep the current round instance so the table
        // can animate the transition from the actual previous card positions.
        internal bool Forward()
        {
            if (!HasNext) return false;
            if (NextStage)
            {
                if (!Seek(cursor + 1)) return false;
            }
            else
            {
                if (!Round.ApplyRecorded(Next)) return false;
                step++;
                cursor++;
                ReadOrder();
            }
            if (!HasNext) Playing = false;
            return true;
        }
    }
}
