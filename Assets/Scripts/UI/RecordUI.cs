using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class RecordUI : UIBase
    {
        public Button dismiss, replay;
        public TMP_Text stage, hand, factor, plays;
        public TMP_Text runs, sets, multiple, dual, regroups;

        protected override void OnCreate()
        {
            dismiss.onClick.AddListener(Hide);
            replay.onClick.AddListener(Game.ReplayList);
        }

        protected override void OnOpen(object data)
        {
            var p = Game.Progress;
            stage.text = p.BestStage.ToString();
            hand.text = p.BestHand.ToString();
            factor.text = "×" + p.BestFactor;
            plays.text = p.Plays.ToString();
            runs.text = p.Runs.ToString();
            sets.text = p.Sets.ToString();
            multiple.text = p.Multiple.ToString();
            dual.text = p.Dual.ToString();
            regroups.text = p.Regroups.ToString();
            replay.Select();
        }
    }
}
