# CatCard 扑克牌美术

## 在 Unity 中查看

用 **CatCard → Open Card Deck** 打开[整副牌](../Assets/Prefabs/Cards/Deck.prefab)。从上到下是黑桃、红桃、方块、梅花，每排从 A 到 K。双击任一[单牌预制体](../Assets/Prefabs/Cards)可单独检查牌面和牌背。正面朝向局部坐标的负 Z 轴，卡牌厚度、倒角和弯曲网格由 [PlayingCard](../Assets/Prefabs/Cards/PlayingCard.prefab) 共享。

![52 张牌面](../Assets/Art/Cards/Faces.png)

## 原稿和输出

| 类型 | 文件 | 用途 |
| --- | --- | --- |
| 角标 | [Ranks.svg](../ArtSource/Cards/Ranks.svg) 与 [Ranks](../Assets/Art/Cards/Ranks) | 13 个独立的白色透明底字形，无需安装字体 |
| 花色 | [Suits.svg](../ArtSource/Cards/Suits.svg)、[Suits](../Assets/Art/Cards/Suits) 和 [Aces](../Assets/Art/Cards/Aces) | 黑桃带胡须，红桃眯眼，方块眨眼，梅花露出两只爪子。A 的大图标分别是鱼、毛线球、纸箱和爪印 |
| 人头牌 | [Court.svg](../ArtSource/Cards/Court.svg) 与 [Portraits](../Assets/Art/Cards/Portraits) | 金边底框与三张独立透明底肖像 |
| 正面 | [Faces](../Assets/Art/Cards/Faces) 和 [Materials](../Assets/Materials/Cards) | 每张卡对应一张 576 × 816 PNG 和一份印刷材质 |
| 牌背 | [Back.svg](../ArtSource/Cards/Back.svg) 与 [Back.png](../Assets/Art/Cards/Back.png) | 共用的深青色猫咪牌背 |

游戏通过 Addressables 加载 `Cards/Deck`，再从中按牌号取出对应预制体。牌面直接使用材质上的 `_Face`、`_Back`。[整副牌预览图](../Assets/Art/Cards/Faces.png)仅用来检查印刷效果。

## 印刷与动作

- 整副牌共用 [Linen.png](../Assets/Art/Cards/Linen.png) 的灰度纹理，关闭 sRGB，开启多级纹理。纸边分为象牙色表层和较深的夹芯。[纸面着色器](../Assets/Shaders/CardPaper.shader)根据弯曲法线、视线和窗光调整反射。
- [CourtParts.svg](../ArtSource/Cards/CourtParts.svg) 用 576 × 816 印刷坐标描述切线、衣领遮挡和眨眼动作。[court.cjs](../Tools/CardArt/court.cjs) 在印刷图左上角往右 80、往下 112 像素处截取 416 × 512 区域，导出三张 2 × 2 部件图集。J、K 移动后露出的四种花色底框保存在 [Plates.png](../Assets/Art/Cards/Portraits/Plates.png)。
- [CourtMotion](../Assets/Scripts/Table/CourtMotion.cs) 控制悬停和计分动作。[CourtPrint](../Assets/Shaders/CourtPrint.cginc) 只移动相应的部件。J 的耳朵错开抖动，头部绕脖颈转动。Q 依次半闭眼、闭眼、睁眼，胸毛轻抬。K 抬头，瞳孔和高光一起跟随指针。动作结束后回到原印刷面，角标、外框和前爪始终固定。
- [Slot.svg](../ArtSource/Cards/Slot.svg) 导出为缺牌虚线，绑定在 [Preview](../Assets/Materials/Cards/Preview.mat)。缺牌位置只用这张纹理，不显示牌面。

## 花色与余牌

每个花色都有外轮廓、表情和 A 牌徽记三层。以黑桃为例，`Spades` 定义轮廓，`Spades-cat` 是镂空的表情，`Spades-detail` 是鱼。表情从油墨中挖空，反白印在宫廷牌和透明图标上也能看清。2 至 10 沿用扑克牌的点位和方向。

