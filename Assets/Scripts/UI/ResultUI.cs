using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class ResultUI : UIBase
    {
        public Button again, menu;
        public TMP_Text title, score, againText;

        protected override void OnCreate()
        {
            again.onClick.AddListener(Game.Next);
            menu.onClick.AddListener(Game.ReturnToMenu);
        }

        protected override void OnOpen(object data)
        {
            var r = Game.Round;
            bool passed = r.Status == RoundStatus.Passed;
            bool finished = passed && r.Stage == RummyRound.Locations.Length - 1;
            title.text = !passed ? "未过关" : finished ? "全部通关" : "顺利过关";
            score.text = r.Score + "  /  " + r.Target;
            againText.text = !passed ? "重试本关" : finished ? "再来一局" : "下一关";
        }
    }
}
