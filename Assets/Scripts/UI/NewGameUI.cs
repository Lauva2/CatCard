using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class NewGameUI : UIBase
    {
        public Button cancel, confirm;
        public TMP_Text savedStage, title, warning, confirmText;
        internal enum Prompt { Replace, Quit }
        private Prompt prompt;

        protected override void OnCreate()
        {
            cancel.onClick.AddListener(Hide);
            confirm.onClick.AddListener(Confirm);
        }

        private void Confirm()
        {
            if (prompt == Prompt.Quit) Game.Quit();
            else Game.ConfirmNewGame();
        }

        protected override void OnOpen(object data)
        {
            cancel.Select();
            prompt = data is Prompt mode ? mode : Prompt.Replace;
            bool quit = prompt == Prompt.Quit;
            title.text = quit ? "退出游戏" : "新游戏";
            confirmText.text = quit ? "退出" : "开始新局";
            if (quit)
            {
                savedStage.text = "要离开猫猫牌吗？";
                warning.text = Game.Progress.CanContinue ? "下次可以继续当前牌局" : "";
            }
            else
            {
                warning.text = "开始新游戏将替换当前进度";
                int stage = Game.Progress.SavedStage;
                savedStage.text = "第 " + (stage + 1) + " 关   " + RummyRound.Locations[stage];
            }
        }
    }
}
