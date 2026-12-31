using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class HandUI : UIBase
    {
        public Button submit, swap, byRank, bySuit;
        public Graphic rankMark, suitMark;
        public TMP_Text submitText, hands, swaps;
        public RectTransform tip;
        public TMP_Text cardName, points;
        private int card = -1;
        private bool wasBusy;
        private HandSort sorting;

        protected override void OnCreate()
        {
            if (Game.Practice != null) hands.font = swaps.font = submitText.font;
            submit.onClick.AddListener(Game.Submit);
            submit.GetComponent<TableItem>().DisabledPress = () =>
            {
                if (Game.Ready && Game.Round.Selected != 0 && !Game.Round.CanPlay) Game.Table.Reject();
            };
            swap.onClick.AddListener(Game.Exchange);
            byRank.onClick.AddListener(() => Sort(HandSort.Rank));
            bySuit.onClick.AddListener(() => Sort(HandSort.Suit));
        }

        private void Sort(HandSort mode)
        {
            if (!Game.Ready) return;
            Game.Table.SortHand(mode);
            Buttons();
        }

        public void Refresh()
        {
            var r = Game.Round;
            if (r == null) return;
            submitText.text = r.CanRedraw ? "重抽" : "出牌";
            hands.text = r.IsPractice ? "∞" : r.Hands.ToString();
            swaps.text = r.IsPractice ? "∞" : r.Swaps.ToString();
            Buttons();
        }

        private void Update()
        {
            if (Game && Game.Table && Game.Round != null &&
                (Game.Table.Busy != wasBusy || Game.Table.Sorting != sorting)) Buttons();
        }

        private void LateUpdate()
        {
            if (!Game || !Game.Table) return;
            int id = Game.Table.HoveredHand(out var anchor);
            if (id >= 0) tip.anchoredPosition = anchor;
            if (id == card) return;
            card = id;
            tip.gameObject.SetActive(id >= 0);
            if (id < 0) return;
            cardName.text = RummyRules.Name(id);
            points.text = RummyRules.PipValue(id) + " 分";
        }

        private void Buttons()
        {
            var r = Game.Round;
            wasBusy = Game.Table.Busy;
            submit.interactable = !wasBusy && (r.CanPlay || r.CanRedraw);
            swap.interactable = !wasBusy && r.CanSwap;
            sorting = Game.Table.Sorting;
            byRank.interactable = bySuit.interactable = !wasBusy && r.Hand.Count > 1 && r.Status == RoundStatus.Playing;
            rankMark.enabled = sorting == HandSort.Rank;
            suitMark.enabled = sorting == HandSort.Suit;
        }
    }
}
