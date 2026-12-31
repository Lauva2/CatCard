# 桌面模型与材质

[Blender 源文件](../ArtSource/CatCardTables.blend) 内有四个场景。在 Blender 顶栏的场景列表中切换，用小键盘 0 进入相机视角，按空格播放 8 秒的循环动画。要查看底图可切换到材质预览。纹理采用相对路径，移动源文件时应保留它和 `Assets/Art/Tables` 之间的目录结构。也可以在 Blender 中选择「文件 → 外部数据 → 打包资源」后另存一份。

| 场景 | 桌面 | 边缘细节 | 游戏资源 |
| --- | --- | --- | --- |
| 主菜单 | 胡桃木书桌 | 猫咪拉花咖啡、项圈和铃铛、布面笔记本 | [底图](../Assets/Art/Tables/Desk.png) · [模型](../Assets/Models/Desk.fbx) · [材质](../Assets/Materials/Tables/Desk.mat) · [预制体](../Assets/Prefabs/Tables/Desk.prefab) |
| 窗台午后 | 瓦楞纸猫抓板 | 2D 橘猫、绿萝盆栽、双色羽毛逗猫棒 | [底图](../Assets/Art/Tables/Scratcher.png) · [模型](../Assets/Models/Scratcher.fbx) · [材质](../Assets/Materials/Tables/Scratcher.mat) · [预制体](../Assets/Prefabs/Tables/Scratcher.prefab) |
| 毛线小巷 | 针织毯 | 绕线球、布老鼠、木针、纽扣和毯边缝线 | [底图](../Assets/Art/Tables/Blanket.png) · [模型](../Assets/Models/Blanket.fbx) · [材质](../Assets/Materials/Tables/Blanket.mat) · [预制体](../Assets/Prefabs/Tables/Blanket.prefab) |
| 屋顶派对 | 夜色中的窗台 | 虎斑猫尾、铃铛、窗外屋檐、星星与纸灯笼 | [底图](../Assets/Art/Tables/MoonlitSill.png) · [模型](../Assets/Models/MoonlitSill.fbx) · [材质](../Assets/Materials/Tables/MoonlitSill.mat) · [预制体](../Assets/Prefabs/Tables/MoonlitSill.prefab) |

## 在 Unity 里调整

打开 **CatCard → Tabletop Preview**，选择桌面后，按住鼠标左键拖动可旋转视角，中键拖动可平移，滚轮可围绕鼠标所指的桌面位置缩放。用「斜视」查看厚度和边缘，用「游戏视角」复位。关闭「道具」和「窗光」可以检查桌面本身。单独关闭「氛围」可检查光晕、蒸汽和浮尘对画面的影响。「落牌反应」会触发当前场景的动作。预览窗口使用独立实例，不会改动游戏场景。需要保存调整时，点击「定位预制体」后打开对应资源。

主菜单和关卡沿用 `MainMenu`、`MainGame` 两个场景。每个 [CardTable](../Assets/Scripts/Table/CardTable.cs) 通过 `Tabletops` 列表切换场景中的模型实例。模型顶面位于 Unity 世界坐标 Y = 0，卡牌和接触阴影以此为基准。

- 在预制体中关闭 `Props_场景名` 节点，可以只看桌面。这个节点下的橘猫、铃铛和玩具均可独立移动或隐藏。打开预览动画，单击猫头和玩具可看互动动作，声音在游戏中播放。
- 在 [Tabletop](../Assets/Scripts/Table/Tabletop.cs) 上选择 `Lighting`。`Sunset` 从书桌右侧投光，`Afternoon` 让窗影掠过猫抓板，`Lamplight` 在毛线球周围留下暖光，`Moonlight` 让蓝色月光斜穿窗台。`Window Light` 控制主光斑的强度，`Atmosphere` 控制蒸汽、浮尘和光晕的可见度。关闭 `Animate` 可定格灯光和动作，`Movement` 控制动作幅度。
- Blender 时间线用于预览动作。FBX 保留模型、关节和蒙皮。Unity 中的 [TableAccent](../Assets/Scripts/Table/TableAccent.cs) 控制待机动作和出牌反馈，暂停时动作随牌局一起停下。
- 对应的桌面材质可调 `Fibre relief`、`Sheen` 和 `Fine texture`。纹理随模型 UV 走，[窗光和叶影](../Assets/Shaders/WindowLight.cginc)用世界坐标投射。桌面、卡牌和道具共用场景方向光。
- [Skylight.svg](../ArtSource/Tables/Skylight.svg) 提供飞鸟和流星遮罩。午后的光斑随已入账的分数缓慢移动。针织毯边的 [ReachingPaw](../Assets/Prefabs/Tables/ReachingPaw.prefab) 复用原有猫爪，前臂使用 [TabbyArm.svg](../ArtSource/Tables/TabbyArm.svg)。这两张素材由 `npm run air` 离线导出。
- 环境按当前牌桌的计时器运行。暂停时动作定格，读档时恢复进度。接近目标后，橘猫会抬头留意牌桌。只有本次计分过关才触发拍爪，结算卡随后出现。
- 道具和 2D 橘猫分别由 `TableAccent.CastContact` 和 `TableKitten.Pose` 写入接触阴影。每张桌面最多支持五段，夜间窗台的猫尾用三段，铃铛用一段。针织毯上两根木针、毛线球、纽扣和布老鼠各占一段。改变模型尺寸或骨骼结构后，可在预览窗口中切到斜视，对照阴影检查落点。
- 重新导出模型时应保留 `Furniture_`、`Props_`、`Move_`、`Curl_` 对象名称及层级，以便已有预制体保持引用。FBX 的材质重映射保存在同名的 `.fbx.meta` 中。

