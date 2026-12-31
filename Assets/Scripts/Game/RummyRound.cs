using System;
using System.Collections.Generic;

namespace CatCard
{
    public enum RoundStatus { Playing, Passed, Failed }

    [Serializable]
    public sealed class RoundSave
    {
        public int Version, Stage, Selected, Score, Hands, Swaps;
        public int[] Seeds, Actions;
    }

    public sealed partial class RummyRound
    {
        public static readonly string[] Locations = { "窗台午后", "毛线小巷", "屋顶派对" };
        private static readonly int[] Goals = { 150, 250, 400 };
        public const int HandSize = 8;
        private const int StartingHands = 4, StartingSwaps = 3;
        private const int MaskLimit = 1 << HandSize;
        private readonly int[] seeds;
        // Positive actions are plays, negative masks are exchanges, zero is a redraw.
        private readonly List<int> actions = new List<int>(StartingHands + StartingSwaps);
        private readonly Dictionary<int, ScoredPlay> targets = new Dictionary<int, ScoredPlay>();
        private ulong tableIds;
        private ScoredPlay hint, best;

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
        public int OpeningSeed => seeds[0];
        public bool IsPractice => practice != null;
        public int Target => IsPractice ? int.MaxValue : Goals[Stage];
        public int Score { get; private set; }
        public int BestScore => best?.Total ?? 0;
        public string BestCombination => best?.Combination ?? "";
        public int BestMultiplier { get; private set; }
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
        public bool CanHint => hint != null;
        public bool CanExtend => CanHint && hint.Mask != Selected;
        public int RelatedMask { get; private set; }       // Hand slots
        public ulong BorrowableMask { get; private set; } // Table card IDs

        // A dragged card can be included without first changing the selection.
        private int ProposedMask(int draggedCard)
        {
            if (Status != RoundStatus.Playing) return 0;
            int index = draggedCard < 0 ? -1 : Hand.IndexOf(draggedCard);
            return index < 0 ? Selected : Selected | (1 << index);
        }

        internal ScoredPlay Preview(int draggedCard = -1)
        {
            Moves.TryGetValue(ProposedMask(draggedCard), out var move);
            return move;
        }

        internal ScoredPlay TargetPlay(int draggedCard, int tableCard)
        {
            if (tableCard < 0 || tableCard >= RummyRules.DeckSize || (tableIds & (1UL << tableCard)) == 0 ||
                !Hand.Contains(draggedCard)) return null;
            if (RummyRules.Suit(draggedCard) != RummyRules.Suit(tableCard) &&
                RummyRules.Rank(draggedCard) != RummyRules.Rank(tableCard)) return null;
            var automatic = Preview(draggedCard);
            if (automatic == null) return null;
            int key = TargetAction(automatic.Mask, draggedCard, tableCard);
            if (targets.TryGetValue(key, out var cached)) return cached;
            foreach (var group in automatic.Groups)
                if (Array.IndexOf(group, draggedCard) >= 0 && Array.IndexOf(group, tableCard) >= 0)
                    return targets[key] = automatic;
            // Cache failed attempts too, including a stationary drag over an impossible target.
            return targets[key] = IsPractice
                ? PracticeSolver.SolveTarget(Table, Hand, automatic.Mask, draggedCard, tableCard)
                : RummyRules.SolveTarget(Table, Hand, automatic.Mask, draggedCard, tableCard);
        }

        // Prefer the most selected cards, then the fewest additional cards.
        private ScoredPlay Closest(int mask, bool subsetOnly)
        {
            ScoredPlay closest = null;
            int kept = 0, missing = 0;
            foreach (var move in Moves.Values)
            {
                int matches = RummyRules.Count(move.Mask & mask);
                int needed = RummyRules.Count(move.Mask & ~mask);
                if (matches == 0 || matches < kept || subsetOnly && needed != 0) continue;
                if (matches == kept)
                {
                    if (needed > missing) continue;
                    if (needed == missing && (move.Total < closest.Total ||
                        move.Total == closest.Total && move.Mask > closest.Mask)) continue;
                }
                closest = move;
                kept = matches;
                missing = needed;
            }
            return closest;
        }

        internal ScoredPlay Completion(int draggedCard = -1)
        {
            int mask = ProposedMask(draggedCard);
            if (mask == 0 || Moves.ContainsKey(mask)) return null;
            var move = Closest(mask, false);
            return move != null && (move.Mask & mask) == mask ? move : null;
        }

        internal int InvalidMask(int draggedCard = -1)
        {
            int mask = ProposedMask(draggedCard);
            if (mask == 0 || Moves.ContainsKey(mask)) return 0;
            var closest = Closest(mask, false);
            if (closest == null) return mask;
            if ((closest.Mask & mask) == mask) return 0;
            // Protect a playable subset first. Otherwise keep the part that can be completed.
            var keep = Closest(mask, true) ?? closest;
            return mask & ~keep.Mask;
        }

