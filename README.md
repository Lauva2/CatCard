# CatCard · 猫咪牌社

一款用 3D 卡牌进行拉米牌重组的计分闯关游戏。每关有 4 次出牌和 3 次换牌，依次挑战 150、250、400 分。过关后挑选一只伙伴猫，让它的能力和已有的猫一起生效。

## 试玩

用 Unity 2022.3.62f2 打开项目，等 Package Manager 完成导入后，打开 [MainMenu](Assets/Scenes/MainMenu.unity) 并按 Play。调试牌桌时也能从 [MainGame](Assets/Scenes/MainGame.unity) 开始，游戏会先初始化主菜单中的管理器，再进入牌局。

鼠标单击选牌，左右拖动调整顺序。「出牌」亮起时，点击按钮或把选中的一张牌向上拖到桌面。出牌后桌面才会重组，分数随之结算。

| 操作 | 快捷键 |
| --- | --- |
| 从左到右选中或取消一张手牌 | `1` 至 `8` |
| 确认出牌 | 空格或回车 |
| 换掉选中的 1 至 3 张牌 | `D` |
| 给出提示，已有选择时取消 | `H` |
| 取消拖动或清空选择 | 右键 |
| 依次取消操作、关闭弹窗或打开暂停菜单 | `Esc` |

**首局试一手**　换掉红桃 2 和方块 7，再选黑桃 1、6、7、8，红桃 5 和方块 5。桌上的黑桃 5 会从顺子转到同点组，这一手能拿到 156 分。详见[组牌规则、猫咪加成与计分示例](Docs/RummyCombat.md)。

## 场景与界面

[GameManager](Assets/Scripts/GameManager.cs) 在主菜单初始化，跨场景保留，负责进入牌局、结算、选猫、重试和返回主菜单。它和 [UIManager](Assets/Scripts/UI/UIManager.cs) 共用一套画布与输入系统。界面预制体放在 [Assets/Prefabs/UI](Assets/Prefabs/UI)，文本使用 TextMesh Pro，实例通过 Addressables 加载。

| 画布层级，从下至上 | 现有界面 |
| --- | --- |
| Bottom | MainMenu、GameHud |
| Common | Hand |
| Pop | Rules、Pause、Result |
| Top | Curtain |

新增界面时，在预制体根节点挂上继承 [UIBase](Assets/Scripts/UI/UIBase.cs) 的脚本，在 Inspector 选择 **Layer**。将预制体加入本地 Addressables 组，在 `GameManager.Awake` 中用 `UI.Register<T>("UI/名称")` 注册同一个地址。界面可重写 `OnCreate`、`OnOpen`、`OnHide` 和 `OnClose`。同一类型并发创建时共用一个实例。

```csharp
var ui = GameManager.Instance.UI;
await ui.CreateAsync<RulesUI>();   // 首次创建时保持隐藏
await ui.OpenAsync<RulesUI>();     // 自动挂到预制体指定的层
var rules = ui.Find<RulesUI>();
bool shown = ui.IsOpen<RulesUI>();
ui.Hide<RulesUI>();                // 保留实例，方便再次打开
ui.Close<RulesUI>();               // 移除实例并释放 Addressables 句柄
```

## 桌面、牌面和手感

在 Unity 中打开 **CatCard → Tabletop Preview**，可以切换主菜单的木桌和三关的猫抓板、针织毯、月夜窗台。按住鼠标左键旋转视角，滚轮缩放。关闭「道具」和「窗光」可单看桌面。四套模型共用一个 [Blender 源文件](ArtSource/CatCardTables.blend)。模型、材质、光影和落牌反应的调整方法见[桌面美术说明](Docs/TableArt.md)。

- 四种花色各有独立的数字、边框和插画底色。修改 [suits.json](Tools/CardArt/suits.json) 的 `ink` 和 `background` 即可调整配色。黑桃、红桃、方块、梅花分别对应 `spades`、`hearts`、`diamonds`、`clubs`。
- 仅在重新绘制时需要 Node.js。在 `Tools/CardArt` 下运行 `npm ci` 和 `npm run draw`，会覆盖 `Assets/Art` 下的牌面、牌背、头像和界面图片，并输出预览图 `Builds/Suits.png`。Unity 可直接使用仓库里的 PNG。
- 选中 MainGame 场景的 [CardTable](Assets/Scripts/Table/CardTable.cs) 组件，可调整牌宽、间距、扇形角度、发牌间隔、悬停放大、倾斜、选中抬升、跟手时间和拖动阈值。卡牌模型使用 [PlayingCard](Assets/Prefabs/Cards/PlayingCard.prefab) 预制体，编辑网格生成代码后可执行 **CatCard → Rebuild Card Mesh**。
- [RummyRound](Assets/Scripts/Game/RummyRound.cs) 管理关卡、发牌和次数。[RummyRules](Assets/Scripts/Game/RummyRules.cs) 枚举合法组合，优先给出所选牌的最高分排法。

## 检查与构建

在 Unity 菜单执行 **CatCard → Validate Scenes, UI and Scoring**，检查构建场景、桌面模型、材质、界面预制体、字体、资源地址和计分用例。Build Settings 中保持 MainMenu 在首位，MainGame 在第二位。项目使用 Addressables 1.22.3 和 TextMesh Pro 3.0.7，构建 Player 时同时构建本地 Addressables 内容。分发 Windows 版时请保留整个构建目录。

标题和分数使用为本项目绘制的 [CatCard Ink](Assets/Art/Fonts/CatCardInk.ttf)，仅含标题用字、数字和少量符号。中文正文字体 CatCardSans 是 [Noto Sans SC](https://raw.githubusercontent.com/google/fonts/main/ofl/notosanssc/METADATA.pb) 的重命名子集，随包附带 [SIL 开放字体许可证](Assets/StreamingAssets/Notices/NotoSansSC-OFL.txt)。
