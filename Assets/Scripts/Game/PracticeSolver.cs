using System;
using System.Collections.Generic;
using static CatCard.RummyRules;

namespace CatCard
{
    // The campaign's search enumerates every partition of a small table.
    // Practice can start with almost the entire deck. Walk the ranks instead:
    // each rank has at most one set. All remaining cards extend suited runs.
    // Joining two adjacent runs never loses points and always saves a group.
    internal static class PracticeSolver
    {
        private static readonly int[] Sets = { 0, 7, 11, 13, 14, 15 };
        private static readonly int[] NoCards = Array.Empty<int>();

        internal static int[][] Arrange(IReadOnlyList<int> cards)
        {
            ulong ids = 0;
            foreach (int id in cards) ids |= 1UL << id;
            var results = Search(ids, 0, NoCards, 0, -1, -1);
            return results.TryGetValue(0, out var result) ? result.Groups : null;
        }

        internal static Dictionary<int, ScoredPlay> Solve(int[][] table, List<int> hand) =>
            hand.Count == 0 ? new Dictionary<int, ScoredPlay>() : Find(table, hand, 0, -1, -1);

        internal static ScoredPlay SolveTarget(int[][] table, List<int> hand, int mask, int dragged, int target)
        {
            Find(table, hand, mask, dragged, target).TryGetValue(mask, out var result);
            return result;
        }

        private static Dictionary<int, ScoredPlay> Find(int[][] table, List<int> hand, int mask, int dragged, int target)
        {
            ulong ids = 0, sets = 0;
            foreach (var group in table)
            foreach (int id in group)
            {
                ids |= 1UL << id;
                if (!IsRun(group)) sets |= 1UL << id;
            }
            return Search(ids, sets, hand, mask, dragged, target);
        }

        private struct Choice
        {
            internal int Mask, Points, Runs, NewRuns, MovedRuns, Changed, SetCards;
            internal bool MovedToSet;
            internal ulong Sets;
        }

        private struct State
        {
            internal int Mask, Points, Changed, Groups;
            internal ulong Sets;
            internal MeldScore Score;
            // One byte per suit. Bits 0..1 = length capped at 3, 2..5 = new
            // card count, bit 6 = received an old card from a set.
            internal uint Runs;

            // Histories with these same flags have identical future bonuses.
            internal ulong Key => Runs | ((ulong)Mask << 32)
                | ((ulong)Math.Min(2, Score.Formed) << 40)
                | (Score.Moved ? 1UL << 42 : 0)
                | (Score.RunCards > 0 ? 1UL << 43 : 0)
                | (Score.SetCards > 0 ? 1UL << 44 : 0);

            internal bool Better(State other)
            {
                int total = Score.Base(Points) * Score.Multiplier;
                int prior = other.Score.Base(other.Points) * other.Score.Multiplier;
                if (total != prior) return total > prior;
                return Changed != other.Changed ? Changed < other.Changed : Groups < other.Groups;
            }

            internal bool Add(Choice choice)
            {
                uint runs = 0;
                for (int suit = 0; suit < SuitCount; suit++)
                {
                    int bit = 1 << suit, shift = suit * 8;
                    int run = (int)(Runs >> shift) & 127;
                    if ((choice.Runs & bit) != 0)
                    {
                        if ((run & 3) < 3) run++;
                        if ((choice.NewRuns & bit) != 0) run += 4;
                        if ((choice.MovedRuns & bit) != 0) run |= 64;
                        runs |= (uint)run << shift;
                    }
                    else if (run != 0)
                    {
                        if ((run & 3) < 3) return false;
                        Score.Add(true, (run >> 2) & 15, (run & 64) != 0);
                        Groups++;
                    }
                }
                Runs = runs;
                if (choice.Sets != 0)
                {
                    Score.Add(false, choice.SetCards, choice.MovedToSet);
                    Sets |= choice.Sets;
                    Groups++;
                }
                Mask |= choice.Mask;
                Changed += choice.Changed;
                Points += choice.Points;
                return true;
            }
        }

        private static Dictionary<int, ScoredPlay> Search(ulong old, ulong oldSets, IReadOnlyList<int> hand,
            int required, int dragged, int target)
        {
            var slots = new int[DeckSize];
            for (int i = 0; i < hand.Count; i++)
                if (required == 0 || (required & (1 << i)) != 0) slots[hand[i]] = 1 << i;

            var current = new Dictionary<ulong, State> { [0] = new State() };
            var next = new Dictionary<ulong, State>();
            var choices = new List<Choice>();
            // A final empty rank closes any runs ending at K.
            for (int rank = 0; rank <= RanksPerSuit && current.Count > 0; rank++)
            {
                choices.Clear();
                if (rank < RanksPerSuit)
                    Choices(choices, rank, old, oldSets, slots, required != 0, dragged, target);
                else choices.Add(default);
                next.Clear();
                foreach (var state in current.Values)
                foreach (var choice in choices)
                {
                    var step = state;
                    if (!step.Add(choice)) continue;
                    ulong key = step.Key;
                    if (!next.TryGetValue(key, out var prior) || step.Better(prior)) next[key] = step;
                }
                var temp = current;
                current = next;
                next = temp;
            }

            var best = new Dictionary<int, State>();
            foreach (var state in current.Values)
            {
                if (state.Mask == 0 && hand.Count > 0) continue;
                if (!best.TryGetValue(state.Mask, out var prior) || state.Better(prior))
                    best[state.Mask] = state;
            }
            var results = new Dictionary<int, ScoredPlay>();
            foreach (var state in best.Values)
            {
                ulong fresh = 0;
                for (int i = 0; i < hand.Count; i++)
                    if ((state.Mask & (1 << i)) != 0) fresh |= 1UL << hand[i];
                results.Add(state.Mask, Result(state, old, oldSets, fresh));
            }
            return results;
        }

