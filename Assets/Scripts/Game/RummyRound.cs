using System;
using System.Collections.Generic;

namespace CatCard
{
    public enum RoundStatus { Playing, Passed, Failed }

    public sealed class RummyRound
    {
        public static readonly string[] Locations = { "窗台午后", "毛线小巷", "屋顶派对" };
        private static readonly int[] Goals = { 150, 250, 400 };
        public const int HandSize = 8;
        private readonly int[] seeds = new int[3];

        // Each seed has a verified route under the current scoring rules.
        // The seed bank depends on the deck order, initial draw and shuffle algorithm.
        private static readonly int[][] Deals =
        {
            new[]
            {
                1, 22, 26, 28, 31, 54, 60, 81, 82, 89, 90, 93, 103, 111, 118, 139, 156, 178, 188, 203,
                218, 270, 291, 296, 298, 310, 344, 365, 374, 391, 404, 418, 436, 454, 467, 470, 508, 530, 543, 579,
                586, 603, 608, 623, 626, 653, 655, 656, 688, 703, 715, 721, 790, 792, 798, 812, 822, 823, 891, 931,
                948, 952, 1027, 1052, 1063, 1084, 1114, 1213, 1242, 1245, 1271, 1283, 1297, 1307, 1438, 1570, 1619, 1713, 1742, 1842
            },
            new[]
            {
                20010, 20020, 20040, 20043, 20066, 20080, 20114, 20115, 20131, 20143, 20170, 20181, 20182, 20186, 20197, 20210, 20211, 20213, 20222, 20235,
                20250, 20253, 20260, 20272, 20300, 20305, 20320, 20324, 20329, 20340, 20363, 20372, 20396, 20413, 20445, 20472, 20481, 20483, 20495, 20498,
                20519, 20521, 20547, 20563, 20569, 20576, 20590, 20601, 20611, 20625, 20633, 20655, 20683, 20700, 20728, 20732, 20743, 20749, 20770, 20780,
                20786, 20802, 20831, 20833, 20835, 20849, 20858, 20896, 20909, 20935, 20942, 20975, 21034, 21201, 21281, 21283, 21305, 21385, 21843, 21868
            },
            new[]
            {
                40002, 40008, 40041, 40042, 40049, 40050, 40053, 40070, 40071, 40077, 40080, 40082, 40088, 40089, 40104, 40105, 40108, 40111, 40121, 40152,
                40161, 40166, 40185, 40195, 40208, 40221, 40222, 40308, 40310, 40321, 40323, 40329, 40345, 40347, 40353, 40354, 40374, 40379, 40391, 40400,
                40418, 40426, 40433, 40459, 40479, 40480, 40538, 40545, 40551, 40595, 40608, 40615, 40626, 40716, 40732, 40733, 40747, 40749, 40781, 40818,
                40822, 40864, 40865, 40919, 40922, 40929, 40933, 40968, 40987, 40998, 41005, 41016, 41027, 41029, 41055, 41148, 41163, 41252, 41325, 41463
            }
        };

        public int Stage { get; private set; }
        public int Target => Goals[Stage];
        public int Score { get; private set; }
        public int Hands { get; private set; }
        public int Swaps { get; private set; }
        public int Selected { get; private set; }
        public int SelectedCount => RummyRules.Count(Selected);
        public int[][] Table { get; private set; }
        public List<int> Hand { get; } = new List<int>(HandSize);
        public List<int> Pile { get; } = new List<int>(RummyRules.DeckSize);
        private readonly List<int> drawn = new List<int>(HandSize);
        internal IReadOnlyList<int> Drawn => drawn;
        private Dictionary<int, ScoredPlay> Moves { get; set; }
        public bool HasMoves => Moves.Count > 0;
        public bool CanPlay => Preview() != null;

        // Read the same solution Play will commit. A card dragged into the
        // play area can be included without first changing the selection.
        internal ScoredPlay Preview(int draggedCard = -1)
        {
            if (Status != RoundStatus.Playing) return null;
            int mask = Selected;
            int index = draggedCard < 0 ? -1 : Hand.IndexOf(draggedCard);
            if (index >= 0) mask |= 1 << index;
            return Moves.TryGetValue(mask, out var move) ? move : null;
        }

        public ScoredPlay LastPlay { get; private set; }
        public RoundStatus Status { get; private set; }
        public bool CanSwap => Status == RoundStatus.Playing && Swaps > 0 && SelectedCount > 0 &&
                               SelectedCount <= Math.Min(3, Pile.Count);
        public bool CanRedraw => Status == RoundStatus.Playing && Moves.Count == 0 &&
                                 Swaps == 0 && Hands > 1 && Pile.Count > 0;

        public RummyRound(bool tutorial = true, int? randomSeed = null)
        {
            var random = randomSeed.HasValue ? new Random(randomSeed.Value) : new Random();
            for (int i = 0; i < seeds.Length; i++) seeds[i] = Deals[i][random.Next(Deals[i].Length)];
            if (tutorial) seeds[0] = -1;
            Deal();
        }

        public void Advance()
        {
            if (Status != RoundStatus.Passed || Stage >= 2) return;
            Stage++;
            Deal();
        }

        public void Retry() => Deal();