## 道具与环境动画

- 单击咖啡杯，杯子在固定的杯碟里轻转。拉花贴在独立的咖啡液面上，热气跟随杯口。羽毛绕金属扣摆动，两根毛衣针可以分别拨动。点星星或灯笼，挂件会沿悬线摇摆，桌面反光随之变亮。这些动作都不占用出牌、换牌次数。超宽屏上，灯串及其反光跟随中央牌区，其余摆件沿桌边排布。
- [模型细节](../Tools/TableArt/details.py)包含陶瓷、羽毛、毛衣针、灯串和带 UV 的透明网格。[氛围图集](../Assets/Art/Tables/Air.png)来自[矢量原稿](../ArtSource/Tables/Air.svg)。从 `Tools/CardArt` 目录执行 `npm ci`，再执行 `npm run air` 可单独重新导出。图集左上为浮尘，左下为光晕，右侧为蒸汽。
- [氛围材质](../Assets/Materials/Tables/Air.mat)使用[透明着色器](../Assets/Shaders/TableAir.shader)。网格顶点的 Alpha 保存不同的动画相位。蒸汽的偏移从杯口向上逐渐增大。透明网格不写入深度、不投射阴影，牌面会遮挡后方的光点。
- [拉花材质](../Assets/Materials/Tables/Latte.mat)开启 `Printed surface`，使用[拉花贴图](../Assets/Art/Tables/Latte.png)。替换贴图时将主体保留在正中的圆形区域内。桌面底图和杯碟材质可单独更换。

## 计分牌与桌上按键

[DeskObjects.blend](../ArtSource/DeskObjects.blend) 包含 11 件独立的桌面模型，另有 3 张可以翻动的计分页。用 Blender 打开后切换到顶视图可以检查黄铜环、牌页、按键、皮签和筹码。运行以下命令将[模型源脚本](../Tools/TableArt/desk_ui.py)中的设计同步到 Blender 源文件和 [Unity FBX](../Assets/Models/DeskObjects.fbx)。

```text
blender --background --factory-startup --python-exit-code 1 --python Tools/TableArt/desk_ui.py
```