        private static void Choices(List<Choice> choices, int rank, ulong old, ulong oldSets, int[] slots,
            bool exact, int dragged, int target)
        {
            int table = 0, sets = 0, hand = 0, requireSet = 0, requireRun = 0;
            for (int suit = 0; suit < SuitCount; suit++)
            {
                int id = rank + suit * RanksPerSuit;
                if ((old & (1UL << id)) != 0) table |= 1 << suit;
                if ((oldSets & (1UL << id)) != 0) sets |= 1 << suit;
                if (slots[id] != 0) hand |= 1 << suit;
            }
            if (exact)
            {
                int low = Math.Min(Rank(dragged), Rank(target));
                int high = Math.Max(Rank(dragged), Rank(target));
                if (rank + 1 >= low && rank + 1 <= high)
                {
                    if (low == high) requireSet = (1 << Suit(dragged)) | (1 << Suit(target));
                    else requireRun = 1 << Suit(dragged);
                }
            }
            for (int fresh = hand; ; fresh = (fresh - 1) & hand)
            {
                int cards = table | fresh;
                foreach (int set in Sets)
                {
                    int runs = cards & ~set;
                    if ((cards & set) != set || (requireSet & set) != requireSet ||
                        (requireRun & runs) != requireRun) continue;
                    int changed = table & (sets ^ set);
                    var choice = new Choice
                    {
                        Runs = runs, NewRuns = runs & fresh, MovedRuns = changed & runs,
                        Changed = Count(changed), MovedToSet = (changed & set) != 0,
                        SetCards = Count(set & fresh), Points = Count(fresh) * (rank + 1)
                    };
                    for (int suit = 0; suit < SuitCount; suit++)
                    {
                        int id = rank + suit * RanksPerSuit;
                        if ((set & (1 << suit)) != 0) choice.Sets |= 1UL << id;
                        if ((fresh & (1 << suit)) != 0) choice.Mask |= slots[id];
                    }
                    choices.Add(choice);
                }
                if (fresh == 0 || exact) break;
            }
        }

        private static ScoredPlay Result(State state, ulong old, ulong oldSets, ulong fresh)
        {
            var groups = new List<int[]>(state.Groups);
            ulong runs = (old | fresh) & ~state.Sets;
            for (int suit = 0; suit < SuitCount; suit++)
            {
                int start = suit * RanksPerSuit, end = start + RanksPerSuit;
                while (start < end)
                {
                    if ((runs & (1UL << start)) == 0) { start++; continue; }
                    int first = start++;
                    while (start < end && (runs & (1UL << start)) != 0) start++;
                    var run = new int[start - first];
                    for (int i = 0; i < run.Length; i++) run[i] = first + i;
                    groups.Add(run);
                }
            }
            var set = new List<int>(SuitCount);
            for (int rank = 0; rank < RanksPerSuit; rank++)
            {
                set.Clear();
                for (int id = rank; id < DeckSize; id += RanksPerSuit)
                    if ((state.Sets & (1UL << id)) != 0) set.Add(id);
                if (set.Count > 0) groups.Add(set.ToArray());
            }
            groups.Sort((a, b) => a[0].CompareTo(b[0]));
            var score = state.Score;
            var play = new ScoredPlay
            {
                Mask = state.Mask, Groups = groups.ToArray(), Points = state.Points,
                BaseScore = score.Base(state.Points), Multiplier = score.Multiplier,
                RunCards = score.RunCards, SetCards = score.SetCards, Formed = score.Formed,
                MovedMask = old & (oldSets ^ state.Sets), Changed = state.Changed
            };
            if (score.Moved)
            {
                foreach (var group in groups)
                {
                    bool hasNew = false;
                    int moved = -1;
                    foreach (int id in group)
                    {
                        if ((fresh & (1UL << id)) != 0) hasNew = true;
                        if (moved < 0 && (play.MovedMask & (1UL << id)) != 0) moved = id;
                    }
                    if (hasNew && moved >= 0) { play.MovedCard = moved; break; }
                }
            }
            return play;
        }
    }
}
