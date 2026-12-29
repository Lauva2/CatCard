using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class GameHudUI : UIBase
    {
        public TMP_Text stageName, score, target, hands, swaps, pile, tableLabel, bonus, buddies;
        public Image progress, previewProgress;
        public Button rules, pause;
        public Image[] portraits;
        public Sprite[] cats;
        private int displayed, previousScore;
        private float scoreStart, scoreTime;

        protected override void OnCreate()
        {
            rules.onClick.AddListener(Game.Rules);
            pause.onClick.AddListener(Game.Pause);
        }

        public void Refresh()
        {
            var r = Game.Round;
            if (r == null) return;
            stageName.text = "0" + (r.Stage + 1) + "    " + RummyRound.Locations[r.Stage];
            target.text = "/ " + r.Target;
            hands.text = r.Hands.ToString();
            swaps.text = r.Swaps.ToString();
            pile.text = "牌堆   " + r.Pile.Count;
            var m = r.Preview;
            previewProgress.fillAmount = (r.Score + (m?.Total ?? 0)) / (float)r.Target;
            tableLabel.text = m != null ? "" : r.LastPlay == null ? "牌桌" : "上一手   +" + r.LastPlay.Total;
            bonus.text = m == null ? "" : Bonuses(r, m);
            if (previousScore != r.Score)
            {
                previousScore = r.Score;
                scoreStart = r.Score > displayed ? displayed : 0;
                scoreTime = 0;
            }
            string team = "狸花猫  ·  搬家";
            portraits[0].sprite = cats[0];
            portraits[1].gameObject.SetActive(r.Stage > 0);
            portraits[2].gameObject.SetActive(r.Stage > 1);
            if (r.Stage > 0)
            {
                int pet = (r.Cats & Partners.Orange) != 0 ? 1 : 2;
                portraits[1].sprite = cats[pet];
                team += pet == 1 ? "\n橘猫  ·  加餐" : "\n布偶猫  ·  轻步";
            }
            if (r.Stage > 1)
            {
                int pet = (r.Cats & Partners.Calico) != 0 ? 3 : 4;
                portraits[2].sprite = cats[pet];
                team += pet == 3 ? "\n三花猫  ·  追线" : "\n黑猫  ·  点名";
            }
            buddies.text = team;
            Update();
        }

        private static string Bonuses(RummyRound round, ScoredPlay move)
        {
            string line = $"点数 {move.Points}   ";
            if (move.Run) line += "顺子 +10   ";
            if (move.Set) line += "同点 +10   ";
            if ((round.Cats & Partners.Orange) != 0 && round.SelectedCount >= 3) line += "加餐 +10   ";
            if (move.Dual) line += "双搭 +1倍   ";
            if (move.Moved) line += "搬家 +1倍   ";
            if ((round.Cats & Partners.Ragdoll) != 0 && round.SelectedCount <= 2) line += "轻步 +2倍   ";
            if ((round.Cats & Partners.Calico) != 0 && move.Run) line += "追线 +1倍   ";
            if ((round.Cats & Partners.Black) != 0 && move.Set) line += "点名 +1倍";
            return line.TrimEnd();
        }

        private void Update()
        {
            if (!Game || Game.Round == null) return;
            rules.interactable = pause.interactable = Game.Ready;
            float t = scoreTime = Mathf.Clamp01(scoreTime + Time.unscaledDeltaTime * 3.3f);
            int value = Mathf.RoundToInt(Mathf.Lerp(scoreStart, Game.Round.Score, 1-(1-t)*(1-t)*(1-t)));
            if (displayed != value || score.text.Length == 0)
            {
                displayed = value;
                score.text = value.ToString();
            }
            score.rectTransform.localScale = Vector3.one * (1 + .13f * Mathf.Sin(t*Mathf.PI));
            progress.fillAmount = value / (float)Game.Round.Target;
        }
    }
}
