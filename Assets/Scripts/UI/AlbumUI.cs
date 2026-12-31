using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class AlbumUI : UIBase
    {
        [Serializable]
        public sealed class Cat
        {
            public Button select;
            public Graphic mark;
            public Texture2D portrait;
            [Range(1, 13)] public int rank;
            public string nickname, breed, temperament;
            [TextArea(2, 3)] public string story;
        }

        [Serializable]
        public sealed class Print
        {
            public string title;
            public Button front, back;
            public RawImage faceMark, backMark, sample;
        }

        [Serializable]
        public sealed class Seal
        {
            public Button select;
            public RawImage pin;
            public Texture2D design;
            public TMP_Text label;
            public Graphic mark;
            public string clue, condition;
        }

        public Button dismiss;
        public Button[] tabs;
        public CanvasGroup[] spreads;

        [Header("宫廷猫咪")]
        public Cat[] cats;
        public RawImage portrait;
        public TMP_Text nickname, breed, temperament, story, total, finishes, high;
        public TMP_Text[] suits;

        [Header("牌面和牌背")]
        public Print[] prints;
        public Texture2D checkedMark, ring;
        public RawImage face, reverse;
        public TMP_Text faceTitle, backTitle, faceHeader, backHeader;

        [Header("成就")]
        public Seal[] seals;
        public RawImage largeSeal;
        public Texture2D empty;
        public TMP_Text stampName, clue, state, progress;

        private static readonly Color Active = new Color32(255, 209, 126, 255);
        private static readonly Color Rest = new Color32(40, 91, 83, 255);
        private static readonly Color Ink = new Color32(61, 42, 29, 255);
        private static readonly Color Ivory = new Color32(255, 244, 208, 255);
        private int page, currentCat, currentSeal;
        private bool editingBack;
        private float turn;
        private CollectionProgress Book => Game.Progress.Collection;

        protected override void OnCreate()
        {
            dismiss.onClick.AddListener(Hide);
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => OpenPage(index));
            }
            for (int i = 0; i < cats.Length; i++)
            {
                int index = i;
                cats[i].select.onClick.AddListener(() => SelectCat(index));
            }
            for (int i = 0; i < prints.Length; i++)
            {
                int index = i;
                prints[i].sample.texture = Game.Deck.SkinBack(index);
                prints[i].front.onClick.AddListener(() => ChoosePrint(true, index));
                prints[i].back.onClick.AddListener(() => ChoosePrint(false, index));
            }
            for (int i = 0; i < seals.Length; i++)
            {
                int index = i;
                seals[i].select.onClick.AddListener(() => SelectSeal(index));
            }
        }

        protected override void OnOpen(object data) => OpenPage(page, false);

        private void OpenPage(int index, bool sound = true)
        {
            page = index;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].targetGraphic.color = i == page ? Active : Rest;
                tabs[i].GetComponentInChildren<TMP_Text>().color = i == page ? Ink : Ivory;
                spreads[i].gameObject.SetActive(i == page);
            }
            if (page == 0) SelectCat(currentCat, false);
            if (page == 1)
            {
                ShowColumn(false);
                DisplayPrints();
            }
            if (page == 2) SelectSeal(currentSeal, false);
            if (sound) Game.Sound.TapCard();
            turn = 0;
            TurnPage();
        }

        private void SelectCat(int index, bool sound = true)
        {
            currentCat = index;
            for (int i = 0; i < cats.Length; i++)
            {
                cats[i].mark.enabled = i == index;
                cats[i].select.targetGraphic.color = i == index ? Active : Color.white;
            }
            var item = cats[index];
            portrait.texture = item.portrait;
            float ratio = (float)item.portrait.width / item.portrait.height;
            portrait.rectTransform.sizeDelta = new Vector2(310 * ratio, 310);
            nickname.text = item.nickname;
            breed.text = item.breed;
            temperament.text = item.temperament;
            story.text = item.story;
            int sum = 0;
            for (int suit = 0; suit < suits.Length; suit++)
            {
                int count = Book.Times(item.rank, suit);
                sum += count;
                suits[suit].text = count.ToString();
            }
            total.text = sum.ToString();
            finishes.text = Book.Finishes(item.rank).ToString();
            high.text = Book.High(item.rank).ToString();
            if (sound) Game.Sound.TapCard();
        }

        private void ChoosePrint(bool front, int index)
        {
            editingBack = !front;
            if (index == (front ? Book.Front : Book.Back)) return;
            Game.SetPrint(front, index);
            DisplayPrints();
            Game.Sound.TapCard();
        }

        private void DisplayPrints()
        {
            int a = Book.Front, b = Book.Back;
            for (int i = 0; i < prints.Length; i++)
            {
                prints[i].faceMark.texture = a == i ? checkedMark : ring;
                prints[i].backMark.texture = b == i ? checkedMark : ring;
            }
            face.texture = Game.Deck.SkinFront(a);
            reverse.texture = Game.Deck.SkinBack(b);
            faceTitle.text = prints[a].title;
            backTitle.text = prints[b].title;
        }

        private void SelectSeal(int index, bool sound = true)
        {
            currentSeal = index;
            for (int i = 0; i < seals.Length; i++)
            {
                var slot = seals[i];
                slot.label.text = CollectionProgress.Titles[i];
                slot.label.color = i == index ? new Color32(158, 61, 36, 255) : Ink;
                slot.pin.texture = Book.Earned(i) ? slot.design : empty;
                slot.mark.enabled = i == index;
            }
            // A locked medal has a hint and a paper impression. Only an earned
            // medal shows its enamel design and the exact way it was earned.
            bool unlocked = Book.Earned(index);
            largeSeal.texture = unlocked ? seals[index].design : empty;
            stampName.text = CollectionProgress.Titles[index];
            clue.text = unlocked ? seals[index].condition : seals[index].clue;
            state.text = unlocked ? "已获得" : "未获得";
            progress.text = "已收集   " + Book.EarnedCount + " / " + seals.Length;
            if (sound) Game.Sound.TapKey();
        }

        private void Update()
        {
            if (turn < 1)
            {
                turn = Mathf.Min(1, turn + Time.unscaledDeltaTime * 6);
                TurnPage();
            }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                bool previous = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                OpenPage((page + (previous ? -1 : 1) + tabs.Length) % tabs.Length);
            }
            int next = Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : Input.GetKeyDown(KeyCode.RightArrow) ? 1 : 0;
            if (page == 1)
            {
                if (Input.GetMouseButtonDown(0)) ShowColumn(false);
                int row = Input.GetKeyDown(KeyCode.UpArrow) ? -1 : Input.GetKeyDown(KeyCode.DownArrow) ? 1 : 0;
                if (next == 0 && row == 0) return;
                if (next != 0) editingBack = next > 0;
                ShowColumn(true);
                int current = editingBack ? Book.Back : Book.Front;
                if (row != 0) ChoosePrint(!editingBack, (current + row + prints.Length) % prints.Length);
                return;
            }
            if (next == 0) return;
            if (page == 0) SelectCat((currentCat + next + cats.Length) % cats.Length);
            if (page == 2) SelectSeal((currentSeal + next + seals.Length) % seals.Length);
        }

        private void ShowColumn(bool keyboard)
        {
            faceHeader.text = keyboard && !editingBack ? "· 牌面 ·" : "牌面";
            backHeader.text = keyboard && editingBack ? "· 牌背 ·" : "牌背";
        }

        private void TurnPage()
        {
            float t = Mathf.SmoothStep(0, 1, turn);
            spreads[page].alpha = .45f + .55f * t;
            spreads[page].transform.localScale = new Vector3(.98f + .02f * t, 1, 1);
        }
    }
}
