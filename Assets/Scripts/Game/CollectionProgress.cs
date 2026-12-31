using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCard
{
    // Persistent indices. Append new entries so an old save keeps its prints and seals.
    internal enum Achievement { NineLives, RoyalFeast, AllEight, Remodel, SleepingCat }

    [Serializable]
    internal sealed class CollectionProgress
    {
        internal const int StyleCount = 7;
        internal const int AwardCount = 5;
        internal static readonly string[] Titles = { "猫有九条命", "皇家猫宴", "一网打尽", "拆家高手", "不要打扰我" };
        public int Front, Back;
        [SerializeField] private int awards;
        [SerializeField] private int[] played = new int[RummyRules.DeckSize];
        [SerializeField] private int[] best = new int[RummyRules.RanksPerSuit];
        [SerializeField] private int[] finishes = new int[RummyRules.RanksPerSuit];

        internal void Restore()
        {
            if ((uint)Front >= StyleCount) Front = 0;
            if ((uint)Back >= StyleCount) Back = 0;
            awards &= (1 << AwardCount) - 1;
            Array.Resize(ref played, RummyRules.DeckSize);
            Array.Resize(ref best, RummyRules.RanksPerSuit);
            Array.Resize(ref finishes, RummyRules.RanksPerSuit);
        }

        internal int Times(int rank, int suit) => played[suit * RummyRules.RanksPerSuit + rank - 1];
        internal int High(int rank) => best[rank - 1];
        internal int Finishes(int rank) => finishes[rank - 1];
        internal bool Earned(int index) => (awards & (1 << index)) != 0;
        internal int EarnedCount => RummyRules.Count(awards);

        // Capture only the intersection of the previous hand and the new
        // board. Reordered slots, recovered cards and the refill never count.
        internal int Record(RummyRound round, IReadOnlyList<int> oldHand)
        {
            if (round.IsPractice || round.LastPlay == null) return 0;
            ulong inHand = 0, fresh = 0;
            for (int i = 0; i < oldHand.Count; i++) inHand |= 1UL << oldHand[i];
            int regrouped = 0, ranks = 0;
            var play = round.LastPlay;
            bool passed = round.Status == RoundStatus.Passed;
            foreach (var group in play.Groups)
            {
                ulong groupCards = 0;
                foreach (int id in group)
                {
                    ulong bit = 1UL << id;
                    groupCards |= bit;
                    if ((inHand & bit) == 0) continue;
                    fresh |= bit;
                    played[id]++;
                    int index = RummyRules.Rank(id) - 1;
                    if ((ranks & (1 << index)) != 0) continue;
                    ranks |= 1 << index;
                    best[index] = Math.Max(best[index], play.Total);
                    if (passed) finishes[index]++;
                }
                if ((groupCards & inHand) != 0 && (groupCards & play.MovedMask) != 0) regrouped++;
            }

            int previous = awards;
            if (passed && round.Score - round.Target == 9) Earn(Achievement.NineLives);
            for (int suit = 0; suit < RummyRules.SuitCount; suit++)
            {
                ulong court = 7UL << (suit * RummyRules.RanksPerSuit + 10);
                if ((fresh & court) == court) Earn(Achievement.RoyalFeast);
            }
            if (RummyRules.Count(play.Mask) == RummyRound.HandSize) Earn(Achievement.AllEight);
            if (regrouped >= 2) Earn(Achievement.Remodel);
            return awards & ~previous;
        }

        internal int Earn(Achievement award)
        {
            int bit = 1 << (int)award;
            if ((awards & bit) != 0) return 0;
            awards |= bit;
            return bit;
        }
    }
}
