using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class MainMenuUI : UIBase
    {
        public Button startButton, rulesButton, soundButton, quitButton;
        public Button continueButton, newButton, recordButton;
        public Image muted;

        protected override void OnCreate()
        {
            startButton.onClick.AddListener(Game.StartGame);
            continueButton.onClick.AddListener(Game.ContinueGame);
            newButton.onClick.AddListener(Game.StartGame);
            recordButton.onClick.AddListener(Game.Records);
            rulesButton.onClick.AddListener(Game.Rules);
            soundButton.onClick.AddListener(Game.AudioSettings);
            quitButton.onClick.AddListener(Game.Quit);
        }

        protected override void OnOpen(object data)
        {
            bool saved = Game.Progress.CanContinue;
            startButton.gameObject.SetActive(!saved);
            continueButton.gameObject.SetActive(saved);
            newButton.gameObject.SetActive(saved);
            RefreshSound();
        }

        internal void RefreshSound() => muted.enabled = Game.Sound.Muted;
    }
}
