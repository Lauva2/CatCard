using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class SoundUI : UIBase
    {
        public Button dismiss, mute;
        public Slider music, effects;
        public TMP_Text musicValue, effectsValue, muteText;
        private float nextSample;

        protected override void OnCreate()
        {
            dismiss.onClick.AddListener(Hide);
            mute.onClick.AddListener(() => Apply(!Game.Sound.Muted));
            music.onValueChanged.AddListener(_ => Apply(false));
            effects.onValueChanged.AddListener(_ =>
            {
                Apply(false);
                if (Time.unscaledTime < nextSample) return;
                Game.Sound.TapKey();
                nextSample = Time.unscaledTime + .09f;
            });
        }

        protected override void OnOpen(object data)
        {
            music.SetValueWithoutNotify(Game.Progress.Music);
            effects.SetValueWithoutNotify(Game.Progress.Effects);
            music.Select();
            Labels();
        }

        private void Apply(bool muted)
        {
            Game.SetSound(Mathf.RoundToInt(music.value), Mathf.RoundToInt(effects.value), muted);
            Labels();
        }

        private void Labels()
        {
            musicValue.text = Game.Progress.Music + "%";
            effectsValue.text = Game.Progress.Effects + "%";
            muteText.text = Game.Sound.Muted ? "恢复声音" : "全部静音";
        }

        protected override void OnHide() => Game.FlushSave();
    }
}
