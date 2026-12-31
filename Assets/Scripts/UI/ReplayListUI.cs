using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class ReplayListUI : UIBase
    {
        [Serializable]
        public sealed class Entry
        {
            public RectTransform root;
            public TMP_Text location, date, score, status, bestText;
            public Button full, best;
        }

        public Button dismiss;
        public Entry[] rows;
        public TMP_Text empty;
        public Graphic kitten;

        protected override void OnCreate()
        {
            dismiss.onClick.AddListener(Game.CloseReplayList);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].full.onClick.AddListener(() => Play(index, false));
                rows[i].best.onClick.AddListener(() => Play(index, true));
            }
        }

        protected override void OnOpen(object data)
        {
            var book = Game.Progress.Replays;
            empty.gameObject.SetActive(book.Count == 0);
            kitten.gameObject.SetActive(book.Count <= 3);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.root.gameObject.SetActive(i < book.Count);
                if (i >= book.Count) continue;
                var run = book[i];
                row.location.text = $"0{run.Stage + 1}  {RummyRound.Locations[run.Stage]}";
                row.date.text = run.Started?.ToString("MM月dd日 HH:mm") ?? "旧存档";
                row.score.text = "总分 " + run.TotalScore;
                row.status.text = Status(run, run == book.Latest);
                row.best.interactable = run.Best > 0;
                row.bestText.text = run.Best > 0 ? $"最佳一手 {run.Best}" : "暂无出牌";
            }
            if (book.Count > 0) rows[0].full.Select();
            else dismiss.Select();
        }

        protected override void OnHide()
        {
            if (Game && Game.Phase == GamePhase.Menu && UI.IsOpen<RecordUI>())
                UI.Find<RecordUI>().replay.Select();
        }

        private static string Status(ReplayRun run, bool latest)
        {
            if (run.Status == RoundStatus.Passed)
                return run.Stage == RummyRound.Locations.Length - 1 ? "已通关" : "已过关";
            if (run.Status == RoundStatus.Failed) return "未过关";
            return latest ? "进行中" : "已中断";
        }

        private void Play(int index, bool bestOnly)
        {
            var book = Game.Progress.Replays;
            if (index >= book.Count) return;
            var session = book[index].Open(bestOnly);
            if (session != null) Game.StartReplay(session);
        }
    }
}
