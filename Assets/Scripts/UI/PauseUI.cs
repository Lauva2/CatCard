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
            sound.onClick.AddListener(() => { Game.Sound.ToggleMute(); muted.enabled = Game.Sound.Muted; });
            restart.onClick.AddListener(Game.Retry);
            menu.onClick.AddListener(Game.ReturnToMenu);
        }

        protected override void OnOpen(object data)
        {
            muted.enabled = Game.Sound.Muted;
            var r = Game.Round;
            hint.interactable = r.Selected != 0 || r.HasMoves;
            hintText.text = r.Selected != 0 ? "取消选择" : "提示";
        }
    }
}
