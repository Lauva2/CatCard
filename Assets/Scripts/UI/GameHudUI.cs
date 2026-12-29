using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class GameHudUI : UIBase
    {
        public TMP_Text stageName, score, target, pile, feedback;
        public Button pause;
        public Image[] portraits;
        public Sprite[] cats;
        private int displayed, settled, scoreStart;
        private float scoreTime = 1, rewardTime;
        private int activePortraits;
        private bool forcedMove;

        protected override void OnCreate() => pause.onClick.AddListener(Game.Pause);

        public void Refresh()
        {
            var r = Game.Round;
            if (r == null) return;
            stageName.text = "0" + (r.Stage + 1) + "   " + RummyRound.Locations[r.Stage];
            target.text = "/ " + r.Target;
            pile.text = r.Pile.Count.ToString();
            portraits[0].sprite = cats[0];
            portraits[1].gameObject.SetActive(r.Stage > 0);
            portraits[2].gameObject.SetActive(r.Stage > 1);
            if (r.Stage > 0) portraits[1].sprite = cats[(r.Cats & Partners.Orange) != 0 ? 1 : 2];
            if (r.Stage > 1) portraits[2].sprite = cats[(r.Cats & Partners.Calico) != 0 ? 3 : 4];

            if (r.Score == 0)
            {
                displayed = settled = scoreStart = activePortraits = 0;
                scoreTime = 1;
                score.text = "0";
                score.rectTransform.localScale = Vector3.one;
                foreach (var portrait in portraits) portrait.rectTransform.localScale = Vector3.one;
            }
            if (r.Score == 0 || r.Score != settled || forcedMove)
            {
                forcedMove = false;
                rewardTime = 0;
                feedback.text = "";
                feedback.alpha = 1;
            }
        }

        // The round commits immediately. Presentation waits for the last new card
        // to land, including when the round ends without a refill.
        internal void Award()
        {
            var r = Game.Round;
            int gain = r.Score - settled;
            if (gain <= 0) return;
            scoreStart = displayed;
            settled = r.Score;
            scoreTime = 0;
            rewardTime = .77f;
            feedback.text = "+" + gain;
            feedback.alpha = 1;
            activePortraits = r.LastPlay.Moved ? 1 : 0;
            var bonuses = r.LastPlay.Bonuses;
            if ((bonuses & (Partners.Orange | Partners.Ragdoll)) != 0) activePortraits |= 2;
            if ((bonuses & (Partners.Calico | Partners.Black)) != 0) activePortraits |= 4;
        }

        private void Update()
        {
            if (!Game || Game.Round == null) return;
            var r = Game.Round;
            pause.interactable = Game.Ready;
            if (Game.IsBlocked) return;
            if (rewardTime > 0)
            {
                rewardTime = Mathf.Max(0, rewardTime - Time.unscaledDeltaTime);
                feedback.alpha = Mathf.Clamp01(rewardTime / .18f);
                if (rewardTime == 0)
                {
                    feedback.text = "";
                    feedback.alpha = 1;
                }
            }
            if (!forcedMove && rewardTime == 0 && !r.HasMoves && r.Selected == 0 && Game.Ready)
            {
                feedback.text = r.CanRedraw ? "重抽消耗 1 次出牌" : "请换牌";
                forcedMove = true;
            }

            if (scoreTime >= 1) return;
            float t = scoreTime = Mathf.Clamp01(scoreTime + Time.unscaledDeltaTime / .32f);
            int value = Mathf.RoundToInt(Mathf.Lerp(scoreStart, settled, 1-(1-t)*(1-t)*(1-t)));
            if (displayed != value)
            {
                displayed = value;
                score.text = value.ToString();
            }
            float wave = Mathf.Sin(t * Mathf.PI);
            score.rectTransform.localScale = Vector3.one * (1 + .1f * wave);
            for (int i = 0; i < portraits.Length; i++)
                if ((activePortraits & (1 << i)) != 0)
                    portraits[i].rectTransform.localScale = Vector3.one * (1 + .18f * wave);
        }
    }
}