        private void Deal()
        {
            Hands = 4;
            Swaps = 3;
            Score = Selected = 0;
            LastPlay = null;
            Hand.Clear();
            Pile.Clear();
            drawn.Clear();
            int seed = seeds[Stage];
            if (seed == -1)
            {
                // Spades 2–5. The two draws extend the run and the third completes clubs J-Q-K.
                Table = new[] { new[] { 1, 2, 3, 4 } };
                Hand.AddRange(new[] { 0, 5, 14, 17, 30, 32, 49, 51 });
                Pile.AddRange(new[] { 6, 7, 50 });
                var rest = new List<int>();
                for (int i = 0; i < RummyRules.DeckSize; i++)
                    if (Array.IndexOf(Table[0], i) < 0 && !Hand.Contains(i) && !Pile.Contains(i)) rest.Add(i);
                var rand = new DealRandom(523);
                rand.Shuffle(rest);
                Pile.AddRange(rest);
                Evaluate();
                return;
            }

            var rng = new DealRandom(seed);
            const int startsPerSuit = RummyRules.RanksPerSuit - 3;
            int start = rng.Next(RummyRules.SuitCount * startsPerSuit);
            int c = start / startsPerSuit * RummyRules.RanksPerSuit + start % startsPerSuit;
            Table = new[] { new[] { c, c + 1, c + 2, c + 3 } };
            for (int attempt = 0; attempt < 64; attempt++)
            {
                Hand.Clear();
                Pile.Clear();
                for (int id = 0; id < RummyRules.DeckSize; id++)
                    if (id < c || id > c + 3) Pile.Add(id);
                rng.Shuffle(Pile);
                Draw();
                Evaluate();
                foreach (var mask in Moves.Keys) if (RummyRules.Count(mask) >= 3) return;
            }
            throw new InvalidOperationException("Invalid deal bank entry: " + seed);
        }

        private void Evaluate()
        {
            Selected = 0;
            Status = Score >= Target ? RoundStatus.Passed : Hands <= 0 ? RoundStatus.Failed : RoundStatus.Playing;
            Moves = Status == RoundStatus.Playing
                ? RummyRules.Solve(Table, Hand) : new Dictionary<int, ScoredPlay>();
            if (Status == RoundStatus.Playing && Moves.Count == 0 &&
                (Pile.Count == 0 || Swaps == 0 && !CanRedraw)) Status = RoundStatus.Failed;
        }

        public bool IsSelected(int card)
        {
            int index = Hand.IndexOf(card);
            return index >= 0 && (Selected & (1 << index)) != 0;
        }

        public void Toggle(int card)
        {
            int index = Hand.IndexOf(card);
            if (index >= 0 && Status == RoundStatus.Playing && !CanRedraw) Selected ^= 1 << index;
        }

        public void Clear() => Selected = 0;

        public void SelectHint()
        {
            ScoredPlay best = null;
            foreach (var pair in Moves)
            {
                if ((pair.Key & Selected) != Selected) continue;
                if (best == null || RummyRules.Count(pair.Key) < RummyRules.Count(best.Mask) ||
                    RummyRules.Count(pair.Key) == RummyRules.Count(best.Mask) && pair.Value.Total > best.Total)
                    best = pair.Value;
            }
            Selected = best?.Mask ?? 0;
        }

        public bool Play()
        {
            var move = Preview();
            if (move == null) return false;
            Hands--;
            Score += move.Total;
            LastPlay = move;
            Table = move.Groups;
            for (int i = Hand.Count - 1; i >= 0; i--)
                if ((Selected & (1 << i)) != 0) Hand.RemoveAt(i);
            if (Hands > 0 && Score < Target) Draw();
            else drawn.Clear();
            Evaluate();
            return true;
        }

        public bool Swap(bool redraw = false)
        {
            if (redraw ? !CanRedraw : !CanSwap) return false;
            int mask = redraw ? (1 << Math.Min(Hand.Count, Pile.Count)) - 1 : Selected;
            if (redraw) Hands--; else Swaps--;
            drawn.Clear();
            for (int i = 0; i < Hand.Count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Pile.Add(Hand[i]);
                Hand[i] = Pile[0];
                drawn.Add(Hand[i]);
                Pile.RemoveAt(0);
            }
            Hand.Sort();
            Evaluate();
            return true;
        }

        private void Draw()
        {
            int n = Math.Min(HandSize - Hand.Count, Pile.Count);
            drawn.Clear();
            for (int i = 0; i < n; i++) drawn.Add(Pile[i]);
            Hand.AddRange(drawn);
            Pile.RemoveRange(0, n);
            Hand.Sort();
        }

        // Fixed unsigned arithmetic keeps verified deals identical across Mono and IL2CPP.
        private struct DealRandom
        {
            private uint state;
            public DealRandom(int seed) { state = (uint)seed; }
            public int Next(int n)
            {
                unchecked
                {
                    state += 0x6D2B79F5u;
                    uint t = (state ^ (state >> 15)) * (1u | state);
                    t ^= t + (t ^ (t >> 7)) * (t | 61u);
                    return (int)(((ulong)(t ^ (t >> 14)) * (uint)n) >> 32);
                }
            }

            public void Shuffle(List<int> list)
            {
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = Next(i + 1);
                    int current = list[i];
                    list[i] = list[j];
                    list[j] = current;
                }
            }
        }
    }
}
