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
        private int displayed, previousScore;
        private float scoreStart, scoreTime = 1, rewardTime;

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

            // Only a committed play can start a score animation.
            int gain = r.Score - previousScore;
            previousScore = r.Score;
            if (gain != 0)
            {
                scoreStart = gain > 0 ? displayed : 0;
                scoreTime = gain > 0 ? 0 : 1;
            }
            rewardTime = gain > 0 ? .85f : 0;
            feedback.alpha = 1;
            feedback.text = gain > 0 ? "+" + gain : "";
            Update();
        }

        private void Update()
        {
            if (!Game || Game.Round == null) return;
            var r = Game.Round;
            pause.interactable = Game.Ready;
            if (rewardTime > 0)
            {
                rewardTime = Mathf.Max(0, rewardTime - Time.unscaledDeltaTime);
                feedback.alpha = Mathf.Clamp01(rewardTime / .2f);
                if (rewardTime == 0)
                {
                    feedback.text = "";
                    feedback.alpha = 1;
                }
            }
            if (rewardTime == 0 && !r.HasMoves && r.Selected == 0 && Game.Ready)
                feedback.text = r.CanRedraw ? "重抽消耗 1 次出牌" : "请换牌";

            float t = scoreTime = Mathf.Clamp01(scoreTime + Time.unscaledDeltaTime * 3.3f);
            int value = Mathf.RoundToInt(Mathf.Lerp(scoreStart, r.Score, 1-(1-t)*(1-t)*(1-t)));
            if (displayed != value || score.text.Length == 0)
            {
                displayed = value;
                score.text = value.ToString();
            }
            score.rectTransform.localScale = Vector3.one * (1 + .1f * Mathf.Sin(t*Mathf.PI));
        }
    }
}