余牌面板 [Stock.prefab](../Assets/Prefabs/UI/Stock.prefab) 使用同一套字形和花色离线印制的 [52 张缩略牌](../Assets/Art/Interface/StockFaces.png)。每行 13 个固定位置，游戏只根据牌堆余量显示对应的格子。桌面试排复用原始牌面和 [半透明材质](../Assets/Materials/Cards/Preview.mat)。

## 重新导出

1. 修改对应原稿。[suits.json](../Tools/CardArt/suits.json) 中的 `ink` 控制角标和点阵，`background` 控制人头牌底框。保持 SVG 中的图层 ID 不变。
2. 替换猫咪时保留透明背景，以及文件名和 Unity 的 .meta 文件。[deck.cjs](../Tools/CardArt/deck.cjs) 里的 `portraits` 按牌阶指定肖像和留白。每只猫对应四个花色。
3. 在 `Tools/CardArt` 目录首次使用时运行 `npm ci`，之后运行 `npm run deck` 和 `npm run court`。前者排版并输出牌面和余牌图集，后者导出局部部件、底框和缺牌轮廓。替换肖像后，也要核对切线和转轴。修改[界面原稿](../ArtSource/Interface)后用 `npm run air` 导出按钮、计分栏和余牌底板。已有牌面可直接使用，无需运行 Node.js。
4. 回到 Unity，执行 **CatCard → Validate Scenes, UI and Scoring**。检查四排预制体和贴图对应关系后，观察手牌大小下的耳尖、爪子、角标和花色。

## 纸纹原稿

内置 ImageGen 生成单张灰度纸纹，保留原始 PNG。生成提示词如下。

```text
Square tiling microtexture for rendering a premium linen-finish playing card, 1024 by 1024. Orthographic macro flatbed scan, full bleed, perfectly even middle gray (RGB 128) monochrome albedo detail map. Extremely fine lightly embossed crosshatched dimples of calendered cardstock intertwined with tiny, softly visible short cotton fibers. About 75 fine tiny dimples across, high tactile detail but mild contrast, like a real satin paper playing card under very soft light. Soft random paper tooth, no direction or large-scale shading. Seamless at the edges. Completely fill the frame uniformly. No stains, perimeter, vignetting, crease, artistic brush lines, objects, shapes, text, symbols, speckles of dust, cards or printed artwork.
```

## 首版猫咪肖像

使用内置 ImageGen，根据玩家提供的三张照片绘制。仓库保留插画成品和印刷资源，原始照片留在项目外。Q、K 各自使用对应照片和已经画好的 J 作为参考，以统一描线和比例。

| 牌阶 | 照片 | 角色 | 透明底插画 |
| --- | --- | --- | --- |
| J | Liaoli.jpeg | 黑白德文，保留白鼻线和黑丝带，配小金铃 | [J_Liaoli.png](../Assets/Art/Cards/Portraits/J_Liaoli.png) |
| Q | Nuomi.jpg | 凯米尔色缅因，浅色长毛、耳尖毛和红宝石头冠 | [Q_Nuomi.png](../Assets/Art/Cards/Portraits/Q_Nuomi.png) |
| K | Aoliao.jpg | 暹罗，蓝眼睛、深色面罩和蓝宝石王冠 | [K_Aoliao.png](../Assets/Art/Cards/Portraits/K_Aoliao.png) |

### 提示词

J 使用通用段和 J 段。Q、K 使用风格参考段、通用段和各自的角色段。三次绘制均开启透明背景。

#### 风格参考段

```text
INPUT 1 is the real cat to illustrate. INPUT 2 is a style and pose guide from the same deck, an existing finished JACK. Draw the NEW, distinctly different subject from INPUT 1 in exactly the same illustrated style, weight of dark warm ink, cutout scale and simple royal costume language as the JACK in INPUT 2. Same canvas proportions, facing near front, two paws side by side and fully visible, chest and head. Use the first pet's eyes, colors, markings, features, ear proportions and identity. Do not copy the second pet's particular face, ear proportions, black bow or markings. Only ONE cat.
```

#### 通用段

