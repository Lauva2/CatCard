using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class HandUI : UIBase
    {
        public Button submit, swap;
        public TMP_Text submitText, hands, swaps;
        private bool wasBusy;

        protected override void OnCreate()
        {
            submit.onClick.AddListener(Game.Submit);
            swap.onClick.AddListener(Game.Exchange);
        }

        public void Refresh()
        {
            var r = Game.Round;
            if (r == null) return;
            submitText.text = r.CanRedraw ? "重抽" : "出牌";
            hands.text = r.Hands.ToString();
            swaps.text = r.Swaps.ToString();
            Buttons();
        }

        private void Update()
        {
            if (Game && Game.Table && Game.Round != null && Game.Table.Busy != wasBusy) Buttons();
        }

        private void Buttons()
        {
            var r = Game.Round;
            wasBusy = Game.Table.Busy;
            submit.interactable = !wasBusy && (r.CanPlay || r.CanRedraw);
            swap.interactable = !wasBusy && r.CanSwap;
        }
    }
}
