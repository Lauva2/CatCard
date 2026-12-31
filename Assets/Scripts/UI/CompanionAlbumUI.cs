using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatCard.UI
{
    // Both entry points use the same open book. All changes are local until departure.
    public sealed partial class CompanionAlbumUI : UIBase
    {
        public Texture2D albumArt, cardBack;
        public TMP_FontAsset font;
        public CompanionCatalog catalog;
        public Sprite actionButton, speaker, mutedSpeaker, paw, rounded;

        private const int Columns = 5;
        private const float OpenTime = .36f, HopTime = .31f;
        private sealed class Tile
        {
            public TableButton button;
            public Image frame, paper, tint;
            public RawImage portrait;
            public TMP_Text label;
            public Color color;
        }

        private sealed class SkillRow
        {
            public RectTransform heading;
            public TMP_Text name, frequency, description;

            public void Bind(CompanionSkill skill)
            {
                heading.anchoredPosition = new Vector2(300, skill == null ? -56 : -25);
                name.text = skill?.displayName ?? "待定";
                frequency.text = skill?.Frequency ?? "";
                description.text = skill == null ? "" : Regex.Replace(TwoLines(skill.Description),
                    @"\d+(?:\.\d+)?", "<color=#A43F20><b>$0</b></color>");
            }
        }

        // Split the configured copy before inserting TMP tags. Respect any designer-authored breaks.
        private static string TwoLines(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length < 16 || text.Contains("\n")) return text;
            int split = text.Length;
            for (int i = 1; i < text.Length; i++)
            {
                if ("。，；".IndexOf(text[i - 1]) < 0) continue;
                if (Math.Abs(2 * i - text.Length) < Math.Abs(2 * split - text.Length)) split = i;
            }
            return split == text.Length ? text : text.Insert(split, "\n");
        }

        private Tile[] tiles;
        private readonly Tile[] looks = new Tile[2];
        private readonly RawImage[] cards = new RawImage[3];
        private readonly List<TableButton> tabOrder = new List<TableButton>(7);
        private bool[] alternate;
        private int selected;
        private bool collection, keyboard;
        private float opening, hopping, confirmAfter;
        private CanvasGroup book;
        private RectTransform left, right, check, focus, skills, biography, startingDeck, cardCollection;
        private RawImage portrait;
        private Vector2 portraitHome;
        private TableButton back, sound, changeLook, depart, deckButton, focused;
        private GameObject menuFocus;
        private Image speakerIcon;
        private TMP_Text heading, catName, appearance, description, departLabel;
        private SkillRow passive, active;
        private CatCompanion Current => catalog.companions[selected];
        private bool Blocked => Game.Phase != GamePhase.Menu || Game.PopupPending ||
                                UI.IsOpen<SoundUI>() || UI.IsOpen<NewGameUI>() || UI.IsOpen<AlbumUI>();

        protected override void OnCreate()
        {
            alternate = new bool[catalog.companions.Length];
            BuildBook();
        }

        protected override void OnOpen(object data)
        {
            menuFocus = EventSystem.current?.currentSelectedGameObject;
            UI.Find<MainMenuUI>()?.SetCovered(true);
            collection = data is true;
            confirmAfter = 0;
            keyboard = false;
            opening = hopping = 0;
            int saved = Array.FindIndex(catalog.companions, c => c.id == Game.SelectedCompanionId);
            selected = saved >= 0 ? saved : Mathf.Max(0, Array.FindIndex(catalog.companions, c => c.id == "C07"));
            for (int i = 0; i < alternate.Length; i++)
            {
                var cat = catalog.companions[i];
                alternate[i] = i == saved ? Game.SelectedAlternate && cat.alternatePortrait : cat.ShowingAlternate;
                RefreshTile(i);
            }
            focused = tiles[selected].button;
            focus.gameObject.SetActive(false);
            book.interactable = false;
            EventSystem.current?.SetSelectedGameObject(null);
            SetMode();
            RefreshSettings();
            OpenBook(0);
            Game.Sound.Touch(TableAccent.Kind.Book);
        }

        protected override void OnHide()
        {
            var events = EventSystem.current;
            if (events && events.currentSelectedGameObject &&
                events.currentSelectedGameObject.transform.IsChildOf(transform))
                events.SetSelectedGameObject(null);
            UI.Find<MainMenuUI>()?.SetCovered(false);
            if (events && !events.currentSelectedGameObject && menuFocus && menuFocus.activeInHierarchy)
                events.SetSelectedGameObject(menuFocus);
            menuFocus = null;
        }

        private void Update()
        {
            if (opening < OpenTime)
            {
                opening = Mathf.Min(OpenTime, opening + Time.unscaledDeltaTime);
                OpenBook(opening / OpenTime);
            }
            if (hopping > 0)
            {
                hopping = Mathf.Max(0, hopping - Time.unscaledDeltaTime);
                float t = 1 - hopping / HopTime;
                float lift = 4 * t * (1 - t);
                portrait.rectTransform.anchoredPosition = portraitHome + Vector2.up * (lift * 14);
                portrait.rectTransform.localRotation = Quaternion.Euler(0, 0, lift * (2 * t - 1) * 6);
            }
            bool available = opening >= OpenTime && !Blocked;
            if (book.interactable != available)
            {
                book.interactable = available;
                if (!available) return;
                RefreshSettings();
                Focus(focused);
            }
            if (available) Navigate();
        }

        private void OpenBook(float t)
        {
            // Both halves pivot at the binding. The full-screen blocker stays flat.
            float angle = 74 * (1 - t) * (1 - t) * (1 - t);
            left.localRotation = Quaternion.Euler(0, -angle, 0);
            right.localRotation = Quaternion.Euler(0, angle, 0);
            book.alpha = Mathf.Min(1, t * 3.2f);
        }

        private void RefreshSettings()
        {
            speakerIcon.sprite = Game.Sound.Muted ? mutedSpeaker : speaker;
            var style = Game.Progress.Collection.Back;
            var texture = style == 0 ? cardBack : Game.Deck.SkinBack(style);
            foreach (var card in cards) card.texture = texture ? texture : cardBack;
        }

        private void RefreshTile(int index)
        {
            var cat = catalog.companions[index];
            var tile = tiles[index];
            bool chosen = index == selected;
            tile.portrait.texture = alternate[index] ? cat.alternatePortrait : cat.portrait;
            tile.portrait.rectTransform.sizeDelta = Fit(tile.portrait.texture, 105, tile.frame.rectTransform.sizeDelta.y - 40);
            tile.frame.color = chosen ? Gold : Edge;
            tile.paper.color = chosen ? Green : Cream;
            tile.tint.color = chosen ? Ink(0xFFDC7C) : tile.color;
            tile.label.color = chosen ? Cream : Brown;
            var rect = tile.frame.rectTransform;
            rect.localRotation = Quaternion.Euler(0, 0, chosen ? 2 : 0);
            rect.localScale = Vector3.one * (chosen ? 1.05f : 1);
        }

        private void SetMode()
        {
            heading.text = collection ? "猫咪收藏" : "选择伙伴";
            startingDeck.gameObject.SetActive(!collection);
            cardCollection.gameObject.SetActive(collection);
            deckButton.enabled = collection;
            deckButton.targetGraphic.raycastTarget = collection;
            departLabel.text = collection ? "选它开局" : "一起出发";
            skills.gameObject.SetActive(!collection);
            biography.gameObject.SetActive(collection);
            RefreshPage();
        }

        private void RefreshPage()
        {
            var cat = Current;
            bool second = alternate[selected];
            catName.text = cat.displayName;
            appearance.text = cat.appearance;
            if (!collection && !string.IsNullOrWhiteSpace(cat.playStyle))
                appearance.text += "  <color=#C48B42>·</color>  <color=#145950>" + cat.playStyle + "</color>";
            var tile = tiles[selected];
            portrait.texture = tile.portrait.texture;
            portrait.rectTransform.sizeDelta = Fit(portrait.texture, 312, 287);
            portrait.rectTransform.anchoredPosition = portraitHome;
            portrait.rectTransform.localRotation = Quaternion.identity;
            var slot = (RectTransform)tile.button.transform;
            check.anchoredPosition = slot.anchoredPosition + slot.sizeDelta * .48f;
            changeLook.gameObject.SetActive(!collection && cat.alternatePortrait);
            if (!collection)
            {
                passive.Bind(catalog.PassiveFor(cat));
                active.Bind(catalog.ActiveFor(cat));
                return;
            }
            description.text = TwoLines(second && !string.IsNullOrWhiteSpace(cat.alternateDescription)
                ? cat.alternateDescription : cat.description);
            description.rectTransform.anchoredPosition = new Vector2(300, cat.alternatePortrait ? -55 : -109);
            for (int i = 0; i < looks.Length; i++)
            {
                var look = looks[i];
                look.button.gameObject.SetActive(cat.alternatePortrait);
                if (!cat.alternatePortrait) continue;
                bool chosen = (i == 1) == second;
                look.portrait.texture = i == 0 ? cat.portrait : cat.alternatePortrait;
                look.portrait.rectTransform.sizeDelta = Fit(look.portrait.texture, 83, 85);
                look.frame.color = chosen ? Green : Edge;
                look.paper.color = chosen ? Ink(0xF6D99A) : Cream;
                look.tint.gameObject.SetActive(chosen);
            }
        }

        private void Choose(int index)
        {
            if (index == alternate.Length)
            {
                // A second roll should always reveal a different cat.
                index = (selected + UnityEngine.Random.Range(1, alternate.Length)) % alternate.Length;
            }
            int previous = selected;
            selected = index;
            RefreshTile(previous);
            RefreshTile(selected);
            Focus(tiles[selected].button);
            Greet();
        }

        private void Wear(bool second)
        {
            alternate[selected] = second && Current.alternatePortrait;
            RefreshTile(selected);
            Greet();
        }

        private void Greet()
        {
            RefreshPage();
            hopping = HopTime;
            Game.Sound.Touch(TableAccent.Kind.Kitten);
        }

        private void Confirm()
        {
            if (Time.unscaledTime < confirmAfter) return;
            confirmAfter = Time.unscaledTime + .4f;
            if (collection)
            {
                collection = false;
                SetMode();
                Focus(tiles[selected].button);
                Game.Sound.Touch(TableAccent.Kind.Book);
                return;
            }
            Game.DepartWithCompanion(Current.id, alternate[selected]);
        }

        // Navigation stays inside the book, including when the menu remains visible behind it.
        private void Focus(TableButton target)
        {
            focused = target;
            target.Select();
            focus.gameObject.SetActive(keyboard);
            if (!keyboard) return;
            focus.SetParent(target.transform, false);
            focus.SetAsLastSibling();
        }

        private void Navigate()
        {
            if (keyboard && Input.GetMouseButtonDown(0))
            {
                keyboard = false;
                focus.gameObject.SetActive(false);
            }
            bool tab = Input.GetKeyDown(KeyCode.Tab);
            int dx = Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : Input.GetKeyDown(KeyCode.RightArrow) ? 1 : 0;
            int dy = Input.GetKeyDown(KeyCode.UpArrow) ? -1 : Input.GetKeyDown(KeyCode.DownArrow) ? 1 : 0;
            if (!tab && dx == 0 && dy == 0) return;
            keyboard = true;
            var cat = tiles[selected].button;
            var outfit = collection ? looks[0].button : changeLook;
            var first = Current.alternatePortrait ? outfit : depart;
            int index = Array.FindIndex(tiles, tile => tile.button == focused);
            if (tab)
            {
                // The roster is one tab stop. Arrow keys move within its two-dimensional grid.
                tabOrder.Clear();
                tabOrder.Add(cat);
                if (collection) tabOrder.Add(deckButton);
                if (Current.alternatePortrait)
                {
                    tabOrder.Add(outfit);
                    if (collection) tabOrder.Add(looks[1].button);
                }
                tabOrder.Add(depart);
                tabOrder.Add(back);
                tabOrder.Add(sound);
                int current = index >= 0 ? 0 : tabOrder.IndexOf(focused);
                int step = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1;
                Focus(tabOrder[(current + tabOrder.Count + step) % tabOrder.Count]);
                return;
            }
            if (index >= 0)
            {
                int next = index + dx + dy * Columns;
                if (next < 0 || dx < 0 && index % Columns == 0) Focus(back);
                else if (collection && dy > 0 && next >= tiles.Length) Focus(deckButton);
                else if (next >= tiles.Length || dx > 0 && index % Columns == Columns - 1) Focus(first);
                else if (next == alternate.Length) Focus(tiles[next].button);
                else Choose(next);
            }
            else if (focused == back || focused == sound)
                Focus(dy != 0 ? cat : focused == back ? sound : back);
            else if (focused == deckButton) Focus(dx > 0 ? depart : cat);
            else if (focused == depart && collection && dx < 0) Focus(deckButton);
            else if (focused == depart) Focus(dy < 0 && Current.alternatePortrait ? outfit : cat);
            else if (focused == looks[0].button && dx > 0) Focus(looks[1].button);
            else if (focused == looks[1].button && dx < 0) Focus(looks[0].button);
            else Focus(dx < 0 ? cat : dy < 0 ? sound : depart);
        }
    }
}