- 各个模型以标签中心为局部原点，纸页朝向 Blender 的正 Z 轴。模型的 X、Y 尺寸使用 1600 × 900 设计坐标。Unity 的 [TableItem](../Assets/Scripts/UI/TableItem.cs) 将面板放在桌面上，按视角修正纵向尺寸，并通过[统一材质](../Assets/Materials/Interface/DeskObjects.mat)表现按压、悬停和不可用状态。
- 关卡签、计分牌和顶部筹码在 [GameHud](../Assets/Prefabs/UI/GameHud.prefab)，手牌按键和牌名标签在 [Hand](../Assets/Prefabs/UI/Hand.prefab)，标题和菜单按键在 [MainMenu](../Assets/Prefabs/UI/MainMenu.prefab)。文字与交互区都在预制体内。进入场景后模型随桌面渲染，文字由 TMP 显示。
- [Hand](../Assets/Prefabs/UI/Hand.prefab) 里「出牌」在左，「换牌」在右。中间的 `Sort controls` 包含共用底座 `SortHolder`、标题「理牌」和两枚独立按键。两枚按键复用同一个 `Sort` 网格。要调整整组的位置，移动 `Sort controls` 即可。
- [结算卡](../Assets/Prefabs/UI/Result.prefab)、[记录册](../Assets/Prefabs/UI/Record.prefab)和[音量面板](../Assets/Prefabs/UI/Sound.prefab)使用[界面原稿](../ArtSource/Interface)离线导出的 PNG。结算卡落桌后盖章，第三关通关时加上皇冠。按键和滑块仍由 Unity UI 处理输入。
- [GameHud](../Assets/Prefabs/UI/GameHud.prefab) 里的 `Card points` 复用一枚[分值标签](../ArtSource/Interface/PointTag.svg)。[计分动画](../Assets/Scripts/UI/GameHudUI.cs) 同步驱动加分、计分页和铃声。[牌面材质](../Assets/Shaders/CardPaper.shader) 的 `_Tally` 标记正在计分的牌。
- [CardView](../Assets/Scripts/Table/CardView.cs) 调用 [ScoreMotion.Sample](../Assets/Scripts/Table/ScoreMotion.cs) 修改当帧的显示姿态。单牌先翘角，再抬起、落桌并轻微回弹。回弹可延续到下一拍，金边与分值标签在本拍结束时消失。`CardPose.CoveredEdge` 记录相邻牌压住的宽度，用于给右侧牌的角标留出空间。
- [CardTable.CountGroups](../Assets/Scripts/Table/CardTable.cs) 按牌组内的实际位置分配动作。顺子逐张抬起，同点组同时向两侧展开。每种牌型共用一拍。倍率反光只扫过参与加倍的新牌，重组的旧牌单独反向轻摆。计分时材质参数 `_ScoreShade` 让未高亮的桌牌稍暗，补牌时恢复。
- [ScoreBeat](../Assets/Scripts/Table/ScoreMotion.cs) 让牌面、分值和落桌声共用同一节拍。最后一张在抬起时停留，落下时牌边稍晚于中心复位。[接触阴影](../Assets/Shaders/ContactShadow.shader) 根据各边离桌面的高度分别调整清晰度和扩散范围。
- [PlayingCard](../Assets/Prefabs/Cards/PlayingCard.prefab) 的 `Edge gleam` 挂在牌面下，默认关闭。达到 ×4 时，首尾两张新牌各显示一次反光。[反光材质](../Assets/Materials/Cards/Gleam.mat) 复用[桌面图集](../ArtSource/Tables/Tap.svg)里的四角星和柔光。补牌和反光共用 `ScoreBeat.AwardTail`，避免补牌遮住牌边。
- [TableAudio](../Assets/Scripts/Table/TableAudio.cs) 为掀牌、滑动、落牌、整叠牌各准备两段交替播放的录音。落牌还会叠加桌面 `Tap` 的材质声。铃声逐张上行，结算时从单音开始，×2、×4、×6 分别加入五度、三度、高八度。
- 主菜单的雨声和三关的树叶声、呼噜声、虫鸣共用两条交叉淡化的声道，约 1.1 秒切换完毕。环境、纸牌、桌面和铃声跟随音效滑块，背景音乐独立控制。全部静音时保留两个音量值。
- 余牌表、便签和弹窗使用[界面矢量原稿](../ArtSource/Interface)和[静态印刷图](../Assets/Art/Interface)。在 Tools/CardArt 下运行 `npm run air` 导出。余牌的数字、花色和手牌共用印刷字形，随 `npm run deck` 导出。
- [TableAccent](../Assets/Scripts/Table/TableAccent.cs) 的 Path Root 引用本地坐标系，Path 是沿物件摆放的触摸点，Path Radius 控制线两侧的拾取宽度。修改叶片、项圈、灯线、逗猫棒、布老鼠尾巴和毛线末端时，请一起检查触摸点。相邻点之间整段都能点。每个摆件独立处理连点。

## 桌面点按

单击空白桌面会出现短暂的爪印、压痕和碎屑。杯子、橘猫和可拨动的摆件优先响应，冷却中也不会触发下面的桌面。手牌、桌牌、预览牌、牌堆和按钮各自处理输入。在 **Tabletop Preview** 中也能点按桌面查看动作，声音只在游戏里播放。

| 桌面 | 飞屑 | 拟音文件前缀 |
|---|---|---|
| Desk | 木屑 | TapWalnut |
| Scratcher | 瓦楞纸片 | TapCardboard |
| Blanket | 弯曲的绒线 | TapKnit |
| MoonlitSill | 月光下的闪点 | TapSill |

