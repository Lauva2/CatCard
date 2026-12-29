using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class HandUI : UIBase
    {
        public Button submit, swap, hint;
        public TMP_Text submitText, hintText, preview, status;
        private bool wasBusy;

        protected override void OnCreate()
        {
            submit.onClick.AddListener(Game.Submit);
            swap.onClick.AddListener(Game.Exchange);
            hint.onClick.AddListener(Game.Hint);
        }

        public void Refresh()
        {
            var r = Game.Round;
            if (r == null) return;
            var move = r.Preview;
            submitText.text = r.CanRedraw ? "重抽整手" : "出  牌";
            hintText.text = r.Selected == 0 ? "提 示" : "取 消";
            if (move != null)
            {
                preview.text = $"{move.BaseScore}  ×  {move.Multiplier}  =  <color=#FFD36C>{move.Total}</color>";
                status.text = r.Score + move.Total >= r.Target ? "本手可以过关" : "预计得分";
            }
            else
            {
                preview.text = r.Score >= r.Target ? "目标达成" : "还差  " + (r.Target - r.Score) + "  分";
                if (r.CanRedraw) status.text = "花费一手重抽";
                else if (r.Moves.Count == 0 && r.Status == RoundStatus.Playing) status.text = "请换牌";
                else if (r.Selected == 0) status.text = "本关进度";
                else status.text = r.Suggest() == null ? "无法成组" : "还需补牌";
            }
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
            submit.interactable = !wasBusy && (r.Preview != null || r.CanRedraw);
            swap.interactable = !wasBusy && r.CanSwap;
            hint.interactable = !wasBusy && (r.Selected != 0 || r.Moves.Count > 0);
        }
    }
}
