using System;
using System.Collections.Generic;

namespace CatCard
{
    public sealed class ScoredPlay
    {
        public int Mask, Points, BaseScore, Multiplier, Changed;
        // Largest contribution of NEW cards to each kind of meld this turn.
        public int RunCards, SetCards, Formed;
        public int MovedCard = -1;
        // All old cards changing type for the preview. Only moves into a group
        // containing new cards can trigger the MovedCard score bonus.
        internal ulong MovedMask;
        public bool Moved => MovedCard >= 0;
        public bool Run => RunCards > 0;
        public bool Set => SetCards > 0;
        public int[][] Groups;
        public int Total => BaseScore * Multiplier;
        public bool Dual => Run && Set;
        public string Combination => Dual ? "顺子 + 同点组" :
            Run ? (RunCards >= 4 ? RunCards + " 张顺子" : "顺子") :
            Set ? (SetCards == 4 ? "四张同点" : "同点组") : "未成组";
    }

    // Cards are unique integers 0..51. The selection mask indexes hand slots, not card IDs.
    public static class RummyRules
    {
        public const int TypeBonus = 10;
        public const int SuitCount = 4;
        public const int RanksPerSuit = 13;
        public const int DeckSize = SuitCount * RanksPerSuit;
        private static readonly string[] Suits = { "黑桃", "红桃", "方块", "梅花" };
        private static readonly string[] Labels = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };

