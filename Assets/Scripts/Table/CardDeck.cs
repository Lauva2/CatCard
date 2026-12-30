using UnityEngine;

namespace CatCard
{
    // These are the nested prefab instances in the gallery. Only the cards in use are cloned.
    public sealed class CardDeck : MonoBehaviour
    {
        public const string Address = "Cards/Deck";

        [SerializeField] private CardView[] cards;
        [SerializeField] private Material previewPaper;
        internal Material PreviewPaper => previewPaper;
        public int Count => cards?.Length ?? 0;
        public CardView this[int id] => cards[id];
    }
}
