# 桌面模型与材质

[Blender 源文件](../ArtSource/CatCardTables.blend) 内有四个场景。在 Blender 顶栏的场景列表中切换，用小键盘 0 进入相机视角，按空格播放 8 秒的循环动画。要查看底图可切换到材质预览。纹理采用相对路径，移动源文件时应保留它和 `Assets/Art/Tables` 之间的目录结构。也可以在 Blender 中选择「文件 → 外部数据 → 打包资源」后另存一份。

| 场景 | 桌面 | 边缘细节 | 游戏资源 |
| --- | --- | --- | --- |
| 主菜单 | 胡桃木书桌 | 项圈和铃铛、布面笔记本 | [底图](../Assets/Art/Tables/Desk.png) · [模型](../Assets/Art/Tables/Desk.fbx) · [材质](../Assets/Art/Tables/Desk.mat) · [预制体](../Assets/Prefabs/Tables/Desk.prefab) |
| 窗台午后 | 瓦楞纸猫抓板 | 2D 橘猫、绿萝盆栽 | [底图](../Assets/Art/Tables/Scratcher.png) · [模型](../Assets/Art/Tables/Scratcher.fbx) · [材质](../Assets/Art/Tables/Scratcher.mat) · [预制体](../Assets/Prefabs/Tables/Scratcher.prefab) |
| 毛线小巷 | 针织毯 | 绕线球、布老鼠 | [底图](../Assets/Art/Tables/Blanket.png) · [模型](../Assets/Art/Tables/Blanket.fbx) · [材质](../Assets/Art/Tables/Blanket.mat) · [预制体](../Assets/Prefabs/Tables/Blanket.prefab) |
| 屋顶派对 | 夜色中的窗台 | 虎斑猫尾、铃铛、窗外屋檐 | [底图](../Assets/Art/Tables/MoonlitSill.png) · [模型](../Assets/Art/Tables/MoonlitSill.fbx) · [材质](../Assets/Art/Tables/MoonlitSill.mat) · [预制体](../Assets/Prefabs/Tables/MoonlitSill.prefab) |

## 在 Unity 里调整

打开 **CatCard → Tabletop Preview**，选择桌面后，按住鼠标左键拖动可旋转视角，滚轮可缩放。用「斜视」查看厚度和边缘，用「游戏视角」复位。关闭「道具」和「窗光」可以检查桌面本身。「落牌反应」会触发当前场景的动作。预览窗口使用独立实例，不会改动游戏场景。需要保存调整时，点击「定位预制体」后打开对应资源。

主菜单和关卡沿用 `MainMenu`、`MainGame` 两个场景。每个 [CardTable](../Assets/Scripts/Table/CardTable.cs) 通过 `Tabletops` 列表切换场景中的模型实例。模型顶面位于 Unity 世界坐标 Y = 0，卡牌和接触阴影以此为基准。

- 在预制体中关闭 `Props_场景名` 节点，可以只看桌面。这个节点下的橘猫、铃铛和玩具均可独立移动或隐藏。打开预览动画，单击猫头和玩具可看互动动作，声音在游戏中播放。
- 在 [Tabletop](../Assets/Scripts/Table/Tabletop.cs) 上把 `Window Light` 设为 0 可去掉窗格光斑。关闭 `Animate` 可定格灯光和动作，`Movement` 控制动作幅度。
- Blender 时间线用于预览动作。FBX 保留模型、关节和蒙皮。Unity 中的 [TableAccent](../Assets/Scripts/Table/TableAccent.cs) 控制待机动作和出牌反馈，暂停时动作随牌局一起停下。
- 对应的桌面材质可调 `Fibre relief`、`Sheen` 和 `Fine texture`。纹理随模型 UV 走，[窗光和叶影](../Assets/Shaders/WindowLight.cginc)用世界坐标投射。桌面、卡牌和道具共用场景方向光。
- 道具和 2D 橘猫分别由 `TableAccent.CastContact` 和 `TableKitten.Pose` 写入接触阴影。每张桌面最多支持四段，夜间窗台的猫尾用三段，铃铛用一段。改变模型尺寸或骨骼结构后，可在预览窗口中切到斜视，对照阴影检查落点。
- 重新导出模型时应保留 `Furniture_`、`Props_`、`Move_`、`Curl_` 对象名称及层级，以便已有预制体保持引用。FBX 的材质重映射保存在同名的 `.fbx.meta` 中。

## 2D 橘猫

[猫抓板预制体](../Assets/Prefabs/Tables/Scratcher.prefab)的 `Props_Scratcher` 下挂着独立的 [Kitten](../Assets/Prefabs/Tables/Kitten.prefab)。在 Unity 里选中它可以移动整只猫，关闭该节点可以隐藏小猫。Blender 中只保留桌面和盆栽，单独重新导出桌子不会改变小猫的画稿。

- [分层插画](../Assets/Art/Tables/Kitten.png)包括脸、耳朵、身体、铃铛、两种闭眼表情和三种爪子姿态。所有部件共用一张 1024 × 1024 透明图集，用 `SpriteRenderer` 和 `SortingGroup` 排序。[插画着色器](../Assets/Shaders/Kitten.shader)只让窗光轻微改变颜色。牌经过时由场景深度处理遮挡。
- [TableKitten](../Assets/Scripts/Table/TableKitten.cs) 用牌桌的时钟驱动视线、呼吸、眨眼和耳朵。点按会举爪，约 13 秒不动鼠标会打盹。出牌成功会眨一下眼，拖牌靠近时会让开。暂停会同时停住这些动作。
- 小猫和牌面共用[绘图工具和色板](../Tools/CardArt/ink.cjs)。修改[小猫画稿](../Tools/CardArt/kitten.cjs)后，在 `Tools/CardArt` 下首次执行 `npm ci`，然后执行 `npm run kitten`。只改轮廓和颜色时保留原有切片的位置、尺寸和轴心。如增减部件，需在 Unity 的 Sprite Editor 中同步调整切片和预制体引用。

## 重建 3D 桌面

工程已包含可直接使用的 FBX 和材质。需要修改程序化建模方式时，再编辑 [Tools/TableArt](../Tools/TableArt)。生成脚本会覆盖 `ArtSource/CatCardTables.blend` 和四个 FBX。若曾在 Blender 里手工调整，请先另存这些修改。

```powershell
& "<Blender 安装目录>/blender.exe" --background --factory-startup --python-exit-code 1 --python Tools/TableArt/build_tables.py
```

修改[盆栽模型](../Tools/TableArt/companions.py)后，可在命令末尾加 `-- Scratcher`，只导出猫抓板的 FBX。此时仍会重建含四个场景的 Blender 工程。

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
