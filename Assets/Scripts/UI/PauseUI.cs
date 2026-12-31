using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class PauseUI : UIBase
    {
        public Button resume, rules, hint, sound, restart, menu;
        public TMP_Text hintText;
        public Image muted;

        protected override void OnCreate()
        {
            resume.onClick.AddListener(Hide);
            rules.onClick.AddListener(Game.Rules);
            hint.onClick.AddListener(() => { Hide(); Game.Hint(); });
            sound.onClick.AddListener(Game.AudioSettings);
            restart.onClick.AddListener(Game.Retry);
            menu.onClick.AddListener(Game.ReturnToMenu);
        }

        protected override void OnOpen(object data)
        {
            RefreshSound();
            var r = Game.Round;
            hint.interactable = r.CanExtend;
            hintText.text = r.Selected != 0 ? "补全" : "提示";
        }

        internal void RefreshSound() => muted.enabled = Game.Sound.Muted;
    }
}
