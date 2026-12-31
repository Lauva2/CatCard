using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class PracticeBarUI : UIBase
    {
        public Button undo, redo, restart, best, edit;
        public TMP_Text location, solution;
        private ScoredPlay shown;
        private bool ready;

        protected override void OnCreate()
        {
            undo.onClick.AddListener(() => Game.PracticeUndo());
            redo.onClick.AddListener(() => Game.PracticeRedo());
            restart.onClick.AddListener(() => Game.PracticeRestart());
            best.onClick.AddListener(() => Game.PracticeBest());
            edit.onClick.AddListener(() => Game.EditPractice());
        }

        protected override void OnOpen(object data)
        {
            location.text = "练习   " + RummyRound.Locations[Game.Practice.Round.Stage];
            Refresh(true);
        }

        private void Update()
        {
            if (!Game || Game.Practice == null) return;
            var session = Game.Practice;
            bool active = Game.Ready && !Game.Table.Holding;
            if (active != ready || active && (shown != session.Best || undo.interactable != session.CanUndo
                || redo.interactable != session.CanRedo)) Refresh(active);
        }

        private void Refresh(bool reveal)
        {
            var session = Game.Practice;
            ready = Game.Ready && !Game.Table.Holding;
            undo.interactable = ready && session.CanUndo;
            redo.interactable = ready && session.CanRedo;
            restart.interactable = edit.interactable = ready;
            best.interactable = ready && session.Best != null;
            // Wait until the refill arrives before revealing the next solution.
            if (!reveal) return;
            shown = session.Best;
            solution.text = shown != null ? "最优解  " + shown.Total + " 分" : "暂无解法";
        }
    }
}
