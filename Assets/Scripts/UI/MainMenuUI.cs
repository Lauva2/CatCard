using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class MainMenuUI : UIBase
    {
        public Button startButton, rulesButton, soundButton, quitButton;
        public TMP_Text soundLabel;

        protected override void OnCreate()
        {
            startButton.onClick.AddListener(Game.StartGame);
            rulesButton.onClick.AddListener(Game.Rules);
            soundButton.onClick.AddListener(() => { Game.Sound.ToggleMute(); UpdateSound(); });
            quitButton.onClick.AddListener(Game.Quit);
        }

        protected override void OnOpen(object data) => UpdateSound();
        private void UpdateSound() => soundLabel.text = Game.Sound.Muted ? "音效  关" : "音效  开";
    }
}
