using System;
using System.Collections.Generic;

namespace CatCard
{
    // Practice owns its history. It never writes the campaign's seed/action log.
    internal sealed class PracticeSession
    {
        internal sealed class Position
        {
            // Table and play groups are immutable once the solver returns them.
            internal int[][] Groups;
            internal int[] Hand, Pile, Order;
            internal HandSort Sorting;
            internal int Selected, Score, BestMultiplier;
            internal ScoredPlay Last, Best;
        }

        private readonly Stack<Position> undo = new Stack<Position>();
        private readonly Stack<Position> redo = new Stack<Position>();
        private readonly Position opening;

        internal RummyRound Round { get; }
        internal ScoredPlay Best { get; set; }
        internal bool CanUndo => undo.Count != 0;
        internal bool CanRedo => redo.Count != 0;
        internal int[] Order { get; private set; }
        internal HandSort Sorting { get; private set; }
        internal IReadOnlyList<int[]> InitialTable => opening.Groups;
        internal IReadOnlyList<int> InitialHand => opening.Order;

        private PracticeSession(int stage, int[][] table, IReadOnlyList<int> hand, ulong dealt)
        {
            Round = new RummyRound(this, stage, table, hand, dealt);
            Remember(hand, HandSort.Manual);
            opening = Round.PracticePosition();
        }

        internal static PracticeSession Example()
        {
            TryCreate(0, new[] { 1, 2, 3, 4 }, new[] { 0, 5, 14, 17, 30, 32, 49, 51 },
                out var session, out _);
            return session;
        }

        internal static bool TryCreate(int stage, IReadOnlyList<int> table, IReadOnlyList<int> hand,
            out PracticeSession session, out string error)
        {
            session = null;
            error = "请选择一处场景";
            if (stage < 0 || stage >= RummyRound.Locations.Length) return false;
            error = "请选 1 至 8 张手牌";
            if (hand == null || hand.Count < 1 || hand.Count > RummyRound.HandSize) return false;
            error = "同一张牌只能摆一次";
            ulong used = 0;
            if (!Include(table, ref used) || !Include(hand, ref used)) return false;
            error = "桌牌需要全部组成顺子或同点组";
            var groups = PracticeSolver.Arrange(table);
            if (groups == null) return false;
            session = new PracticeSession(stage, groups, hand, used);
            error = null;
            return true;
        }

        private static bool Include(IReadOnlyList<int> cards, ref ulong used)
        {
            if (cards == null) return false;
            foreach (int card in cards)
            {
                if (card < 0 || card >= RummyRules.DeckSize || (used & (1UL << card)) != 0) return false;
                used |= 1UL << card;
            }
            return true;
        }

        internal bool SelectBest()
        {
            if (Best == null) return false;
            Round.SelectMask(Best.Mask);
            return true;
        }

        internal void Remember(IReadOnlyList<int> order, HandSort sorting)
        {
            if (order == null || order.Count != Round.Hand.Count ||
                sorting < HandSort.Manual || sorting > HandSort.Suit) return;
            ulong seen = 0;
            if (!Include(order, ref seen)) return;
            foreach (int id in Round.Hand) if ((seen & (1UL << id)) == 0) return;
            Order = new int[order.Count];
            for (int i = 0; i < order.Count; i++) Order[i] = order[i];
            Sorting = sorting;
        }

        internal void BeforeAction()
        {
            undo.Push(Round.PracticePosition());
            redo.Clear();
        }

        internal bool Undo() => Move(undo, redo);
        internal bool Redo() => Move(redo, undo);

        private bool Move(Stack<Position> from, Stack<Position> to)
        {
            if (from.Count == 0) return false;
            to.Push(Round.PracticePosition());
            Restore(from.Pop());
            return true;
        }

        internal bool Restart()
        {
            BeforeAction();
            Restore(opening);
            return true;
        }

        private void Restore(Position position)
        {
            Round.RestorePractice(position);
            Order = position.Order;
            Sorting = position.Sorting;
        }
    }

    public sealed partial class RummyRound
    {
        private readonly PracticeSession practice;

        internal RummyRound(PracticeSession session, int stage, int[][] table, IReadOnlyList<int> hand, ulong dealt)
        {
            practice = session;
            seeds = new[] { 523 };
            Stage = stage;
            Table = table;
            Hands = Swaps = int.MaxValue;
            Hand.AddRange(hand);
            Hand.Sort();
            for (int i = 0; i < RummyRules.DeckSize; i++)
                if ((dealt & (1UL << i)) == 0) Pile.Add(i);
            var random = new DealRandom(OpeningSeed);
            random.Shuffle(Pile);
            Evaluate();
        }

        internal PracticeSession.Position PracticePosition()
        {
            // The table may still be animating the latest draw, or absent in a rules test.
            if (practice.Order.Length != Hand.Count || !Array.TrueForAll(practice.Order, Hand.Contains))
                practice.Remember(Hand, HandSort.Manual);
            return new PracticeSession.Position
            {
                Groups = Table, Hand = Hand.ToArray(), Pile = Pile.ToArray(), Selected = Selected,
                Score = Score, BestMultiplier = BestMultiplier, Last = LastPlay, Best = best,
                Order = practice.Order, Sorting = practice.Sorting
            };
        }

        internal void RestorePractice(PracticeSession.Position position)
        {
            Table = position.Groups;
            Hand.Clear();
            Hand.AddRange(position.Hand);
            Pile.Clear();
            Pile.AddRange(position.Pile);
            drawn.Clear();
            Score = position.Score;
            LastPlay = position.Last;
            best = position.Best;
            BestMultiplier = position.BestMultiplier;
            Evaluate();
            SelectMask(position.Selected);
        }
    }
}