- [TableTap](../Assets/Scripts/Table/TableTap.cs) 由每个桌面预制体的 `Tap` 字段配置，可分别调节时长、音量和两段音效。效果随牌局暂停，印记不会写进桌面贴图。
- [Tap.svg](../ArtSource/Tables/Tap.svg) 是白色透明图集的原稿。用 `npm run air` 导出 [Tap.png](../Assets/Art/Tables/Tap.png)。[网格](../Assets/Meshes/Tap.asset) 存有六组平面，每组的第二套 UV 记录落点编号、形状、朝向和飞行参数。[着色器](../Assets/Shaders/TableTap.shader) 控制飞散轨迹和淡出。全部消退后关闭渲染器。
- [八段拟音](../Assets/Audio) 来自 Sound 的四条独立录音。每种材质各截取两次敲击，修整起音、底噪和尾音，转为 44.1 kHz 单声道 PCM。音量和左右声像由桌面的设置及落点控制，独立音轨跟随全局静音。

## 2D 橘猫

[猫抓板预制体](../Assets/Prefabs/Tables/Scratcher.prefab)的 `Props_Scratcher` 下挂着独立的 [Kitten](../Assets/Prefabs/Tables/Kitten.prefab)。在 Unity 里选中它可以移动整只猫，关闭该节点可以隐藏小猫。橘猫独立于 Blender 模型，单独重新导出桌子、盆栽和羽毛都不会改变小猫的画稿。

- [分层插画](../Assets/Art/Tables/Kitten.png)包括脸、耳朵、身体、铃铛、两种闭眼表情和三种爪子姿态。所有部件共用一张 1024 × 1024 透明图集，用 `SpriteRenderer` 和 `SortingGroup` 排序。[插画着色器](../Assets/Shaders/Kitten.shader)只让窗光轻微改变颜色。牌经过时由场景深度处理遮挡。
- [TableKitten](../Assets/Scripts/Table/TableKitten.cs) 用牌桌的时钟驱动视线、呼吸、眨眼和耳朵。点按会举爪，约 13 秒不动鼠标会打盹。出牌成功会眨一下眼，拖牌靠近时会让开。暂停会同时停住这些动作。
- 小猫和牌面共用[绘图工具和色板](../Tools/CardArt/ink.cjs)。修改[小猫画稿](../Tools/CardArt/kitten.cjs)后，在 `Tools/CardArt` 下首次执行 `npm ci`，然后执行 `npm run kitten`。只改轮廓和颜色时保留原有切片的位置、尺寸和轴心。如增减部件，需在 Unity 的 Sprite Editor 中同步调整切片和预制体引用。

## 重建 3D 桌面

工程已包含可直接使用的 FBX 和材质。需要修改程序化建模方式时，再编辑 [Tools/TableArt](../Tools/TableArt)。生成脚本会覆盖 `ArtSource/CatCardTables.blend` 和四个 FBX。若曾在 Blender 里手工调整，请先另存这些修改。

```powershell
& "<Blender 安装目录>/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/TableArt/build_tables.py
```

修改[盆栽模型](../Tools/TableArt/companions.py)后，可在命令末尾加 `-- Scratcher`，只导出猫抓板的 FBX。此时仍会重建含四个场景的 Blender 工程。

## 拉花插画的生成记录

使用内置 imagegen 工具生成独立的 `Assets/Art/Tables/Latte.png`。原始提示词如下。

```text
One square 1:1 game surface texture, full bleed. A straight perpendicular view down at a flat surface of honey caramel colored espresso crema, WITH an adorable crisp little white milk-foam illustration of a curled sleeping cat centered perfectly on the coffee. This will be UV-mapped onto the ROUND coffee surface of a 3D cup, so there should be NO CUP OR RIM visible at all. Coffee extends to every edge and corner of this square. No border at all. No objects, no props. Polished handmade warm cozy storybook art direction.
The centerpiece is a very simple iconic graphic in ivory microfoam with bold clean dark caramel coffee marks, strong clear silhouette. A chubby peacefully sleeping cream-white tabby kitten with two little pointed triangular ears, a round head resting on two small paws in front, eyes contently closed (two little curved lines), tiny nose and smile, 3 simple coffee-colored forehead stripes, curled tail striped with two or three bold curved brush marks. Cat alone, no bed. A couple of tiny white latte art hearts tucked near the sleeping face. Friendly, few shapes, no intricacy. Basically two tones. Super readable even at thumbnail size, smoothly poured soft edges. THE WHOLE MILK FOAM CAT AND HEARTS must fit within a CENTERED CIRCLE 72 percent of the image diameter, leave plenty of clear dark caramel coffee around on every side. Small lighter natural marbling along far perimeter, a few minute air bubbles. Surface itself is subtly hand-painted in toasty amber brown tones, even diffuse unlit albedo. No flash, shadows or shine. No photoreal animal, no 3D form sticking up out of the drink. No text, letters, numbers, trademarks or signature, no saucer, no handle, no streaks crossing the face.
```