        public ScoredPlay LastPlay { get; private set; }
        public RoundStatus Status { get; private set; }
        public bool CanSwap => Status == RoundStatus.Playing && Swaps > 0 && SelectedCount > 0 &&
                               SelectedCount <= Math.Min(3, Pile.Count);
        public bool CanRedraw => Status == RoundStatus.Playing && Moves.Count == 0 &&
                                 Swaps == 0 && Hands > 1 && Pile.Count > 0;

        public RummyRound(bool tutorial = true, int? randomSeed = null, int avoidSeed = -1)
        {
            var random = randomSeed.HasValue ? new Random(randomSeed.Value) : new Random();
            seeds = new int[Deals.Length];
            for (int i = 0; i < seeds.Length; i++)
            {
                var options = Deals[i];
                int skip = i == 0 ? Array.IndexOf(options, avoidSeed) : -1;
                int index = random.Next(skip < 0 ? options.Length : options.Length - 1);
                if (skip >= 0 && index >= skip) index++;
                seeds[i] = options[index];
            }
            if (tutorial) seeds[0] = -1;
            Deal();
        }

        private RummyRound(int[] savedSeeds, int stage)
        {
            seeds = (int[])savedSeeds.Clone();
            Stage = stage;
            Deal();
        }

        // V1 actions stay unchanged. Only directed plays need V2, with the
        // one-based card pair above the original eight hand-slot bits.
        private static int TargetAction(int mask, int draggedCard, int tableCard) =>
            ((draggedCard * RummyRules.DeckSize + tableCard + 1) << HandSize) | mask;

        private static int SaveVersion(IReadOnlyList<int> log)
        {
            for (int i = 0; i < log.Count; i++) if (log[i] >= MaskLimit) return 2;
            return 1;
        }

        public RoundSave Capture() => new RoundSave
        {
            Version = SaveVersion(actions), Stage = Stage, Seeds = (int[])seeds.Clone(), Actions = actions.ToArray(),
            Selected = Selected, Score = Score, Hands = Hands, Swaps = Swaps
        };

        public static bool TryRestore(RoundSave save, out RummyRound round)
        {
            round = null;
            if (save == null || save.Stage < 0 || save.Stage >= Deals.Length ||
                save.Seeds == null || save.Seeds.Length != Deals.Length || save.Actions == null ||
                save.Actions.Length > StartingHands + StartingSwaps || save.Version != SaveVersion(save.Actions))
                return false;
            for (int i = 0; i < Deals.Length; i++)
            {
                if (i == 0 && save.Seeds[i] == -1) continue;
                if (Array.IndexOf(Deals[i], save.Seeds[i]) < 0) return false;
            }

            // Derive the deck, board, score and records from the same rules used in play.
            var restored = new RummyRound(save.Seeds, save.Stage);
            foreach (int action in save.Actions) if (!restored.Replay(action)) return false;
            if (restored.Score != save.Score || restored.Hands != save.Hands || restored.Swaps != save.Swaps ||
                save.Selected < 0 || save.Selected >= (1 << restored.Hand.Count) ||
                save.Selected != 0 && (restored.Status != RoundStatus.Playing || restored.CanRedraw)) return false;
            restored.SetSelection(save.Selected);
            round = restored;
            return true;
        }

        private bool Replay(int action)
        {
            int limit = 1 << Hand.Count;
            if (action <= -limit) return false;
            if (action >= MaskLimit)
            {
                int pair = (action >> HandSize) - 1;
                int draggedCard = pair / RummyRules.DeckSize;
                int tableCard = pair % RummyRules.DeckSize;
                Selected = action & (MaskLimit - 1);
                return Selected < limit && IsSelected(draggedCard) && Play(draggedCard, tableCard);
            }
            if (action >= limit) return false;
            Selected = Math.Abs(action);
            return action > 0 ? Play() : Swap(action == 0);
        }

        public void Advance()
        {
            if (Status != RoundStatus.Passed || Stage >= 2) return;
            Stage++;
            Deal();
        }

        public void Retry()
        {
            if (IsPractice) practice.Restart();
            else Deal();
        }

        private void Deal()
        {
            Hands = StartingHands;
            Swaps = StartingSwaps;
            Score = BestMultiplier = 0;
            LastPlay = best = null;
            actions.Clear();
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
            targets.Clear();
            tableIds = 0;
            foreach (var group in Table) tableIds |= CardBits(group);
            if (IsPractice)
            {
                Status = RoundStatus.Playing;
                Moves = PracticeSolver.Solve(Table, Hand);
                SetSelection(0);
                practice.Best = hint;
                return;
            }
            Status = Score >= Target ? RoundStatus.Passed : Hands <= 0 ? RoundStatus.Failed : RoundStatus.Playing;
            Moves = Status == RoundStatus.Playing
                ? RummyRules.Solve(Table, Hand) : new Dictionary<int, ScoredPlay>();
            if (Status == RoundStatus.Playing && Moves.Count == 0 &&
                (Pile.Count == 0 || Swaps == 0 && !CanRedraw)) Status = RoundStatus.Failed;
            SetSelection(0);
        }

