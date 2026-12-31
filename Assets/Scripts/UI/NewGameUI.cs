using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class NewGameUI : UIBase
    {
        public Button cancel, confirm;
        public TMP_Text savedStage;

        protected override void OnCreate()
        {
            cancel.onClick.AddListener(Hide);
            confirm.onClick.AddListener(Game.ConfirmNewGame);
        }

        protected override void OnOpen(object data)
        {
            cancel.Select();
            int stage = Game.Progress.SavedStage;
            savedStage.text = "第 " + (stage + 1) + " 关   " + RummyRound.Locations[stage];
        }
    }
}
