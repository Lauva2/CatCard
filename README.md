# CatCard · 猫猫牌

一款猫咪主题的 3D 拉米牌闯关游戏。每关有 4 次出牌和 3 次换牌，依次挑战 150、250、400 分。得分取决于新牌分值和组合难度。

换电脑继续开发时，先读 [开发约定](AGENTS.md) 和 [项目交接与下一步](Docs/CodexHandoff.md)。[肉鸽玩法设计](Docs/RoguelikeDesign.md) 单独记录已确认的目标、试玩参数和未决问题。

## 试玩

用 Unity 2022.3.62f2 打开项目，等 Package Manager 完成导入后，打开 [MainMenu](Assets/Scenes/MainMenu.unity) 并按 Play。调试牌桌时也能从 [MainGame](Assets/Scenes/MainGame.unity) 开始，游戏会先初始化主菜单中的管理器，再进入牌局。

在主菜单点「新游戏」，选一只猫咪，点「一起出发」。也可以先从「收藏」翻看全部伙伴和造型，点「选它开局」带着当前选择回到开局页。「收藏」左页下方的「扑克牌收藏」可查看宫廷猫咪、牌面、牌背与成就。

主菜单和图鉴支持方向键、`Tab` 和 `Shift+Tab`。在图鉴中用方向键选猫，按 `Enter` 确认，按 `Esc` 逐层返回。

鼠标移入手牌时牌面轻晃，停留后随指针倾斜，并显示牌名和分值。短按选中，牌会快速上移。按住约 0.2 秒就能拿起，原地松开只放回。也可以直接拖动。抓住任意一张已选牌往上拖，就能带起整组。

按住 **Shift** 再按下鼠标左键，横着划过手牌就能连选。从已选牌开始划则连续取消。划回去不会重复切换，同一次划选中按右键或 `Esc` 可以撤销。

手牌下方从左到右是「出牌」「理牌」「换牌」。按「点数」从 A 排到 K，按「花色」依次排黑桃、红桃、方块、梅花。手牌依次滑到新位置，金色下划线标出当前排法。补牌和换牌会沿用选择的排序，左右拖动手牌时会留出插入位置，松开后改为手动排位。拖动中按右键或 `Esc` 可撤销这次移动，保留原来的排序和选择。

选牌后，能配合的手牌会亮边，可以借用的桌牌会轻轻发亮。能出牌时，桌上的旧牌会移到预计位置，原位短暂保留重组牌的淡影。半透明金边牌表示新加入的手牌。取消选牌就会还原桌面。计分牌显示组合名、**基础分 × 倍率**、当前分和目标分。

**指定同组**时，把手牌拖到同点或同花色桌牌的中央。两张牌一起亮出青绿双边后松手，它们会排在同一组。出现红边时松手，牌会回到手上。移回桌面空白处或点击「出牌」仍按最高分排牌。

出不了牌时，也可以点一下变灰的「出牌」。多选的牌会轻晃。只差手里几张牌就能成组时，桌上短暂出现空位虚线，不扣次数。

新牌随铃声逐张翘起，计分逐渐加快，最后一张稍停再落下。顺子从左到右依次抬起，同点组像扇子一样展开。重组的旧牌会反向轻摆。结算时，蓝红两页向乘号收拢，中央弹出本手得分。达到目标时，整块计分牌会轻震一下。

在右上角牌堆上悬停查看余牌，移开就会收起。余牌按花色和点数固定排布，抽牌顺序保密。单击牌堆会拨动上面几张。单击桌牌会轻弹，悬停密排的桌牌可以近看牌面。

在 J、Q、K 上多停一会儿，可以看到德文猫转耳歪头、缅因猫眨眼和暹罗猫追着鼠标看。抓板上偶尔有鸟影经过，毛毯边会伸出一只爪子拨线球，屋顶能看到流星的倒影。书桌雨声、树叶声、呼噜声和夜间虫鸣跟随「音效」音量。

单击桌面会留下短暂的爪印。木板、瓦楞纸、毛毯和夜间窗台各有两段敲击声和不同的飞屑。第一关的橘猫会跟着鼠标看，摸摸它的头或爪子，它会眯眼举爪，喵一声。试着转一转主菜单的咖啡杯，拨动猫抓板上的羽毛、针织毯上的毛线球和木针，或点亮屋顶的星星和纸灯笼。叶片、笔记本、缝线纽扣、布老鼠、项圈、铃铛和猫尾巴也可以点。这些互动都不消耗出牌或换牌次数。

