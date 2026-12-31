# 猫咪伙伴

在 Unity 里打开 **CatCard → 猫咪伙伴配置**，或选中 [Companions.asset](../Assets/Configs/Companions.asset)。伙伴资料、技能选择和技能定义都保存在这个文件里。当前版本支持在编辑器内搭配、调参和预览，牌局尚未读取这些技能。

## 换技能和立绘

1. 在「伙伴」页点猫咪头像，或用「选择伙伴」查找。检查器较窄时可以收起「立绘一览」。
2. 「被动技能」和「主动技能」各选一个，也可分别选「留空」。同一个技能允许给多只猫使用。「流派」是可改的说明文字，改名或换流派不会自动换技能。
3. 点某个技能旁的「编辑」调整数值、触发时机、次数和文字。「使用伙伴」会列出所有受这次修改影响的猫。只想给单只猫换招时，直接在「伙伴」页换下拉选项即可。
4. 把透明底 PNG 从 Project 拖到「主立绘」或「备用立绘」。有备用图时可勾选「使用备用图」，再编辑该图的描述。取消勾选即可换回主图。备用图描述为空时沿用主图描述。
5. 按 `Ctrl+S` 保存。可用 `Ctrl+Z` 撤销，或执行 **CatCard → Validate Scenes, UI and Scoring** 检查资源地址、图片引用、技能类型和说明中的占位符。

## 初始搭配

**糯米、奥利奥、利奥利、米粒**保留形象和名字，流派与两个技能栏均为空。以后可以只填一个技能，也可以等两个技能都定好再填。米粒按银灰虎斑加白记录花色，未指定品种。

![14 只猫咪的默认立绘和技能](Companions.png)

| 伙伴 | 流派 | 被动 | 主动 | 搭配思路 |
| --- | --- | --- | --- | --- |
| [饭团](../Assets/Art/Companions/FantuanDetective.png) | 找牌 | P08 再挠一下 | A01 先闻一闻 | 多一次普通换牌，再从牌堆顶找缺的牌 |
| [乌梅](../Assets/Art/Companions/WumeiMagician.png) | 重组 | P03 铃铛搬家 | A04 染爪子 | 改花色来补顺子，让旧牌可以换到另一类组合 |
| [花卷](../Assets/Art/Companions/HuajuanToy.png) | 玩具 | P09 挤一挤 | A10 留在爪下 | 在商店留下想买的玩具，刷新其他商品找同名款，成对省格子 |
| [麦穗](../Assets/Art/Companions/MaisuiField.png) | 长顺 | P01 织围巾 | A06 拉长线 | 接已有的顺子，先看用到的旧牌，再按最终长度加分 |
| [芝麻](../Assets/Art/Companions/ZhimaSailor.png) | 同点 | P02 三声呼噜 | A03 找个伴 | 找到同点牌，争取一手打出三张新的同点牌并返还一次出牌 |
| [蓝莓](../Assets/Art/Companions/Lanmei.png) | 经济 | P11 存鱼罐 | A11 扒开看看 | 留下普通换牌次数换小鱼干，买卡包时多看几个选项 |
| [云朵](../Assets/Art/Companions/Yunduo.png) | 大牌爆发 | P05 谁戴王冠 | A08 蓄力一扑 | 集中打出手里点数最高的牌，用一次换牌机会放大倍率 |
| [琥珀](../Assets/Art/Companions/Hupo.png) | 双牌型 | P04 两头忙 | A02 打个滚 | 免费换掉难配的牌，争取同一手同时补顺子和同点组 |
| [榛子](../Assets/Art/Companions/Zhenzi.png) | 成长 | P12 越玩越熟 | A09 临时特训 | 一手打出多张新牌积累基础分，关键关卡临时升级常用牌型 |
| [雪饼](../Assets/Art/Companions/Xuebing.png) | 小点 | P06 小小脚印 | A05 拨一格 | 把临界牌调进低点范围，或补上小顺子缺的一格 |

另外可选的被动有 **P07 多藏一张**（增加手牌上限）和 **P10 借来玩玩**（临时借用普通玩具），主动有 **A07 再拍一下**（重复单牌计分）和 **A12 偷吃一口**（试吃零食）。

饭团、乌梅、花卷、麦穗、芝麻的新动作分别是用放大镜找牌、看牌、抱布鱼、扶草帽和趴在救生圈上。五只都能换回原造型。米粒可以在歪头坐姿和趴姿间切换。[查看六组造型对照](CompanionLooks.png)。14 张主图和 6 张备用图的文件位置、参考图和提示词见[伙伴立绘说明](CompanionArt.md)。

## 数值和预览

技能说明与规则备注共用数值。将「织围巾」的效果数值从 6 改为 8，预览中的每张旧牌奖励就会变成 8 点，合计上限仍由另一个字段控制。直接把数字写进说明会使这段文字不再跟着数值变化。

| 写入说明或备注 | 读取的值 |
| --- | --- |
| `{amount}` | 牌数、奖励分、额外次数或等级等效果数值 |
| `{threshold}` | 触发门槛或点数上限 |
| `{cap}` | 单次或累计上限 |
| `{cost}` | 要支付的普通换牌次数 |
| `{factor}` | 倍率乘数，可用小数 |

编辑器只显示已用到或已有非零值的参数。在说明里加入占位符就能显示对应字段。「每手」「每关」「每店」的使用次数在「触发次数」中独立设置。

## 数据读取

[CompanionCatalog](../Assets/Scripts/Game/CompanionCatalog.cs) 通过本地 Addressables 地址 `Configs/Companions` 加载。伙伴、技能各自按编号引用，技能效果由 `CompanionEffect` 标识。修改显示名或重排技能不会改变已有搭配。空栏查询返回 `null`，不自动填充。新增一种效果时需要相应的规则代码。

```csharp
var handle = Addressables.LoadAssetAsync<CompanionCatalog>(CompanionCatalog.Address);
try
{
    var catalog = await handle.Task;
    var cat = catalog.FindCompanion("C09");
    if (cat != null)
    {
        var passive = catalog.PassiveFor(cat);
        var active = catalog.ActiveFor(cat);
        Debug.Log($"{cat.displayName} / {passive?.displayName ?? "留空"} / {active?.displayName ?? "留空"}");
    }
}
finally
{
    Addressables.Release(handle);
}
```

界面需要显示 `cat.Portrait` 时，等界面不再使用贴图后再释放句柄。当前搭配是可调整的设计初稿，技能数值尚未经过实战平衡测试。
