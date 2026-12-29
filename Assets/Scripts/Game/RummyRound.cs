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

        // Each seed has a verified route for every possible team at that stage.
        // The seed bank depends on the deck order, initial draw and shuffle algorithm.
        private static readonly int[][] Deals =
        {
            new[]
            {
                1, 16, 22, 24, 26, 28, 31, 52, 54, 60, 78, 82, 89, 103, 111, 118, 139, 146, 156, 173,
                178, 203, 291, 296, 298, 302, 310, 317, 344, 374, 377, 391, 404, 407, 436, 454, 463, 487, 500, 508,
                518, 530, 543, 579, 586, 603, 626, 630, 655, 656, 688, 690, 700, 715, 721, 790, 798, 822, 823, 841,
                865, 877, 887, 952, 1052, 1069, 1114, 1123, 1193, 1213, 1242, 1283, 1307, 1489, 1570, 1619, 1713, 1742, 1842, 1850
            },
            new[]
            {
                20010, 20020, 20033, 20034, 20040, 20043, 20048, 20066, 20070, 20079, 20080, 20081, 20095, 20110, 20111, 20114, 20115, 20131, 20143, 20170,
                20181, 20182, 20186, 20197, 20203, 20210, 20211, 20212, 20222, 20250, 20260, 20272, 20297, 20300, 20305, 20309, 20320, 20329, 20340, 20360,
                20372, 20413, 20426, 20445, 20472, 20483, 20495, 20498, 20521, 20525, 20563, 20566, 20568, 20569, 20576, 20590, 20601, 20652, 20683, 20700,
                20713, 20743, 20749, 20770, 20786, 20802, 20831, 20858, 20896, 20942, 21008, 21034, 21201, 21281, 21283, 21305, 21385, 21669, 21843, 21868
            },
            new[]
            {
                40041, 40043, 40049, 40057, 40064, 40071, 40077, 40083, 40088, 40089, 40105, 40106, 40108, 40111, 40122, 40123, 40161, 40166, 40177, 40179,
                40185, 40190, 40193, 40195, 40208, 40221, 40222, 40252, 40268, 40277, 40310, 40321, 40323, 40329, 40333, 40345, 40353, 40354, 40379, 40391,
                40400, 40418, 40426, 40433, 40459, 40478, 40479, 40480, 40538, 40545, 40551, 40591, 40595, 40608, 40615, 40626, 40651, 40716, 40733, 40747,
                40749, 40794, 40822, 40865, 40901, 40929, 40987, 41005, 41027, 41029, 41055, 41084, 41148, 41164, 41167, 41252, 41325, 41463, 41701, 41805
            }
        };

        public int Stage { get; private set; }
        public int Target => Goals[Stage];
        public int Score { get; private set; }
        public int Hands { get; private set; }
        public int Swaps { get; private set; }
        public int Selected { get; private set; }
        public int SelectedCount => RummyRules.Count(Selected);
        public Partners Cats { get; private set; }
        public int[][] Table { get; private set; }
        public List<int> Hand { get; } = new List<int>(HandSize);
        public List<int> Pile { get; } = new List<int>(RummyRules.DeckSize);
        private Dictionary<int, ScoredPlay> Moves { get; set; }
        public bool HasMoves => Moves.Count > 0;
        public bool CanPlay => Status == RoundStatus.Playing && Moves.ContainsKey(Selected);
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

        public void Advance(bool firstOption)
        {
            if (Status != RoundStatus.Passed || Stage >= 2) return;
            Cats |= Stage == 0 ? (firstOption ? Partners.Orange : Partners.Ragdoll)
                               : (firstOption ? Partners.Calico : Partners.Black);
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
                ? RummyRules.Solve(Table, Hand, Cats) : new Dictionary<int, ScoredPlay>();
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
            if (Status != RoundStatus.Playing || !Moves.TryGetValue(Selected, out var move)) return false;
            Hands--;
            Score += move.Total;
            LastPlay = move;
            Table = move.Groups;
            for (int i = Hand.Count - 1; i >= 0; i--)
                if ((Selected & (1 << i)) != 0) Hand.RemoveAt(i);
            if (Hands > 0 && Score < Target) Draw();
            Evaluate();
            return true;
        }

        public bool Swap(bool redraw = false)
        {
            if (redraw ? !CanRedraw : !CanSwap) return false;
            int mask = redraw ? (1 << Math.Min(Hand.Count, Pile.Count)) - 1 : Selected;
            if (redraw) Hands--; else Swaps--;
            for (int i = 0; i < Hand.Count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Pile.Add(Hand[i]);
                Hand[i] = Pile[0];
                Pile.RemoveAt(0);
            }
            Hand.Sort();
            Evaluate();
            return true;
        }

        private void Draw()
        {
            int n = Math.Min(HandSize - Hand.Count, Pile.Count);
            Hand.AddRange(Pile.GetRange(0, n));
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