        public bool IsSelected(int card)
        {
            int index = Hand.IndexOf(card);
            return index >= 0 && (Selected & (1 << index)) != 0;
        }

        public void Toggle(int card)
        {
            int index = Hand.IndexOf(card);
            if (index >= 0) SelectMask(Selected ^ (1 << index));
        }

        internal void SelectMask(int mask)
        {
            if (Status != RoundStatus.Playing || CanRedraw || mask < 0 || mask >= (1 << Hand.Count)) return;
            if (mask != Selected) SetSelection(mask);
        }

        public void Clear() => SetSelection(0);

        public void SelectHint()
        {
            if (CanExtend) SetSelection(hint.Mask);
        }

        private bool BetterHint(ScoredPlay move)
        {
            if (hint == null) return true;
            if (IsPractice && move.Total != hint.Total) return move.Total > hint.Total;
            bool wins = Score + move.Total >= Target;
            if (wins != (Score + hint.Total >= Target)) return wins;
            if (move.Multiplier != hint.Multiplier) return move.Multiplier > hint.Multiplier;
            if (move.Total != hint.Total) return move.Total > hint.Total;
            int count = RummyRules.Count(move.Mask), other = RummyRules.Count(hint.Mask);
            return count != other ? count < other : move.Mask < hint.Mask;
        }

        // A minimal completion can require a second group to keep displaced old cards legal.
        private bool MinimalCompletion(int mask)
        {
            foreach (int other in Moves.Keys)
                if (other != mask && (other & Selected) == Selected && (other & mask) == other) return false;
            return true;
        }

        private static ulong CardBits(int[] group)
        {
            ulong bits = 0;
            foreach (int id in group) bits |= 1UL << id;
            return bits;
        }

        // Check the cached solutions only when the selection or deal changes.
        private void SetSelection(int mask)
        {
            Selected = mask;
            hint = null;
            RelatedMask = 0;
            BorrowableMask = 0;
            ulong selectedIds = 0, related = 0;
            for (int i = 0; i < Hand.Count; i++)
                if ((Selected & (1 << i)) != 0) selectedIds |= 1UL << Hand[i];
            foreach (var move in Moves.Values)
            {
                if ((move.Mask & Selected) != Selected) continue;
                if (BetterHint(move)) hint = move;
                if (Selected == 0) continue;
                bool required = MinimalCompletion(move.Mask);
                foreach (var group in move.Groups)
                {
                    ulong ids = CardBits(group);
                    if (!required && (ids & selectedIds) == 0) continue;
                    related |= ids;
                    BorrowableMask |= ids & move.MovedMask;
                }
            }
            for (int i = 0; i < Hand.Count; i++)
                if ((related & ~selectedIds & (1UL << Hand[i])) != 0) RelatedMask |= 1 << i;
        }

        public bool Play() => Commit(Preview());

        public bool Play(int draggedCard, int tableCard) => Commit(TargetPlay(draggedCard, tableCard), draggedCard, tableCard);

        private bool Commit(ScoredPlay move, int draggedCard = -1, int tableCard = -1)
        {
            if (move == null) return false;
            if (IsPractice) practice.BeforeAction();
            else
            {
                actions.Add(draggedCard < 0 ? move.Mask : TargetAction(move.Mask, draggedCard, tableCard));
                Hands--;
            }
            Score += move.Total;
            if (move.Total > BestScore) best = move;
            BestMultiplier = Math.Max(BestMultiplier, move.Multiplier);
            LastPlay = move;
            Table = move.Groups;
            for (int i = Hand.Count - 1; i >= 0; i--)
                if ((move.Mask & (1 << i)) != 0) Hand.RemoveAt(i);
            if (Hands > 0 && Score < Target) Draw();
            else drawn.Clear();
            Evaluate();
            return true;
        }

        public bool Swap(bool redraw = false)
        {
            if (redraw ? !CanRedraw : !CanSwap) return false;
            int mask = redraw ? (1 << Math.Min(Hand.Count, Pile.Count)) - 1 : Selected;
            if (IsPractice) practice.BeforeAction();
            else
            {
                actions.Add(redraw ? 0 : -mask);
                if (redraw) Hands--; else Swaps--;
            }
            drawn.Clear();
            for (int i = 0; i < Hand.Count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                Pile.Add(Hand[i]);
                Hand[i] = Pile[0];
                drawn.Add(Hand[i]);
                Pile.RemoveAt(0);
            }
            // With fewer than three cards and no table, equal-size exchanges
            // could never form a meld. Keep the replacement slots first.
            if (IsPractice && Table.Length == 0 && Hand.Count < 3) Draw(keepReplacements: true);
            else Hand.Sort();
            Evaluate();
            return true;
        }

        private void Draw(bool keepReplacements = false)
        {
            int n = Math.Min(HandSize - Hand.Count, Pile.Count);
            if (!keepReplacements) drawn.Clear();
            for (int i = 0; i < n; i++)
            {
                drawn.Add(Pile[i]);
                Hand.Add(Pile[i]);
            }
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