## 底图的编辑记录

四张底图使用内置 imagegen 工具分别清除了早期插画中的道具、环境和定向光影。下列提示词对应最终的材质底图。

### 主菜单 · Assets/Art/Tables/Desk.png

```text
Use case: precise-object-edit
Asset type: clean full-bleed albedo texture for a real 3D tabletop. Edit input image 1. Keep the same 16:9 landscape orientation, current scale of the texture, overhead camera, and lovely hand-painted gouache medium.
Primary request: Remove the cat collar and bell, book and all objects, streaks of light, leaves, window and every cast shadow including all bright orange sunbeams. Extend the existing hand-painted medium warm dark walnut grain all the way into every edge. Preserve restrained natural grain, tiny scratches, a few small knots, the subdued russet color of the center of the desk. Single uninterrupted grain running horizontally across the image; remove straight black horizontal plank seams as these will be modelled separately in 3D.
Lighting: uniform flat diffuse material scan. No baked lighting, light direction, vignetting, hotspots or gradient. Retain the fine local value variation of the material itself so it still feels tactile.
Only the raw material fills the entire frame with no additional elements. No text, no logo, no watermark, no decorative details, no cards, no cats, no props.
```

### 窗台午后 · Assets/Art/Tables/Scratcher.png

```text
Use case: precise-object-edit
Asset type: clean full-bleed albedo texture for a real 3D tabletop. Edit input image 1. Keep the same 16:9 landscape orientation, current scale of the texture, overhead camera, and lovely hand-painted gouache medium.
Primary request: Remove the cat leg, orange paw, paper scraps, plant and all leaves, the surrounding raised brown paper rim and underlying wood. Erase the patches of light from the window and any directional shadow. Extend only the original exposed fine fluting of the cat scratcher's central kraft cardboard to the complete canvas including corners. Keep the exact existing chipboard character, natural slightly irregular tiny repeating horizontal rows visible from directly above, muted warm caramel / honey kraft brown. Keep their original scale. No borders, no crease or seams.
Lighting: uniform flat diffuse material scan. No baked lighting, light direction, vignetting, hotspots or gradient. Retain the fine local value variation of the material itself so it still feels tactile.
Only the raw material fills the entire frame with no additional elements. No text, no logo, no watermark, no decorative details, no cards, no cats, no props.
```

### 毛线小巷 · Assets/Art/Tables/Blanket.png

```text
Use case: precise-object-edit
Asset type: clean full-bleed albedo texture for a real 3D tabletop. Edit input image 1. Keep the same 16:9 landscape orientation, current scale of the texture, overhead camera, and lovely hand-painted gouache medium.
Primary request: Remove the toy mouse, its string, the coral yarn ball and the loose yarn. Completely remove the golden side lighting on the upper left and any cast shadows. Continue only the original rich muted petrol / teal dyed knitted wool evenly to all four edges. Preserve the existing vertical columns of soft, plump knit V stitches, subtle variations in individual strands and original loop scale. No border, no visual focus, no fraying at the edges.
Lighting: uniform flat diffuse material scan. No baked lighting, light direction, vignetting, hotspots or gradient. Retain the fine local value variation of the material itself so it still feels tactile.
Only the raw material fills the entire frame with no additional elements. No text, no logo, no watermark, no decorative details, no cards, no cats, no props.
```

### 屋顶派对 · Assets/Art/Tables/MoonlitSill.png

```text
Use case: precise-object-edit
Asset type: clean full-bleed albedo texture for a real 3D tabletop. Edit input image 1. Keep the same 16:9 landscape orientation, current scale of the texture, overhead camera, and lovely hand-painted gouache medium.
Primary request: Remove the entire window and its frame, outside view, rooftops, foliage, tail, collar, bell and every object. Completely remove window reflections and ALL shadows of leaves on the left. Extend just the original horizontal dark ink-blue / smoky indigo stained wood texture of the central surface all the way to the top and bottom edges including corners. Preserve small mellow scuffs and delicate natural horizontal brush textures. No board edges or straight seams; these will be modeled separately in 3D.
Lighting: uniform flat diffuse material scan. No baked lighting, light direction, vignetting, hotspots or gradient. Retain the fine local value variation of the material itself so it still feels tactile.
Only the raw material fills the entire frame with no additional elements. No text, no logo, no watermark, no decorative details, no cards, no cats, no props.
```
