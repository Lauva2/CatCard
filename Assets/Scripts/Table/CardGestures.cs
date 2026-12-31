using UnityEngine;

namespace CatCard
{
    public sealed partial class CardTable
    {
        private bool sweeping, sweepAdds;
        private int sweepStart, sweepVisited;
        private int aim = -1;
        private Vector2 aimCenter, aimRadius;
        private int guideDrag;
        private float guideLife;

        private void BeginSweep(int id)
        {
            sweeping = true;
            sweepStart = round.Selected;
            sweepAdds = !round.IsSelected(id);
            sweepVisited = 1 << round.Hand.IndexOf(id);
            ApplySweep();
        }

        private void ContinueSweep(bool up, bool overUI)
        {
            if (!overUI)
            {
                // Sample the segment too. At low frame rates a single mouse event
                // can cross the entire fan, including cards raised by selection.
                int count = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(lastPointer, cursor) / (handSpacing * .28f)), 1, 64);
                for (int i = 1; i <= count; i++)
                {
                    var point = Vector2.Lerp(lastPointer, cursor, (float)i / count);
                    hovered = Pick(tableCamera.ScreenPointToRay(Center + point * Scale));
                    if (hovered < 0) continue;
                    sweepVisited |= 1 << round.Hand.IndexOf(hovered);
                }
                ApplySweep();
            }
            lastPointer = cursor;
            if (up) FinishSweep(true);
        }

        private void ApplySweep()
        {
            int mask = sweepAdds ? sweepStart | sweepVisited : sweepStart & ~sweepVisited;
            if (mask == round.Selected) return;
            round.SelectMask(mask);
            RefreshSelection();
            game.Refresh();
            if (sweepAdds) game.Sound.Grab();
            else game.Sound.Release(Surface);
        }

        private void FinishSweep(bool commit)
        {
            sweeping = false;
            pressed = -1;
            hoverAge = 0;
            if (sweepStart == round.Selected) return;
            if (commit) game.OrderChanged();
            else
            {
                round.SelectMask(sweepStart);
                RefreshSelection();
                game.Refresh();
            }
        }

        // Lock a deliberate drop to the print, not its preview position. The
        // solver can move that exact sheet out from under a stationary pointer.
        private int TargetAt(Vector2 pixel)
        {
            if (aim >= 0 && Mathf.Abs(cursor.x - aimCenter.x) <= aimRadius.x &&
                Mathf.Abs(cursor.y - aimCenter.y) <= aimRadius.y) return aim;
            if (round.Preview(pressed) == null) return -1;
            var ray = tableCamera.ScreenPointToRay(pixel);
            CardView hit = null;
            Vector2 uv = default;
            foreach (var group in round.Table)
            foreach (int id in group)
            {
                var v = cards[id];
                if (hit && v.Height <= hit.Height || !v.Hit(ray, out var local)) continue;
                hit = v;
                uv = local;
            }
            if (!hit || Mathf.Abs(uv.x) > .72f || Mathf.Abs(uv.y) > .78f) return -1;
            int card = hit.CardId;
            if (RummyRules.Suit(card) != RummyRules.Suit(pressed) &&
                RummyRules.Rank(card) != RummyRules.Rank(pressed)) return -1;
            aimCenter = hit.Center;
            aimRadius = new Vector2(.51f, .72f) * hit.Target.Width;
            return card;
        }

        public void Reject() => Reject(-1, -1);

        private void Reject(int dragged, int target)
        {
            game.Sound.Invalid();
            if (target >= 0)
            {
                cards[dragged].Nudge();
                cards[target].Nudge();
                return;
            }
            int invalid = round.InvalidMask(dragged);
            for (int i = 0; i < round.Hand.Count; i++)
                if ((invalid & (1 << i)) != 0) cards[round.Hand[i]].Nudge();
            var completion = round.Completion(dragged);
            if (completion == null) return;
            // The hint is made only from this hand. Missing sheets have no
            // printed face, no score and never become a playable proposal.
            LookAt(-1);
            ClearPreview();
            Proposing = true;
            guideLife = 1.25f;
            guideDrag = dragged;
            faceUp.Clear();
            LayoutBoard(completion.Groups, BoardChange.Preview);
        }
    }
}