```text
Create ONE original illustrated game asset, a portrait of this exact real pet as a lovable playing-card court character. Draw the cat from the photo by hand in a beautiful restrained two-dimensional storybook cartoon style. This is a cutout character illustration that will later be printed in the center of a small poker card. No card itself, absolutely no letters, text, brand logos or suit symbols, no border or background whatsoever. The silhouette is a vertical, compact and self-contained bust, framed from just below the front paws up to the ear tips. Both natural cat forepaws rest together at the bottom on an invisible ledge, nothing below the paws. Entire silhouette visible including both ear tips, whiskers and paws. Tight crop with 5% clear margins all around the character, fill the canvas. True transparent alpha background, no colored backdrop, no shadow, no white sticker edge.
Design language: premium vintage screen-printed character art. Warm, endearing, lively expression and recognizably this individual cat. Cat proportions, big head, natural paws, minimal elegant court costume. Confident, slightly varied, quite bold near-black warm espresso ink outlines, smooth curves and a few graphic tufts. Flat, opaque spot colors, one or two broad cel-shadow shapes, limited honey gold accents, crisp graphic motifs, clean high contrast. A few intentional tapered ink marks only. Legible at just 110 pixels wide. Avoid fine hatching, gradients, realism, tiny hairs, texture noise, anime sparkle, shiny 3D, human body, anthropomorphic hands, scenery, floating sparkles or other accessories.
```

#### J

```text
This is the JACK, Liaoli the black and white Devon Rex in the reference photo. Preserve this particular kitten's very distinctive comically huge outward triangular bat ears with dusky pink interiors, short curly charcoal-black fur, dark temples and forehead with that thin little white triangular blaze rising between the eyes, snowy white muzzle and wavy bib, white mittens, tiny bright pink nose, big bright round pale gray-green eyes with round dark pupils. Capture the kitten's ridiculously cute curious gaze slightly UP, lifted chin and tiny pursed mouth just like the photo. Facing forward with a slight tilted head. Keep the black silk ribbon from its photo, tied into a side bow under the chin, with just a neat antique gold stripe near the ends and a tiny gold bell. Remove all lettering and logos from the ribbon. A very small dark petrol teal page's capelet with plain gold piping at the shoulders, mostly hidden by the white chest. This young jack has no hat and no crown. Its big ears and black bow are its signature.
```

#### Q

```text
The QUEEN, Nuomi, the cat shown in INPUT 1. A majestic but sweet long-haired pale cameo cream Maine Coon with beautiful tall ears tipped in unmistakable outward lynx tufts, pale peach ear interiors, pale buttercream shaded tabby markings on the forehead, a soft rosy nose, broad white whisker pads, rich warm amber-brown almond eyes with dark pupils, a fluffy light ivory ruff fanning out around her chin and chest. Preserve the gently tilted head looking a little toward the viewer's LEFT, and her direct, slightly serious and dignified expression from her own photo. Soft and adorable. Tiny delicate low golden queen's tiara with a single small teardrop-shaped rose jewel placed between her ears, so both ear tufts stand out above it. A dark muted cranberry red velvet collar/capelet with narrow gold trim at the shoulders, and a small gold pendant with a rose stone on the ruff. Two fluffy cream paws resting side-by-side. Cream fur silhouette outlined in rich dark ink all around to show up on ivory paper.
```

#### K

```text
The KING, Aoliao, the young seal point Siamese kitten shown in INPUT 1. A particularly cute soft cream Siamese with a rich seal-brown face mask, pointed dark chocolate ears and two chocolate-brown paws on a pale warm ivory body. Big clear blue eyes (irises are visibly sky blue, with dark pupils and tiny white catchlights) and a black nose. Make sure the dark mask remains intact around both eyes, muzzle and nose, gently fading into light cream on the forehead and cheeks. Preserve the slightly turned three-quarter angle and the kitten's gentle and attentive gaze to the viewer's RIGHT from its own photo, relaxed chin. Regal, a little curious, not stern. A miniature substantial three-point gold king's crown with blue sapphire center, perched between its ears. A deep royal blue velvet mantle with narrow gold edge, small white ermine trim, and one round sapphire clasp. There is a little light cream chest visible between the mantle halves. Both dark front paws side-by-side as in the photo. No human in the drawing.
```
