using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class PracticeSetupUI : UIBase
    {
        public Button dismiss, clear, example, start, chooseHand, chooseTable;
        public Button[] locations, cards;
        public TMP_Text handCount, tableCount, status;
        public Graphic handMark, tableMark;
        public Graphic[] locationMarks;
        public TMP_Text[] locationNames;
        public Image[] ribbons;
        public TMP_Text[] assignments;
        public Color handColor, tableColor, paper, ink, warning;

        private readonly List<int> hand = new List<int>(RummyRound.HandSize);
        private readonly List<int> table = new List<int>();
        private int stage;
        private bool editingHand;

        protected override void OnCreate()
        {
            dismiss.onClick.AddListener(() => Game.ClosePracticeSetup());
            start.onClick.AddListener(Begin);
            clear.onClick.AddListener(Clear);
            example.onClick.AddListener(() => Load(PracticeSession.Example(), false));
            chooseHand.onClick.AddListener(() => Choose(true));
            chooseTable.onClick.AddListener(() => Choose(false));
            for (int i = 0; i < locations.Length; i++)
            {
                int index = i;
                locations[i].onClick.AddListener(() => SetStage(index));
            }
            for (int i = 0; i < cards.Length; i++)
            {
                int id = i;
                cards[i].onClick.AddListener(() => Toggle(id));
            }
        }

        protected override void OnOpen(object data)
        {
            Load(Game.Practice ?? PracticeSession.Example(), true);
        }

        private void Load(PracticeSession session, bool useStage)
        {
            if (useStage) SetStage(session.Round.Stage);
            hand.Clear();
            hand.AddRange(session.InitialHand);
            table.Clear();
            foreach (var group in session.InitialTable) table.AddRange(group);
            Choose(hand.Count < RummyRound.HandSize);
        }

        private void SetStage(int index)
        {
            stage = index;
            for (int i = 0; i < locationMarks.Length; i++)
                Highlight(locations[i], locationMarks[i], locationNames[i], tableColor, stage == i);
        }

        private void Highlight(Button button, Graphic mark, TMP_Text text, Color accent, bool active)
        {
            button.targetGraphic.color = active ? accent : paper;
            mark.enabled = active;
            text.color = active ? paper : accent;
        }

        private void Clear()
        {
            hand.Clear();
            table.Clear();
            Choose(true);
        }

        private void Choose(bool toHand)
        {
            editingHand = toHand;
            Highlight(chooseHand, handMark, handCount, handColor, toHand);
            Highlight(chooseTable, tableMark, tableCount, tableColor, !toHand);
            Refresh();
        }

        private void Toggle(int id)
        {
            // Clicking an assigned card always removes it, even in the other tab.
            if (!hand.Remove(id) && !table.Remove(id))
            {
                if (editingHand && hand.Count >= RummyRound.HandSize)
                {
                    Status("手牌已满，可移除一张或改选桌牌", true);
                    return;
                }
                (editingHand ? hand : table).Add(id);
            }
            if (Game.Sound) Game.Sound.TapKey();
            Refresh();
        }

        private void Refresh()
        {
            handCount.text = "手牌  " + hand.Count + " / " + RummyRound.HandSize;
            tableCount.text = "桌牌  " + table.Count;
            for (int i = 0; i < cards.Length; i++)
            {
                bool inHand = hand.Contains(i);
                bool assigned = inHand || table.Contains(i);
                ribbons[i].gameObject.SetActive(assigned);
                if (!assigned) continue;
                ribbons[i].color = inHand ? handColor : tableColor;
                assignments[i].text = inHand ? "手牌" : "桌牌";
            }

            clear.interactable = hand.Count + table.Count > 0;
            bool legal = table.Count == 0 || PracticeSolver.Arrange(table) != null;
            start.interactable = hand.Count > 0 && legal;
            if (!legal) Status("桌牌需全部组成顺子或同点组", true);
            else if (hand.Count == 0) Status("至少选择一张手牌", true);
            else if (table.Count == 0 && hand.Count < 3) Status("空桌不足 3 张，换牌会补至 8 张", false);
            else if (editingHand && hand.Count == RummyRound.HandSize) Status("手牌已满，点已选牌移除", false);
            else Status(editingHand ? "点牌加入手牌，再点移除" : "点牌加入桌牌，再点移除", false);
        }

        private void Status(string message, bool error)
        {
            status.text = message;
            status.color = error ? warning : ink;
        }

        private void Begin()
        {
            if (PracticeSession.TryCreate(stage, table, hand, out var session, out string error))
                Game.StartPractice(session);
            else Status(error, true);
        }
    }
}
