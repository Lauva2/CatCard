using UnityEngine;

namespace CatCard
{
    // These are the nested prefab instances in the gallery. Only the cards in use are cloned.
    public sealed class CardDeck : MonoBehaviour
    {
        public const string Address = "Cards/Deck";

        [SerializeField] private CardView[] cards;
        [SerializeField] private Material previewPaper;
        [SerializeField] private CardSkin[] skins;
        [SerializeField] private Texture2D linen;
        [SerializeField] private Texture2D portraitPlates;
        [SerializeField] private Texture2D[] portraitParts;
        internal Texture2D Linen => linen;
        internal Texture2D Plates => portraitPlates;
        internal Texture2D Parts(int rank) => portraitParts[rank - 11];
        internal Material PreviewPaper => previewPaper;
        internal CardSkin Skin(int style) =>
            skins == null || skins.Length == 0 ? default : skins[(uint)style < skins.Length ? style : 0];
        internal Texture2D SkinFront(int style) => Skin(style).sample;
        internal Texture2D SkinBack(int style) => Skin(style).back;
        public int Count => cards?.Length ?? 0;
        public CardView this[int id] => cards[id];
    }
}
