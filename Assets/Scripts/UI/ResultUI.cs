using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class ResultUI : UIBase
    {
        public Button optionA, optionB, again, menu;
        public TMP_Text title, score, subtitle, labelA, labelB, skillA, skillB, againText;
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
            title.text = !passed ? "再试一次" : pick ? "顺利过关" : "三关完成";
            score.text = r.Score + "  /  " + r.Target + " 分";
            subtitle.text = pick ? "选一只猫咪同行" : passed ? "屋顶派对，圆满收官" : "距离目标还差 " + (r.Target - r.Score) + " 分";
            optionA.gameObject.SetActive(pick);
            optionB.gameObject.SetActive(pick);
            again.gameObject.SetActive(!pick);
            againText.text = passed ? "再来一局" : "重试本关";
            if (!pick) return;
            bool first = r.Stage == 0;
            faceA.sprite = cats[first ? 1 : 3];
            faceB.sprite = cats[first ? 2 : 4];
            labelA.text = first ? "橘猫 · 加餐" : "三花猫 · 追线";
            labelB.text = first ? "布偶猫 · 轻步" : "黑猫 · 点名";
            skillA.text = first ? "打出至少 3 张\n基础分 +10" : "顺子加入新牌\n倍率 +1";
            skillB.text = first ? "打出 1～2 张\n倍率 +2" : "同点组加入新牌\n倍率 +1";
        }
    }
}
