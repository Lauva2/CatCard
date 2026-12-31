using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    // Coordinates are in the 1600 x 900 reference canvas, measured from each page's top left.
    public sealed partial class CompanionAlbumUI
    {
        private static readonly Color Green = Ink(0x15554A), Brown = Ink(0x492715), Cream = Ink(0xFFF5DB);
        private static readonly Color Edge = Ink(0xC09051), Gold = Ink(0xF5BE58), Sepia = Ink(0x84522D);
        private static readonly Color Shadow = new Color32(78, 37, 14, 96);
        private static Color Ink(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private void BuildBook()
        {
            var shade = Plate(transform, "Blocker", 0, 0, 0, 0, new Color32(31, 12, 3, 83));
            Stretch(shade.rectTransform, 0);
            shade.raycastTarget = true;
            var root = Rect(transform, "Album", 0, 0, 1600, 900);
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.anchoredPosition = Vector2.zero;
            book = root.gameObject.AddComponent<CanvasGroup>();
            left = Rect(root, "LeftPage", 0, 0, 800, 900);
            right = Rect(root, "RightPage", 800, 0, 800, 900);
            left.pivot = new Vector2(1, .5f);
            right.pivot = new Vector2(0, .5f);
            left.anchoredPosition = right.anchoredPosition = new Vector2(800, -450);
            Art(left, "Paper", albumArt, 35, 9, 765, 891).uvRect = new Rect(0, 0, .5f, 1);
            Art(right, "Paper", albumArt, 0, 9, 765, 891).uvRect = new Rect(.5f, 0, .5f, 1);
            BuildRoster();
            BuildProfile();
            back = CornerButton(left, "Back", 26, Hide);
            Label(back.transform, "←", 1, -4, 72, 74, 45, Cream, true);
            sound = CornerButton(right, "Sound", 699, Game.AudioSettings);
            speakerIcon = Icon(sound.transform, speaker, 17, 17, 40, 40);
            var ring = Plate(root, "KeyboardFocus", 0, 0, 0, 0, Ink(0x086A8A), 5);
            ring.fillCenter = false;
            focus = ring.rectTransform;
            Stretch(focus, 6);
        }

        private void BuildRoster()
        {
            heading = Label(left, "", 294, 63, 278, 79, 46, Green, true);
            heading.characterSpacing = 6;
            for (int i = -1; i <= 1; i += 2)
            {
                Plate(left, "Rule", i < 0 ? 156 : 566, 102, 142, 2, Ink(0xD2A567));
                Diamond(left, 433 + i * 134, 103, 12);
                Diamond(left, 433 + i * 153, 103, 6);
            }

            int[] tints = { 0xF1D79F, 0xE1CDB8, 0xECC5AE, 0xBDD6D9, 0xE6CBDC, 0xEAC7B9, 0xE9DCAB,
                0xC7DBD6, 0xC8DDCC, 0xE6CCA0, 0xC4D6DE, 0xEBCDA1, 0xD8DDB1, 0xE2CFDB };
            tiles = new Tile[alternate.Length + 1];
            int rows = Mathf.Max(3, Mathf.CeilToInt(tiles.Length / (float)Columns));
            float height = 480f / rows - 16;
            for (int i = 0; i < tiles.Length; i++)
            {
                int index = i;
                bool random = i == alternate.Length;
                float x = 125 + i % Columns * 126, y = 158 + i / Columns * (height + 16);
                var tile = tiles[i] = Card(left, random ? "Random" : catalog.companions[i].id,
                    x, y, 112, height, () => Choose(index));
                string title = random ? "随机" : catalog.companions[i].displayName;
                tile.label = Label(tile.frame.transform, title, 4, height - 36, 104, 32, 22, Brown, true);
                if (random)
                {
                    BuildDie(tile.frame.transform, height);
                    continue;
                }
                tile.color = Ink(tints[i % tints.Length]);
                tile.tint = Plate(tile.frame.transform, "Tint", 8, 8, 96, height - 44, tile.color, 7);
                tile.portrait = Art(tile.frame.transform, "Portrait", null, 56, (height - 32) / 2, 0, 0);
            }
            check = Plate(left, "Selected", 0, 0, 36, 36, Cream, 18).rectTransform;
            Plate(check, "Badge", 3, 3, 30, 30, Green, 15);
            Label(check, "✓", 1, -1, 34, 35, 24, Cream, true);

            var area = Plate(left, "Deck", 125, 655, 616, 93, Shadow, 16);
            deckButton = ButtonFor(area, Game.CardCollection);
            Plate(area.transform, "Edge", 0, -4, 616, 93, Sepia, 16);
            Plate(area.transform, "Trim", 2, -2, 612, 89, Gold, 15);
            var deck = Plate(area.transform, "Face", 4, 0, 608, 85, Green, 13).rectTransform;
            for (int i = 0; i < cards.Length; i++)
            {
                int side = i == 0 ? -1 : i == 1 ? 1 : 0;
                cards[i] = Art(deck, "Card", cardBack, 40 + side * 23, side == 0 ? -6 : 1, 58, 81);
                cards[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -18 * side);
            }
            startingDeck = Rect(deck, "StartingDeck", 130, 0, 470, 85);
            Label(startingDeck, "初始牌组", 0, 0, 130, 85, 23, Ink(0xF8CF84), true);
            Plate(startingDeck, "Divider", 132, 24, 1, 37, Edge);
            Label(startingDeck, "标准牌组", 149, 0, 160, 85, 28, Cream, true);
            Label(startingDeck, RummyRules.DeckSize + " 张", 311, 0, 85, 85, 22, Cream);
            cardCollection = Rect(deck, "CardCollection", 130, 0, 470, 85);
            Label(cardCollection, "扑克牌收藏", 0, 5, 364, 40, 27, Cream, true);
            Label(cardCollection, "宫廷猫咪  ·  牌面与牌背  ·  成就", 0, 44, 364, 31, 18, Ink(0xF8CF84));
            Label(cardCollection, "›", 391, -2, 61, 85, 42, Gold, true);
        }

        private void BuildDie(Transform parent, float height)
        {
            var die = Plate(parent, "Dice", 26, (height - 94) / 2, 60, 60, Sepia, 11).rectTransform;
            die.localRotation = Quaternion.Euler(0, 0, -13);
            Plate(die, "Side", 3, 3, 54, 54, Edge, 9);
            Plate(die, "Face", 3, 3, 54, 48, Ink(0xFDE2AE), 9);
            for (int i = 0; i < 4; i++)
                Plate(die, "Pip", 11 + i % 2 * 29, 10 + i / 2 * 25, 9, 9, Sepia, 5);
            Plate(die, "Pip", 24, 21, 12, 12, Ink(0xB14C2C), 6);
        }

        private void BuildProfile()
        {
            const float center = 367;
            Plate(right, "Medallion", 226, 77, 282, 282, Ink(0xD9A35A), 141);
            Plate(right, "Inset", 228, 79, 278, 278, Cream, 139);
            Plate(right, "Field", 232, 83, 270, 270, Ink(0xF8DEA2), 135);
            for (int side = -1; side <= 1; side += 2)
            {
                Diamond(right, center + side * 153, 121, 12);
                Diamond(right, center + side * 176, 146, 6);
                Diamond(right, center + side * 193, 217, 10);
                Diamond(right, center + side * 155, 270, 7);
            }
            portrait = Art(right, "Partner", null, 211, 62, 312, 287);
            portraitHome = portrait.rectTransform.anchoredPosition;
            var toggle = Plate(right, "Outfit", 605, 224, 71, 57, Edge, 19);
            changeLook = ButtonFor(toggle, () => Wear(!alternate[selected]));
            Plate(toggle.transform, "Paper", 2, 2, 67, 53, Cream, 17);
            Label(toggle.transform, "换装", 3, 0, 65, 56, 21, Sepia, true);

            for (int side = -1; side <= 1; side += 2)
            {
                var tail = Plate(right, "Tail", center + side * 148 - 24, 335, 48, 43, Green, 3);
                tail.rectTransform.localRotation = Quaternion.Euler(0, 0, side * -10);
            }
            Plate(right, "Shadow", 222, 317, 290, 59, Shadow, 12);
            Plate(right, "Trim", 222, 313, 290, 59, Sepia, 12);
            Plate(right, "Gold", 224, 315, 286, 55, Gold, 10);
            Plate(right, "Ribbon", 226, 317, 282, 51, Green, 8);
            Diamond(right, 254, 343, 7);
            Diamond(right, 480, 343, 7);
            catName = Label(right, "", 265, 311, 204, 60, 38, Cream, true);
            catName.characterSpacing = 6;
            appearance = Label(right, "", 67, 377, 600, 44, 22, Sepia, true);
            Plate(right, "Rule", 67, 429, 600, 1.5f, Ink(0xD6AF7B));
            skills = Rect(right, "Skills", 67, 430, 600, 225);
            passive = BuildSkill(0, false);
            Plate(skills, "Divider", 0, 113, 600, 1, Ink(0xD6AF7B));
            active = BuildSkill(114, true);
            biography = Rect(right, "Collection", 67, 430, 600, 225);
            description = Label(biography, "", 5, 3, 590, 104, 22, Brown);
            description.enableWordWrapping = true;
            for (int i = 0; i < looks.Length; i++)
            {
                bool second = i == 1;
                var look = looks[i] = Card(biography, second ? "Alternate" : "Original",
                    53 + i * 254, 119, 240, 105, () => Wear(second));
                look.portrait = Art(look.frame.transform, "Portrait", null, 11, 10, 83, 85);
                Label(look.frame.transform, second ? "造型二" : "造型一", 95, 0, 104, 105, 22, Brown, true);
                look.tint = Plate(look.frame.transform, "Selected", 193, 37, 31, 31, Green, 16);
                Label(look.tint.transform, "✓", 0, -1, 31, 31, 21, Cream, true);
            }
            var action = Icon(right, actionButton, 113, 671, 508, 80);
            depart = ButtonFor(action, Confirm);
            departLabel = Label(action.transform, "", 72, 0, 364, 71, 32, Brown, true);
            departLabel.characterSpacing = 8;
        }

        private SkillRow BuildSkill(float y, bool isActive)
        {
            var row = Rect(skills, isActive ? "Active" : "Passive", 0, y, 600, 112);
            Icon(row, paw, 0, 20, 74, 74);
            var title = Rect(row, "Heading", 0, 5, 600, 40);
            Plate(title, "Type", 90, 5, 60, 30, isActive ? Ink(0xA73D1E) : Green, 6);
            Label(title, isActive ? "主动" : "被动", 90, 4, 60, 30, 19, Cream, true);
            var body = Label(row, "", 90, 42, 510, 68, 22, Brown, false, TextAlignmentOptions.TopLeft);
            body.enableWordWrapping = true;
            return new SkillRow
            {
                heading = title,
                name = Label(title, "", 162, 0, 277, 40, 26, Brown, true, TextAlignmentOptions.Left),
                frequency = Label(title, "", 446, 0, 154, 40, 20, Sepia, false, TextAlignmentOptions.Right),
                description = body
            };
        }

        private TableButton CornerButton(RectTransform side, string title, float x, Action action)
        {
            var face = Plate(side, title, x, 64, 74, 74, Sepia, 37);
            Plate(face.transform, "Trim", 3, 3, 68, 68, Gold, 34);
            Plate(face.transform, "Face", 6, 6, 62, 62, Green, 31);
            return ButtonFor(face, action);
        }

        private Tile Card(RectTransform parent, string id, float x, float y, float w, float h, Action onClick)
        {
            var root = Plate(parent, id, x, y + 3, w, h, Shadow, 13);
            var edge = Plate(root.transform, "Frame", 0, -3, w, h, Edge, 13);
            var paper = Plate(edge.transform, "Paper", 2, 2, w - 4, h - 4, Cream, 11);
            return new Tile { button = ButtonFor(root, onClick), frame = edge, paper = paper };
        }

        private TableButton ButtonFor(Image graphic, Action action)
        {
            graphic.raycastTarget = true;
            var button = graphic.gameObject.AddComponent<TableButton>();
            button.targetGraphic = graphic;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (!IsOpen || Blocked || !book.interactable) return;
                if (Input.GetMouseButtonUp(0)) keyboard = false;
                Focus(button);
                action();
            });
            return button;
        }

        private void Diamond(Transform parent, float centerX, float centerY, float size)
        {
            var mark = Plate(parent, "Diamond", centerX - size / 2, centerY - size / 2, size, size, Edge);
            mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private static RectTransform Rect(Transform parent, string title, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static void Stretch(RectTransform rect, float margin)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.one * (2 * margin);
        }

        private static Vector2 Fit(Texture art, float width, float height)
        {
            float scale = Mathf.Min(width / art.width, height / art.height);
            return new Vector2(art.width * scale, art.height * scale);
        }

        private static RawImage Art(Transform parent, string title, Texture art, float x, float y, float w, float h)
        {
            var image = Rect(parent, title, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = art;
            image.raycastTarget = false;
            return image;
        }

        private static Image Icon(Transform parent, Sprite sprite, float x, float y, float w, float h)
        {
            var image = Rect(parent, sprite.name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private Image Plate(Transform parent, string title, float x, float y, float w, float h, Color color,
            float radius = 0)
        {
            var image = Rect(parent, title, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (radius <= 0) return image;
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = rounded.border.x / radius;
            return image;
        }

        private TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size,
            Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var label = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = align;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = size * .74f;
            label.enableAutoSizing = true;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }
    }
}
