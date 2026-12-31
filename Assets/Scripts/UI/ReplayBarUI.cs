using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class ReplayBarUI : UIBase
    {
        public Button previous, next, toggle, speed, exit;
        public TMP_Text progress, playText, speedText;
        internal event Action<int> Step;
        internal event Action Exit;

        private ReplaySession session;
        private bool wasBusy;
        private bool Busy => Game && Game.Table && Game.Table.Busy;

        protected override void OnCreate()
        {
            // The replay owns Space and the arrow keys. A button clicked
            // earlier must not also receive a Submit when Space is pressed.
            foreach (var button in new[] { previous, next, toggle, speed, exit })
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            previous.onClick.AddListener(() => Move(-1));
            next.onClick.AddListener(() => Move(1));
            exit.onClick.AddListener(() => Exit?.Invoke());
            toggle.onClick.AddListener(Toggle);
            speed.onClick.AddListener(ChangeSpeed);
        }

        protected override void OnOpen(object data)
        {
            EventSystem.current?.SetSelectedGameObject(null);
            session = (ReplaySession)data;
            Refresh();
        }

        protected override void OnHide()
        {
            session = null;
            Step = null;
            Exit = null;
        }

        private void Move(int direction)
        {
            if (session == null || Busy) return;
            session.Playing = false;
            Step?.Invoke(direction);
            Refresh();
        }

        private void Toggle()
        {
            if (session == null || Busy) return;
            if (session.HasNext) session.Playing = !session.Playing;
            else
            {
                session.Playing = true;
                Step?.Invoke(0);
            }
            Refresh();
        }

        private void ChangeSpeed()
        {
            if (session == null) return;
            session.Speed = session.Speed == 1 ? 2 : 1;
            Refresh();
        }

        private void Update()
        {
            if (session == null) return;
            if (wasBusy != Busy) Refresh();
            if (Game.Phase != GamePhase.Playing) return;
            if (Input.GetKeyDown(KeyCode.Space) && toggle.interactable) Toggle();
            else if (Input.GetKeyDown(KeyCode.LeftArrow) && previous.interactable) Move(-1);
            else if (Input.GetKeyDown(KeyCode.RightArrow) && next.interactable) Move(1);
            if (Input.GetKeyDown(KeyCode.Alpha1) && session.Speed != 1 ||
                Input.GetKeyDown(KeyCode.Alpha2) && session.Speed != 2) ChangeSpeed();
        }

        internal void Refresh()
        {
            if (session == null) return;
            wasBusy = Busy;
            previous.interactable = !wasBusy && session.HasPrevious;
            next.interactable = !wasBusy && session.HasNext;
            // Finish the current score animation before pausing at its result.
            toggle.interactable = !wasBusy || session.HasNext;
            progress.text = $"回放  {session.Position}/{session.Length}  ·  {session.Label}";
            playText.text = !session.HasNext ? "重播" : session.Playing ? "暂停" : "播放";
            speedText.text = session.Speed == 1 ? "1×" : "2×";
        }
    }
}