        public static int Suit(int card) => card / RanksPerSuit;
        public static int Rank(int card) => card % RanksPerSuit + 1;
        public static int PipValue(int card) => Rank(card);
        public static string Name(int card) => Suits[Suit(card)] + Labels[Rank(card) - 1];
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
            for (int s = 0; s < SuitCount; s++)
            for (int start = 0; start <= RanksPerSuit - 3; start++)
            for (int end = RanksPerSuit; end >= start + 3; end--)
            {
                var run = new int[end - start];
                for (int k = 0; k < run.Length; k++) run[k] = s * RanksPerSuit + start + k;
                all.Add(run);
            }
            for (int rank = 0; rank < RanksPerSuit; rank++)
            for (int omit = -1; omit < SuitCount; omit++)
            {
                var set = new int[omit < 0 ? SuitCount : SuitCount - 1];
                int index = 0;
                for (int s = 0; s < SuitCount; s++) if (s != omit) set[index++] = s * RanksPerSuit + rank;
                all.Add(set);
            }
            return all;
        }

        // The ordinary search covers all old cards, with each hand card optional.
        public static Dictionary<int, ScoredPlay> Solve(int[][] table, List<int> hand)
        {
            return new Solver(table, hand).Moves;
        }

        // A directed drop must use exactly the proposed hand cards. Neither
        // member of the target pair may be consumed by a separate meld.
        internal static ScoredPlay SolveTarget(int[][] table, List<int> hand, int mask, int draggedCard, int tableCard)
        {
            var solver = new Solver(table, hand, mask, draggedCard, tableCard);
            solver.Moves.TryGetValue(mask, out var move);
            return move;
        }

        // Both searches score only the new cards of a meld. A change to an
        // old card's type counts once, and only in a meld with new cards.
        internal struct MeldScore
        {
            public int RunCards, SetCards, Formed;
            public bool Moved;
            private int bonus;

            public int Base(int points) =>
                points + (RunCards > 0 ? TypeBonus : 0) + (SetCards > 0 ? TypeBonus : 0);

            public int Multiplier => 1 + bonus + (Formed >= 2 ? 1 : 0)
                + (RunCards > 0 && SetCards > 0 ? 1 : 0) + (Moved ? 1 : 0);

            public void Add(bool run, int fresh, bool moved)
            {
                if (fresh == 0) return;
                Moved |= moved;
                if (run) RunCards = Math.Max(RunCards, fresh);
                else SetCards = Math.Max(SetCards, fresh);
                if (fresh < 3) return;
                Formed++;
                bonus += fresh - 2;
                if (!run && fresh == SuitCount) bonus++;
            }
        }

        private sealed class Solver
        {
            private const int Run = 1, Set = 2;
            private struct Candidate
            {
                public int[] Group;
                public int Mask, Points, Changed, MovedCard;
                public ulong MovedMask;
            }

            public readonly Dictionary<int, ScoredPlay> Moves = new Dictionary<int, ScoredPlay>();
            private readonly List<Candidate>[] byCard = new List<Candidate>[DeckSize];
            private readonly List<int> order = new List<int>(DeckSize);
            private readonly int[] slots = new int[DeckSize];
            private readonly bool[] used = new bool[DeckSize];
            private readonly List<Candidate> path = new List<Candidate>(12);
            private readonly bool exact;

            public Solver(int[][] table, List<int> hand, int mask = 0, int draggedCard = -1, int tableCard = -1)
            {
                exact = mask != 0;
                var old = new int[DeckSize];
                foreach (var group in table)
                foreach (int id in group)
                {
                    old[id] = IsRun(group) ? Run : Set;
                    order.Add(id);
                }
                for (int i = 0; i < hand.Count; i++)
                    if (!exact || (mask & (1 << i)) != 0) slots[hand[i]] = 1 << i;
                for (int i = 0; i < DeckSize; i++) byCard[i] = new List<Candidate>();
                foreach (var group in Catalog)
                {
                    var choice = new Candidate { Group = group, MovedCard = -1 };
                    int type = IsRun(group) ? Run : Set;
                    bool possible = true;
                    foreach (int id in group)
                    {
                        if (slots[id] != 0)
                        {
                            choice.Mask |= slots[id];
                            choice.Points += PipValue(id);
                        }
                        else if (old[id] == 0) { possible = false; break; }
                        else if (old[id] != type)
                        {
                            if (choice.Changed == 0) choice.MovedCard = id;
                            choice.Changed++;
                            choice.MovedMask |= 1UL << id;
                        }
                    }
                    if (!possible) continue;
                    if (exact && (Array.IndexOf(group, draggedCard) >= 0) != (Array.IndexOf(group, tableCard) >= 0))
                        continue;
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
                foreach (int id in hand) if (slots[id] != 0) order.Add(id);
                Search(0, 0);
            }

            private void Search(int start, int mask)
            {
                while (start < order.Count && used[order[start]]) start++;
                if (start == order.Count)
                {
                    if (mask != 0) Consider(mask);
                    return;
                }
                int id = order[start];
                foreach (var choice in byCard[id])
                {
                    bool free = true;
                    foreach (int c in choice.Group) if (used[c]) { free = false; break; }
                    if (!free) continue;
                    foreach (int c in choice.Group) used[c] = true;
                    path.Add(choice);
                    Search(start + 1, mask | choice.Mask);
                    path.RemoveAt(path.Count - 1);
                    foreach (int c in choice.Group) used[c] = false;
                }
                if (exact || slots[id] == 0) return;
                used[id] = true;
                Search(start + 1, mask);
                used[id] = false;
            }

            private void Consider(int mask)
            {
                int points = 0, changed = 0;
                var score = new MeldScore();
                int movedCard = -1;
                ulong movedMask = 0;
                foreach (var meld in path)
                {
                    changed += meld.Changed;
                    movedMask |= meld.MovedMask;
                    if (meld.Mask == 0) continue;
                    points += meld.Points;
                    if (movedCard < 0) movedCard = meld.MovedCard;
                    score.Add(IsRun(meld.Group), Count(meld.Mask), meld.MovedCard >= 0);
                }
                int baseScore = score.Base(points);
                int mult = score.Multiplier;
                int total = mult * baseScore;
                if (Moves.TryGetValue(mask, out var prev) &&
                    (prev.Total > total || prev.Total == total &&
                        (prev.Changed < changed || prev.Changed == changed && prev.Groups.Length <= path.Count)))
                    return;
                var groups = new int[path.Count][];
                for (int i = 0; i < path.Count; i++) groups[i] = path[i].Group;
                Array.Sort(groups, (a, b) => a[0].CompareTo(b[0]));
                Moves[mask] = new ScoredPlay
                {
                    Mask = mask, Groups = groups, Points = points, BaseScore = baseScore, Multiplier = mult,
                    RunCards = score.RunCards, SetCards = score.SetCards, Formed = score.Formed, MovedCard = movedCard,
                    MovedMask = movedMask, Changed = changed
                };
            }
        }
    }
}
