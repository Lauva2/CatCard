using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace CatCard.UI
{
    public sealed class CurtainUI : UIBase
    {
        public CanvasGroup curtain;
        public TMP_Text message;
        public async Task Fade(float opacity, float seconds)
        {
            float from = curtain.alpha, t = 0;
            while (this && t < seconds)
            {
                t += Time.unscaledDeltaTime;
                curtain.alpha = Mathf.SmoothStep(from, opacity, t / seconds);
                await Task.Yield();
            }
            if (this) curtain.alpha = opacity;
        }

        public void Fail()
        {
            curtain.alpha = 1;
            message.text = "游戏加载失败，请检查资源包";
        }
    }
}
