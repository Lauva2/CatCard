using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class PauseUI : UIBase
    {
        public Button resume, sound, restart, menu;
        public TMP_Text soundText;
        protected override void OnCreate()
        {
            resume.onClick.AddListener(Hide);
            sound.onClick.AddListener(() => { Game.Sound.ToggleMute(); UpdateSound(); });
            restart.onClick.AddListener(Game.Retry);
            menu.onClick.AddListener(Game.ReturnToMenu);
        }
        protected override void OnOpen(object data) => UpdateSound();
        private void UpdateSound() => soundText.text = Game.Sound.Muted ? "音效  关" : "音效  开";
    }
}
