using UnityEngine;

namespace CatCard
{
    // Up to twelve complete melds fit in a deck. Try the possible row breaks only
    // when the board changes, keeping groups intact and cards as large as possible.
    internal sealed class BoardLayout
    {
        private const float Gap = .40f;
        private const float RowPitch = 1.55f;
        private readonly int[] rowStart = new int[RummyRules.DeckSize / 3 + 1];
        private readonly float[] rowWidths = new float[RummyRules.DeckSize / 3];
        private float step, width;
        public int Rows { get; private set; }
        public float Width => width;
        public float Stride => step * width;
        public float Gutter => (1 + Gap - step) * width;
        public int Begin(int row) => rowStart[row];
        public int End(int row) => rowStart[row + 1];
        public float Left(int row) => (1 - rowWidths[row]) * width * .5f;
        public float Height(int row) => 153 + ((Rows - 1) * .5f - row) * width * RowPitch;

        public void Fit(int[][] groups)
        {
            if (groups.Length == 0) { Rows = 0; return; }
            int cards = 0;
            foreach (var group in groups) cards += group.Length;
            step = cards < 8 ? 1.035f : .895f;
            int best = 0;
            float narrowest = float.MaxValue;
            width = 0;
            for (int cuts = 0; cuts < (1 << (groups.Length - 1)); cuts++)
            {
                int rows = 1;
                float units = 0, longest = 0;
                for (int i = 0; i < groups.Length; i++)
                {
                    units += 1 + (groups[i].Length - 1) * step;
                    longest = Mathf.Max(longest, units);
                    if ((cuts & (1 << i)) != 0)
                    {
                        rows++;
                        units = 0;
                    }
                    else units += Gap;
                }
                float size = Mathf.Min(150, Mathf.Min(994 / longest, 258 / (rows * RowPitch)));
                if (size < width || (size == width && longest >= narrowest)) continue;
                best = cuts;
                width = size;
                narrowest = longest;
            }
            Rows = 0;
            rowStart[0] = 0;
            float span = 0;
            for (int i = 0; i < groups.Length; i++)
            {
                span += 1 + (groups[i].Length - 1) * step;
                if ((best & (1 << i)) == 0 && i < groups.Length - 1)
                {
                    span += Gap;
                    continue;
                }
                rowWidths[Rows++] = span;
                rowStart[Rows] = i + 1;
                span = 0;
            }
        }
    }
}
