using UnityEngine;

namespace CatCard
{
    // Only the paper and four inks change. The 52 original prints still supply
    // every pip, index and portrait, including the moving court plates.
    [System.Serializable]
    internal struct CardSkin
    {
        public Texture2D sample, back, paper;
        public Color[] inks;

        private static readonly int Stock = Shader.PropertyToID("_SkinPaper");
        private static readonly int Ink = Shader.PropertyToID("_SkinInk");

        internal void Apply(MaterialPropertyBlock block, int card)
        {
            if (!paper || inks == null || inks.Length != 4)
            {
                block.SetVector(Ink, Vector4.zero);
                return;
            }
            Color ink = inks[RummyRules.Suit(card)].linear;
            ink.a = RummyRules.Rank(card) >= 11 ? 2 : 1;
            block.SetTexture(Stock, paper);
            block.SetVector(Ink, ink);
        }
    }
}