| 操作 | 快捷键 |
| --- | --- |
| 从左到右选中或取消一张手牌 | `1` 至 `8` |
| 横向连续选牌或取消 | `Shift` + 鼠标左键拖动 |
| 确认出牌 | 空格或回车 |
| 换掉选中的 1 至 3 张牌 | `D` |
| 提示或补全已选牌，优先找能直接过关的组合 | `H` |
| 取消拖动或清空选择 | 右键 |
| 依次取消操作、关闭弹窗或打开暂停菜单 | `Esc` |

**首局试一手**　换掉红桃 2 和方块 7，再选黑桃 A、6、7、8，红桃 5 和方块 5。桌上的黑桃 5 会从顺子转到同点组，这一手的基础分是 52，三张新牌成组、双牌型和重组使倍率升到 4，合计 208 分。详见[组牌规则、倍率与计分示例](Docs/RummyCombat.md)。

### 续局与记录

第一次开局使用上面的固定牌面，以后每关从 80 组牌序中抽取。重试沿用当前牌序。每关结束后，结算卡会列出关卡总分、目标、最高分的一手、最高倍率和剩余出牌次数。

有存档时，主菜单的「继续游戏」会还原牌桌、剩余次数、手牌顺序、已选牌、伙伴和造型。查看伙伴、换装和取消开局都会保留原牌局。点「一起出发」后确认开始新局，才会替换原进度。通关后清除续局进度，保留历史记录和音量设置。主菜单、图鉴和暂停菜单里的喇叭可以分别调整音乐和音效，也可以一键静音。

[本地存档](Assets/Scripts/Game/PlayerProgress.cs)写入 `Application.persistentDataPath` 下的 `catcard-v1.json`。出牌和换牌立即保存，选牌、理牌和音量调整会合并短时间内的连续操作。载入时按本关的操作记录重建牌局，主文件损坏时尝试读取上一次备份。

### 自由练习、回放和收藏

- **练习**可以从整副牌中选 1～8 张手牌、任意合法桌牌和三处场景。点「最优解」会选中当前得分最高的一手，确认出牌后可撤销、重做或重来。
- **记录 → 牌局回放**保留最近五场。可看整局或最佳一手，也可以直接点结算卡的「最高分组合」。练习和回放都不会覆盖正式闯关进度或重复计分。
- **收藏 → 扑克牌收藏**可以翻看利奥利、糯米和奥利奥的图鉴，搭配七种牌面和七种牌背，查看已收集的成就徽章。

详见[操作、统计和测试牌局](Docs/PracticeAndCollection.md)。

## 猫咪伙伴配置

打开 **CatCard → 猫咪伙伴配置**，点选立绘即可更换伙伴的名字、形象、流派、被动和主动技能。技能下拉框可选「留空」，旁边的「编辑」可调整共享技能的数值与说明。按 `Ctrl+S` 保存到 [Companions.asset](Assets/Configs/Companions.asset)。

共 14 只伙伴。糯米、奥利奥、利奥利和米粒的两个技能位都留空，其余 10 只各有一组初始搭配。详见[流派搭配、切换立绘与技能配置](Docs/Companions.md)。选猫页展示配置中的技能，牌局尚未启用技能效果。

## 牌组和插画

闯关使用完整 52 张牌。A 计 1 分，2～10 按牌面计分，**J 计 11 分、Q 计 12 分、K 计 13 分**。A 只能接 2，同花 10、J、Q、K 可以组成顺子。

- 在 Unity 点 **CatCard → Open Card Deck**，或直接打开 [Deck.prefab](Assets/Prefabs/Cards/Deck.prefab)，可以正面查看按花色分成四排的 52 张牌。[整副牌预览](Assets/Art/Cards/Faces.png)无需运行游戏即可查看。
- 在 [Spades](Assets/Prefabs/Cards/Spades)、[Hearts](Assets/Prefabs/Cards/Hearts)、[Diamonds](Assets/Prefabs/Cards/Diamonds)、[Clubs](Assets/Prefabs/Cards/Clubs) 内双击单张预制体可单独编辑。它们继承同一张 [3D 牌坯](Assets/Prefabs/Cards/PlayingCard.prefab)，通过材质绑定各自的 PNG。游戏通过 Addressables 的 `Cards/Deck` 加载牌组，按需实例化。
- J 是 [Liaoli](Assets/Art/Cards/Portraits/J_Liaoli.png)，Q 是 [Nuomi](Assets/Art/Cards/Portraits/Q_Nuomi.png)，K 是 [Aoliao](Assets/Art/Cards/Portraits/K_Aoliao.png)。[牌面制作说明](Docs/CardArt.md)列出了各层原稿、插画提示词和离线导出步骤。

## 场景与界面

