using TMPro;
using UnityEngine.UI;

namespace CatCard.UI
{
    public sealed class RulesUI : UIBase
    {
        public Button dismiss;
        public TMP_Text partners;
        protected override void OnCreate() => dismiss.onClick.AddListener(Hide);

        protected override void OnOpen(object data)
        {
            var cats = Game.Round?.Cats ?? Partners.None;
            string body = "狸花猫　旧牌换牌型，新组含新牌时倍率 +1";
            if ((cats & Partners.Orange) != 0) body += "\n橘猫　　打出至少 3 张时基础分 +10";
            if ((cats & Partners.Ragdoll) != 0) body += "\n布偶猫　打出 1～2 张时倍率 +2";
            if ((cats & Partners.Calico) != 0) body += "\n三花猫　顺子加入新牌时倍率 +1";
            if ((cats & Partners.Black) != 0) body += "\n黑猫　　同点组加入新牌时倍率 +1";
            partners.text = body;
        }
    }
}
