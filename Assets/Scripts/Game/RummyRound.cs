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

        // Each of these deals has a verified route for every possible team at that stage.
        private static readonly int[][] Deals =
        {
            new[] { 3,4,6,8,9,10,12,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,53,54,55,56,57,58,59,60,61,62,64,65,66,67,68,69,70,71,73,74,75,77,78,79,80,81,82,83,84,85,86,87,88,92,94,95,96,97 },
            new[] { 2000,2003,2004,2006,2007,2008,2009,2010,2011,2012,2013,2014,2015,2016,2017,2018,2020,2022,2023,2024,2025,2026,2029,2032,2035,2036,2039,2041,2042,2043,2044,2046,2047,2048,2049,2050,2052,2055,2057,2059,2061,2064,2065,2066,2068,2069,2071,2072,2073,2074,2076,2079,2080,2081,2084,2085,2090,2091,2095,2096,2097,2098,2099,2100,2102,2103,2105,2107,2108,2109,2110,2111,2112,2114,2117,2119,2120,2121,2122,2123 },
            new[] { 4000,4002,4004,4005,4006,4007,4010,4013,4014,4017,4019,4020,4023,4024,4025,4028,4031,4034,4036,4039,4041,4047,4049,4050,4054,4056,4057,4058,4059,4064,4065,4074,4075,4077,4078,4079,4080,4086,4090,4091,4094,4099,4102,4103,4104,4109,4111,4115,4116,4117,4118,4119,4124,4125,4127,4128,4129,4130,4134,4137,4139,4140,4142,4146,4147,4150,4154,4157,4162,4163,4167,4171,4172,4175,4181,4182,4184,4185,4186,4187 }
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
        public Dictionary<int, ScoredPlay> Moves { get; private set; }
        public ScoredPlay Preview => Moves.TryGetValue(Selected, out var move) ? move : null;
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
                Table = new[] { new[] { 1, 2, 3, 4 } };
                Hand.AddRange(new[] { 0, 5, 10, 13, 22, 24, 29, 34 });
                Pile.AddRange(new[] { 6, 7, 17 });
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
            int start = rng.Next(24);
            int c = start / 6 * 9 + start % 6;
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

        public ScoredPlay Suggest()
        {
            ScoredPlay best = null;
            foreach (var pair in Moves)
            {
                if ((pair.Key & Selected) != Selected) continue;
                if (best == null || RummyRules.Count(pair.Key) < RummyRules.Count(best.Mask) ||
                    RummyRules.Count(pair.Key) == RummyRules.Count(best.Mask) && pair.Value.Total > best.Total)
                    best = pair.Value;
            }
            return best;
        }

        public void SelectHint() => Selected = Suggest()?.Mask ?? 0;

        public bool Play()
        {
            var move = Preview;
            if (Status != RoundStatus.Playing || move == null) return false;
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

        // Fixed unsigned arithmetic keeps shuffled deals identical across Mono, IL2CPP and the rules demo.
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
