using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    // Fixed suit/rank slots deliberately reveal no information about draw order.
    public sealed class StockUI : UIBase
    {
        public TMP_Text total;
        public TMP_Text[] counts;
        public RawImage[] cards;
        private readonly int[] inSuit = new int[RummyRules.SuitCount];

        protected override void OnOpen(object data)
        {
            var pile = Game.Round.Pile;
            ulong mask = 0;
            System.Array.Clear(inSuit, 0, inSuit.Length);
            foreach (int id in pile)
            {
                mask |= 1UL << id;
                inSuit[RummyRules.Suit(id)]++;
            }
            for (int id = 0; id < cards.Length; id++)
                cards[id].enabled = (mask & (1UL << id)) != 0;
            for (int i = 0; i < counts.Length; i++)
                counts[i].text = inSuit[i].ToString();
            total.text = pile.Count + " / " + RummyRules.DeckSize;
        }
    }
}
