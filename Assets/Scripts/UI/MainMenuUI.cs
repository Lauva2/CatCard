using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class MainMenuUI : UIBase
    {
        public Button startButton, rulesButton, soundButton, quitButton;
        public Image muted;

        protected override void OnCreate()
        {
            startButton.onClick.AddListener(Game.StartGame);
            rulesButton.onClick.AddListener(Game.Rules);
            soundButton.onClick.AddListener(() => { Game.Sound.ToggleMute(); muted.enabled = Game.Sound.Muted; });
            quitButton.onClick.AddListener(Game.Quit);
        }

        protected override void OnOpen(object data) => muted.enabled = Game.Sound.Muted;
    }
}
