using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class ResultUI : UIBase
    {
        public Button optionA, optionB, again, menu;
        public GameObject choices, restart;
        public TMP_Text title, score, labelA, labelB, skillA, skillB, againText;
        public Image faceA, faceB;
        public Sprite[] cats;

        protected override void OnCreate()
        {
            optionA.onClick.AddListener(() => Game.Next(true));
            optionB.onClick.AddListener(() => Game.Next(false));
            again.onClick.AddListener(() => Game.Next(true));
            menu.onClick.AddListener(Game.ReturnToMenu);
        }

        protected override void OnOpen(object data)
        {
            var r = Game.Round;
            bool passed = r.Status == RoundStatus.Passed;
            bool pick = passed && r.Stage < 2;
            title.text = !passed ? "未过关" : pick ? "选择一位伙伴" : "通关";
            score.text = r.Score + " / " + r.Target;
            title.rectTransform.anchoredPosition = new Vector2(0, pick ? 319 : 165);
            score.rectTransform.anchoredPosition = new Vector2(0, pick ? 251 : 72);
            menu.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, pick ? -319 : -172);
            choices.SetActive(pick);
            restart.SetActive(!pick);
            againText.text = passed ? "再来一局" : "重试本关";
            if (!pick) return;
            bool first = r.Stage == 0;
            faceA.sprite = cats[first ? 1 : 3];
            faceB.sprite = cats[first ? 2 : 4];
            labelA.text = first ? "橘猫" : "三花猫";
            labelB.text = first ? "布偶猫" : "黑猫";
            skillA.text = first ? "打出至少 3 张\n基础分 +10" : "顺子加入新牌\n倍率 +1";
            skillB.text = first ? "打出 1～2 张\n倍率 +2" : "同点组加入新牌\n倍率 +1";
            StartCoroutine(RevealChoices((RectTransform)choices.transform));
        }

        private static IEnumerator RevealChoices(RectTransform panel)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .24f)
            {
                float u = 1 - t;
                panel.anchoredPosition = Vector2.down * (44 * u * u * (1 - 2 * t));
                yield return null;
            }
            panel.anchoredPosition = Vector2.zero;
        }
    }
}
