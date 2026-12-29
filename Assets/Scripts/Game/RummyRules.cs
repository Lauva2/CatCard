using System;
using System.Collections.Generic;

namespace CatCard
{
    [Flags]
    public enum Partners { None = 0, Orange = 1, Ragdoll = 2, Calico = 4, Black = 8 }

    public sealed class ScoredPlay
    {
        public int Mask, Points, BaseScore, Multiplier, Changed;
        public bool Run, Set, Moved;
        public int[][] Groups;
        public int Total => BaseScore * Multiplier;
        public bool Dual => Run && Set;
    }

    // Cards are unique integers 0..35. The selection mask indexes hand slots, not card IDs.
    public static class RummyRules
    {
        public const int DeckSize = 36;
        public static int Suit(int card) => card / 9;
        public static int Rank(int card) => card % 9 + 1;
        private static readonly string[] Suits = { "黑桃", "红桃", "方块", "梅花" };
        public static string Name(int card) => Suits[Suit(card)] + Rank(card);
        public static bool IsRun(int[] group) => Suit(group[0]) == Suit(group[1]);
        public static int Count(int bits)
        {
            int result = 0;
            for (; bits != 0; bits &= bits - 1) result++;
            return result;
        }

        private static readonly List<int[]> Catalog = BuildCatalog();
        private static List<int[]> BuildCatalog()
        {
            var all = new List<int[]>();
            for (int s = 0; s < 4; s++)
            for (int start = 0; start < 7; start++)
            for (int end = 9; end >= start + 3; end--)
            {
                var run = new int[end - start];
                for (int k = 0; k < run.Length; k++) run[k] = s * 9 + start + k;
                all.Add(run);
            }
            for (int rank = 0; rank < 9; rank++)
            for (int omit = -1; omit < 4; omit++)
            {
                var set = new int[omit < 0 ? 4 : 3];
                int index = 0;
                for (int s = 0; s < 4; s++) if (s != omit) set[index++] = s * 9 + rank;
                all.Add(set);
            }
            return all;
        }

        // Exact cover of all old cards, with each hand card optional. Evaluated only after
        // dealing, playing or swapping. Cursor movement and previews are dictionary lookups.
        public static Dictionary<int, ScoredPlay> Solve(int[][] table, List<int> hand, Partners cats)
        {
            return new Solver(table, hand, cats).Moves;
        }

        private sealed class Solver
        {
            private const int Run = 1, Set = 2, Move = 4;
            private struct Candidate
            {
                public int[] Group;
                public int Mask, Points, Changed, Flags;
            }

            public readonly Dictionary<int, ScoredPlay> Moves = new Dictionary<int, ScoredPlay>();
            private readonly List<Candidate>[] byCard = new List<Candidate>[DeckSize];
            private readonly List<int> order = new List<int>(DeckSize);
            private readonly int[] slots = new int[DeckSize];
            private readonly bool[] used = new bool[DeckSize];
            private readonly List<int[]> path = new List<int[]>(12);
            private readonly Partners cats;

            public Solver(int[][] table, List<int> hand, Partners partners)
            {
                cats = partners;
                var old = new int[DeckSize];
                foreach (var group in table)
                foreach (int id in group)
                {
                    old[id] = IsRun(group) ? Run : Set;
                    order.Add(id);
                }
                for (int i = 0; i < hand.Count; i++) slots[hand[i]] = 1 << i;
                for (int i = 0; i < DeckSize; i++) byCard[i] = new List<Candidate>();
                foreach (var group in Catalog)
                {
                    var choice = new Candidate { Group = group };
                    int type = IsRun(group) ? Run : Set;
                    bool possible = true;
                    foreach (int id in group)
                    {
                        if (slots[id] != 0)
                        {
                            choice.Mask |= slots[id];
                            choice.Points += Rank(id);
                        }
                        else if (old[id] == 0) { possible = false; break; }
                        else if (old[id] != type) choice.Changed++;
                    }
                    if (!possible) continue;
                    if (choice.Mask != 0) choice.Flags = type | (choice.Changed > 0 ? Move : 0);
                    foreach (int id in group) byCard[id].Add(choice);
                }
                // Resolve more constrained cards first. Preserve their original order for ties.
                for (int i = 1; i < order.Count; i++)
                {
                    int id = order[i], j = i;
                    while (j > 0 && byCard[order[j - 1]].Count > byCard[id].Count)
                    {
                        order[j] = order[j - 1];
                        j--;
                    }
                    order[j] = id;
                }
                order.AddRange(hand);
                Search(0, 0, 0, 0, 0);
            }

            private void Search(int start, int mask, int points, int flags, int changed)
            {
                while (start < order.Count && used[order[start]]) start++;
                if (start == order.Count)
                {
                    if (mask != 0) Consider(mask, points, flags, changed);
                    return;
                }
                int id = order[start];
                foreach (var choice in byCard[id])
                {
                    bool free = true;
                    foreach (int c in choice.Group) if (used[c]) { free = false; break; }
                    if (!free) continue;
                    foreach (int c in choice.Group) used[c] = true;
                    path.Add(choice.Group);
                    Search(start + 1, mask | choice.Mask, points + choice.Points,
                        flags | choice.Flags, changed + choice.Changed);
                    path.RemoveAt(path.Count - 1);
                    foreach (int c in choice.Group) used[c] = false;
                }
                if (slots[id] == 0) return;
                used[id] = true;
                Search(start + 1, mask, points, flags, changed);
                used[id] = false;
            }

            private void Consider(int mask, int points, int flags, int changed)
            {
                bool run = (flags & Run) != 0, set = (flags & Set) != 0, moved = (flags & Move) != 0;
                int n = Count(mask);
                int baseScore = points + (run ? 10 : 0) + (set ? 10 : 0);
                if ((cats & Partners.Orange) != 0 && n >= 3) baseScore += 10;
                int mult = 1 + (run && set ? 1 : 0) + (moved ? 1 : 0);
                if ((cats & Partners.Ragdoll) != 0 && n <= 2) mult += 2;
                if ((cats & Partners.Calico) != 0 && run) mult++;
                if ((cats & Partners.Black) != 0 && set) mult++;
                int total = mult * baseScore;
                if (Moves.TryGetValue(mask, out var prev) &&
                    (prev.Total > total || prev.Total == total &&
                        (prev.Changed < changed || prev.Changed == changed && prev.Groups.Length <= path.Count)))
                    return;
                var groups = path.ToArray();
                Array.Sort(groups, (a, b) => a[0].CompareTo(b[0]));
                Moves[mask] = new ScoredPlay
                {
                    Mask = mask, Groups = groups, Points = points, BaseScore = baseScore, Multiplier = mult,
                    Run = run, Set = set, Moved = moved, Changed = changed
                };
            }
        }
    }
}
