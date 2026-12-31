using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CatCard
{
    // Lifetime totals and the checkpoint are committed together. Replaying a
    // checkpoint only rebuilds the round, it never goes through RecordPlay.
    [Serializable]
    internal sealed class PlayerProgress
    {
        private const int Version = 1;
        private const string FileName = "catcard-v1.json";
        [SerializeField] private int version = Version;
        [SerializeField] private bool started, hasRound;
        [SerializeField] private int lastOpening = -1;
        [SerializeField] private RoundSave checkpoint;
        [SerializeField] private ReplayBook replays;
        [SerializeField] private CollectionProgress collection;
        internal ReplayBook Replays => replays ??= new ReplayBook();
        internal CollectionProgress Collection => collection ??= new CollectionProgress();
        public int[] Order;
        public HandSort Sorting;
        public int BestStage, BestHand, BestFactor;
        public int Plays, Runs, Sets, Multiple, Dual, Regroups;
        public int Music = 100, Effects = 100;
        public bool Muted;
        public string CompanionId;
        public bool AlternatePortrait;

        [NonSerialized] private bool recovered;
        internal bool CanContinue => hasRound;
        internal int SavedStage => checkpoint.Stage;

        internal RummyRound NewRound() => new RummyRound(!started, avoidSeed: lastOpening);

        internal bool TryContinue(out RummyRound round)
        {
            round = null;
            return hasRound && RummyRound.TryRestore(checkpoint, out round);
        }

        internal int RecordPlay(RummyRound round, IReadOnlyList<int> oldHand)
        {
            if (round.IsPractice || round.LastPlay == null) return 0;
            var play = round.LastPlay;
            BestStage = Math.Max(BestStage, round.Score);
            BestHand = Math.Max(BestHand, play.Total);
            BestFactor = Math.Max(BestFactor, play.Multiplier);
            Plays++;
            if (play.Run) Runs++;
            if (play.Set) Sets++;
            if (play.Formed > 1) Multiple++;
            if (play.Dual) Dual++;
            if (play.Moved) Regroups++;
            return Collection.Record(round, oldHand);
        }

        internal void Remember(RummyRound round, IReadOnlyList<int> order, HandSort sorting)
        {
            if (round.IsPractice) return;
            Replays.Remember(round, order, sorting);
            started = true;
            lastOpening = round.OpeningSeed;
            hasRound = round.Status != RoundStatus.Passed || round.Stage < RummyRound.Locations.Length - 1;
            checkpoint = hasRound ? round.Capture() : null;
            Sorting = hasRound ? sorting : HandSort.Manual;
            Order = hasRound ? new int[order.Count] : Array.Empty<int>();
            for (int i = 0; i < Order.Length; i++) Order[i] = order[i];
        }

        private static PlayerProgress Read(string file)
        {
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length > 65536) return null;
                var data = JsonUtility.FromJson<PlayerProgress>(File.ReadAllText(file));
                if (data == null || data.version != Version ||
                    (data.hasRound && !data.TryContinue(out _))) return null;
                data.Replays.Restore(data.hasRound ? data.checkpoint : null, data.Order, data.Sorting);
                data.Collection.Restore();
                data.Music = Mathf.Clamp(data.Music, 0, 100);
                data.Effects = Mathf.Clamp(data.Effects, 0, 100);
                return data;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                return null;
            }
        }

        internal static PlayerProgress Load(string folder)
        {
            string file = Path.Combine(folder, FileName);
            var data = Read(file);
            if (data != null) return data;
            data = Read(file + ".bak") ?? new PlayerProgress();
            data.recovered = File.Exists(file);
            return data;
        }

        internal bool Save(string folder)
        {
            string file = Path.Combine(folder, FileName);
            string pending = file + ".tmp";
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(pending, JsonUtility.ToJson(this));
                // Never replace a usable backup with the damaged primary file.
                if (File.Exists(file)) File.Replace(pending, file, recovered ? null : file + ".bak");
                else File.Move(pending, file);
                recovered = false;
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is NotSupportedException)
            {
                Debug.LogWarning("Could not save CatCard progress (" + error.GetType().Name + ").");
                return false;
            }
        }
    }
}
