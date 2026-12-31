using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class MainMenuUI : UIBase
    {
        public Button startButton, rulesButton, soundButton, quitButton;
        public Button continueButton, newButton, recordButton;
        public Button practiceButton, albumButton;
        public Image muted;
        public RectTransform heading, actions, focusMark;
        private Button[] tabOrder;
        private Vector2 headingHome, actionsHome;
        private bool keyboard;

        protected override void OnCreate()
        {
            headingHome = heading.anchoredPosition;
            actionsHome = actions.anchoredPosition;
            startButton.onClick.AddListener(Game.StartGame);
            continueButton.onClick.AddListener(Game.ContinueGame);
            newButton.onClick.AddListener(Game.StartGame);
            recordButton.onClick.AddListener(Game.Records);
            practiceButton.onClick.AddListener(Game.EditPractice);
            albumButton.onClick.AddListener(Game.Album);
            rulesButton.onClick.AddListener(Game.Rules);
            soundButton.onClick.AddListener(Game.AudioSettings);
            quitButton.onClick.AddListener(Game.RequestQuit);
        }

        protected override void OnOpen(object data)
        {
            bool saved = Game.Progress.CanContinue;
            startButton.gameObject.SetActive(!saved);
            continueButton.gameObject.SetActive(saved);
            newButton.gameObject.SetActive(saved);
            // Move the groups, not the individual caps. TableItem animates each cap from its local home.
            float halfRow = saved ? continueButton.GetComponent<RectTransform>().anchoredPosition.y * .5f : 0;
            heading.anchoredPosition = headingHome + Vector2.up * halfRow;
            actions.anchoredPosition = actionsHome - Vector2.up * halfRow;
            tabOrder = saved
                ? new[] { continueButton, newButton, albumButton, recordButton, rulesButton, practiceButton, soundButton, quitButton }
                : new[] { startButton, albumButton, recordButton, rulesButton, practiceButton, soundButton, quitButton };
            // A single wide key above two columns is ambiguous to automatic navigation.
            var primary = saved ? newButton : startButton;
            if (saved) Link(continueButton, soundButton, newButton, null, soundButton);
            Link(primary, saved ? continueButton : soundButton, albumButton, null, soundButton);
            Link(albumButton, primary, rulesButton, null, recordButton);
            Link(recordButton, primary, practiceButton, albumButton, soundButton);
            Link(rulesButton, albumButton, null, null, practiceButton);
            Link(practiceButton, recordButton, null, rulesButton, soundButton);
            Link(soundButton, null, tabOrder[0], tabOrder[0], quitButton);
            Link(quitButton, null, tabOrder[0], soundButton, null);
            keyboard = false;
            focusMark.gameObject.SetActive(false);
            RefreshSound();
        }

        private static void Link(Button target, Button up, Button down, Button left, Button right)
        {
            target.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up, selectOnDown = down,
                selectOnLeft = left, selectOnRight = right
            };
        }

        private void Update()
        {
            var events = EventSystem.current;
            if (!events || Game.IsBlocked)
            {
                if (focusMark.gameObject.activeSelf) focusMark.gameObject.SetActive(false);
                return;
            }
            if (Input.GetMouseButtonDown(0)) keyboard = false;
            bool tab = Input.GetKeyDown(KeyCode.Tab);
            if (tab || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow) ||
                Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                int index = -1;
                for (int i = 0; i < tabOrder.Length; i++)
                    if (events.currentSelectedGameObject == tabOrder[i].gameObject) index = i;
                bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (index < 0) tabOrder[tab && back ? tabOrder.Length - 1 : 0].Select();
                else if (tab) tabOrder[(index + (back ? -1 : 1) + tabOrder.Length) % tabOrder.Length].Select();
                keyboard = true;
            }
            var current = events.currentSelectedGameObject;
            bool visible = keyboard && current && current.transform.IsChildOf(transform);
            if (focusMark.gameObject.activeSelf != visible) focusMark.gameObject.SetActive(visible);
            if (visible && focusMark.parent != current.transform)
                focusMark.SetParent(current.transform, false);
        }

        internal void RefreshSound() => muted.enabled = Game.Sound.Muted;

        internal void SetCovered(bool covered)
        {
            if (IsOpen) gameObject.SetActive(!covered);
        }
    }
}
