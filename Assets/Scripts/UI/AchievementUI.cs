using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class AchievementUI : UIBase
    {
        public CanvasGroup ticket;
        public RawImage seal;
        public Texture2D[] designs;
        public TMP_Text title;
        private float age;

        protected override void OnOpen(object data)
        {
            int index = (int)data;
            title.text = CollectionProgress.Titles[index];
            seal.texture = designs[index];
            age = 0;
            Pose();
            Game.Sound.TapKey();
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age > 2.7f) Hide();
            else Pose();
        }

        private void Pose()
        {
            float t = Mathf.SmoothStep(0, 1, age / .21f) * Mathf.SmoothStep(0, 1, (2.7f - age) / .26f);
            ticket.alpha = t;
            ((RectTransform)ticket.transform).anchoredPosition = new Vector2(-584, -469 + t * 93);
            float press = Mathf.Clamp01((age - .14f) / .25f);
            seal.rectTransform.localScale = Vector3.one * (1 + (1 - press) * (.27f - .24f * Mathf.Sin(press * Mathf.PI)));
        }
    }
}
