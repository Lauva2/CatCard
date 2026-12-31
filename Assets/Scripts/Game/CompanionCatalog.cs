using System;
using System.Globalization;
using UnityEngine;

namespace CatCard
{
    [Serializable]
    public sealed class CatCompanion
    {
        public string id;
        public string displayName;
        public string appearance;
        [TextArea(2, 4)] public string description;
        [TextArea(2, 4)] public string alternateDescription;
        public Texture2D portrait;
        public Texture2D alternatePortrait;
        public bool useAlternatePortrait;
        public string playStyle;
        public string passiveId;
        public string activeId;

        public bool ShowingAlternate => useAlternatePortrait && alternatePortrait;
        public Texture2D Portrait => ShowingAlternate ? alternatePortrait : portrait;
        public string Description => ShowingAlternate && !string.IsNullOrWhiteSpace(alternateDescription)
            ? alternateDescription : description;
    }

    // Keep these serialized effect keys stable even when a designer renames a skill.
    public enum CompanionEffect
    {
        [InspectorName("顺子旧牌加分")] ScoreOldRunCards = 1,
        [InspectorName("同点组返还出牌")] RefundSetPlay = 2,
        [InspectorName("重组加倍率")] RegroupMultiplier = 3,
        [InspectorName("双牌型加分")] DualBonus = 4,
        [InspectorName("最高牌加分")] HighestRankBonus = 5,
        [InspectorName("低点牌加分")] LowRankBonus = 6,
        [InspectorName("增加手牌上限")] ExtraHandSize = 7,
        [InspectorName("增加换牌次数")] ExtraSwaps = 8,
        [InspectorName("同名玩具共享槽位")] ShareToySlot = 9,
        [InspectorName("借用普通玩具")] BorrowToy = 10,
        [InspectorName("剩余换牌换取小鱼干")] BankUnusedSwaps = 11,
        [InspectorName("基础分持续成长")] GrowBaseScore = 12,

        [InspectorName("查看堆顶并换牌")] PeekAndSwap = 101,
        [InspectorName("免费多张换牌")] FreeSwap = 102,
        [InspectorName("寻找同点牌")] FindMatchingRank = 103,
        [InspectorName("临时改花色")] ChangeSuit = 104,
        [InspectorName("临时改点数")] ShiftRank = 105,
        [InspectorName("按顺子长度加分")] RunLengthBonus = 106,
        [InspectorName("重复单牌计分")] ScoreAgain = 107,
        [InspectorName("消耗换牌乘倍率")] SpendSwapForFactor = 108,
        [InspectorName("临时升级牌型")] UpgradeMeld = 109,
        [InspectorName("保留商品并刷新")] HoldAndRefresh = 110,
        [InspectorName("增加卡包选项")] ExtraPackChoices = 111,
        [InspectorName("临时试吃零食")] SampleSnack = 112
    }

    public enum CompanionTiming
    {
        [InspectorName("每手")] Hand = 0,
        [InspectorName("每关")] Stage = 1,
        [InspectorName("每店")] Shop = 2,
        [InspectorName("整局持续")] Continuous = 3,
        [InspectorName("关卡开始前")] BeforeStage = 4,
        [InspectorName("关卡开始时")] StageStart = 5,
        [InspectorName("通关时")] StageClear = 6
    }

    [Serializable]
    public sealed class CompanionSkill
    {
        public string id;
        public string displayName;
        public string category;
        public CompanionEffect effect;
        public CompanionTiming timing;
        [Min(1)] public int uses = 1;
        [TextArea(2, 5)] public string description;
        [TextArea(2, 5)] public string notes;

        [Min(0)] public int amount;
        [Min(0)] public int threshold;
        [Min(0)] public int cap;
        [Min(0)] public int cost;
        [Min(0)] public float factor;

        public bool IsActive => effect >= CompanionEffect.PeekAndSwap;
        public string Description => Format(description);
        public string Notes => Format(notes);

        public string Frequency
        {
            get
            {
                switch (timing)
                {
                    case CompanionTiming.Continuous: return "整局持续";
                    case CompanionTiming.BeforeStage: return "每关开始前";
                    case CompanionTiming.StageStart: return "每关开始时";
                    case CompanionTiming.StageClear: return "通关时";
                    case CompanionTiming.Hand: return $"每手 {uses} 次";
                    case CompanionTiming.Stage: return $"每关 {uses} 次";
                    case CompanionTiming.Shop: return $"每店 {uses} 次";
                    default: return "触发时机无效";
                }
            }
        }

        // Bind both the short and extended copy to the same tuning values.
        private string Format(string text) => (text ?? "")
            .Replace("{amount}", amount.ToString(CultureInfo.InvariantCulture))
            .Replace("{threshold}", threshold.ToString(CultureInfo.InvariantCulture))
            .Replace("{cap}", cap.ToString(CultureInfo.InvariantCulture))
            .Replace("{cost}", cost.ToString(CultureInfo.InvariantCulture))
            .Replace("{factor}", factor.ToString(CultureInfo.InvariantCulture));
    }

    public sealed class CompanionCatalog : ScriptableObject
    {
        public const string Address = "Configs/Companions";

        public CatCompanion[] companions = Array.Empty<CatCompanion>();
        public CompanionSkill[] skills = Array.Empty<CompanionSkill>();

        public CatCompanion FindCompanion(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var cat in companions)
                if (cat != null && cat.id == id) return cat;
            return null;
        }

        public CompanionSkill PassiveFor(CatCompanion cat) => FindSkill(cat?.passiveId, false);
        public CompanionSkill ActiveFor(CatCompanion cat) => FindSkill(cat?.activeId, true);

        // Empty slots are intentional. Never substitute the first item or the other slot.
        public CompanionSkill FindSkill(string id, bool active)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var skill in skills)
                if (skill != null && skill.id == id && skill.IsActive == active) return skill;
            return null;
        }
    }
}