[GameManager](Assets/Scripts/GameManager.cs) 在主菜单初始化，跨场景保留，负责进入牌局、结算、转场、重试和返回主菜单。它和 [UIManager](Assets/Scripts/UI/UIManager.cs) 共用一套画布与输入系统。界面预制体放在 [Assets/Prefabs/UI](Assets/Prefabs/UI)，文本使用 TextMesh Pro，实例通过 Addressables 加载。

| 画布层级，从下至上 | 现有界面 |
| --- | --- |
| Bottom | MainMenu、GameHud |
| Common | Hand、Stock、PracticeBar、ReplayBar |
| Pop | Rules、Pause、Result、Record、Sound、NewGame、CompanionAlbum、PracticeSetup、ReplayList、Album |
| Top | Curtain、Achievement |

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

在 Unity 中打开 **CatCard → Tabletop Preview**，可以切换主菜单的木桌和三关的猫抓板、针织毯、月夜窗台。按住鼠标左键旋转视角，滚轮缩放。关闭「道具」和「窗光」可单看桌面，「氛围」可切换蒸汽、浮尘和光晕。四套桌面模型共用一个 [Blender 源文件](ArtSource/CatCardTables.blend)。桌边的[橘猫](Assets/Prefabs/Tables/Kitten.prefab)是独立的 2D 插画预制体。模型、材质、光影和落牌反应的调整方法见[桌面美术说明](Docs/TableArt.md)。

- 猫耳和表情直接嵌在[四种花色](ArtSource/Cards/Suits.svg)里，角标、数字牌点阵和余牌缩略图共用这套原稿。修改 [suits.json](Tools/CardArt/suits.json) 的 `ink` 和 `background` 即可调整配色。黑桃、红桃、方块、梅花分别对应 `spades`、`hearts`、`diamonds`、`clubs`。
- Unity 直接使用仓库中的静态 PNG。美术调整后，在 `Tools/CardArt` 运行 `npm ci` 和 `npm run deck` 可单独重新导出卡牌。运行 `npm run draw` 还会重新导出头像、橘猫和界面图片。
- 选中 MainGame 场景的 [CardTable](Assets/Scripts/Table/CardTable.cs) 组件，可调整牌宽、间距、扇形角度、发牌间隔、移入晃动和倾斜角度、选中抬升距离和速度、长按时间、跟手时间和拖动阈值。卡牌模型使用 [PlayingCard](Assets/Prefabs/Cards/PlayingCard.prefab) 预制体，编辑网格生成代码后可执行 **CatCard → Rebuild Card Mesh**。
- [桌面控件的 Blender 源文件](ArtSource/DeskObjects.blend) 包含翻页计分牌、关卡签、筹码和按键。[TableItem](Assets/Scripts/UI/TableItem.cs) 负责把实体模型放在对应界面文字下，并处理按压和回弹。
- 卡牌在[纸面着色器](Assets/Shaders/CardPaper.shader)中随拖动和落桌弯曲。运行 `npm run court` 可从原画重新导出猫咪局部动作和缺牌轮廓，具体见[印刷说明](Docs/CardArt.md)。
- 主菜单 GameManager 上的 [TableAudio](Assets/Scripts/Table/TableAudio.cs) 管理纸声、猫叫、铃声、环境与配乐。纸牌拟音和环境底声由 Sound 生成。计分时按音程播放离线导出的 [CollarBell](Assets/Audio/CollarBell.wav)。原创配乐[《窗台午后》](Assets/Audio/WindowBossa.ogg) 使用 Sound 生成，剪为 114 秒立体声循环，在场景之间连续播放。声音按钮会一起静音。
- [RummyRound](Assets/Scripts/Game/RummyRound.cs) 管理关卡、发牌和次数。[RummyRules](Assets/Scripts/Game/RummyRules.cs) 枚举合法组合，优先给出所选牌的最高分排法。

## 检查与构建

在 Unity 菜单执行 **CatCard → Validate Scenes, UI and Scoring**，检查构建场景、桌面模型、52 张牌的贴图和预制体、伙伴配置、界面、字体、资源地址和计分用例。Build Settings 中保持 MainMenu 在首位，MainGame 在第二位。项目使用 Addressables 1.22.3 和 TextMesh Pro 3.0.7，构建 Player 时同时构建本地 Addressables 内容。分发 Windows 版时请保留整个构建目录。

标题和分数使用为本项目绘制的 [CatCard Ink](Assets/Art/Fonts/CatCardInk.ttf)，仅含标题用字、数字和少量符号。中文正文字体 CatCardSans 是 [Noto Sans SC](https://raw.githubusercontent.com/google/fonts/main/ofl/notosanssc/METADATA.pb) 的重命名子集，随包附带 [SIL 开放字体许可证](Assets/StreamingAssets/Notices/NotoSansSC-OFL.txt)。
