# 猫咪伙伴立绘

[伙伴配置与搭配](Companions.md) · [伙伴图片目录](../Assets/Art/Companions) · [原有宫廷牌立绘](../Assets/Art/Cards/Portraits)

14 只伙伴共有 20 张透明底立绘。利奥利、糯米、奥利奥直接引用宫廷牌原画。其余 17 张为内置 ImageGen 生成的独立 PNG，包含本次新增的五只伙伴和五套动作造型。

伙伴专用 PNG 保留 1122 × 1402 的原始像素。Unity 导入时按比例将长边限制为 512 像素，开启多级纹理与三线性过滤。将来需要放大到全屏时，可单独调高对应图片的 Max Size。三张宫廷牌继续沿用原导入设置，编辑器在预览时为它们缓存平滑的缩略图。

## 文件索引

[查看全部默认造型](Companions.png) · [对比六组主图与备用图](CompanionLooks.png)

| 猫咪 | 主立绘 | 特征 | 备用立绘 |
| --- | --- | --- | --- |
| 饭团 | [FantuanDetective.png](../Assets/Art/Companions/FantuanDetective.png) | 举放大镜找牌 | [Fantuan.png](../Assets/Art/Companions/Fantuan.png) |
| 利奥利 | [J_Liaoli.png](../Assets/Art/Cards/Portraits/J_Liaoli.png) | 蝴蝶结和铃铛 | — |
| 糯米 | [Q_Nuomi.png](../Assets/Art/Cards/Portraits/Q_Nuomi.png) | 红宝石头冠与红披风 | — |
| 奥利奥 | [K_Aoliao.png](../Assets/Art/Cards/Portraits/K_Aoliao.png) | 蓝宝石王冠与蓝披风 | — |
| 乌梅 | [WumeiMagician.png](../Assets/Art/Companions/WumeiMagician.png) | 礼帽魔术师看牌 | [Wumei.png](../Assets/Art/Companions/Wumei.png) |
| 花卷 | [HuajuanToy.png](../Assets/Art/Companions/HuajuanToy.png) | 穿格裙抱着布鱼 | [Huajuan.png](../Assets/Art/Companions/Huajuan.png) |
| 麦穗 | [MaisuiField.png](../Assets/Art/Companions/MaisuiField.png) | 抬爪扶草帽 | [Maisui.png](../Assets/Art/Companions/Maisui.png) |
| 芝麻 | [ZhimaSailor.png](../Assets/Art/Companions/ZhimaSailor.png) | 穿水手服趴救生圈 | [Zhima.png](../Assets/Art/Companions/Zhima.png) |
| 米粒 | [Mili.png](../Assets/Art/Companions/Mili.png) | 歪头坐姿 | [MiliRest.png](../Assets/Art/Companions/MiliRest.png) |
| 蓝莓 | [Lanmei.png](../Assets/Art/Companions/Lanmei.png) | 交叠双爪，背心挂金表 | — |
| 云朵 | [Yunduo.png](../Assets/Art/Companions/Yunduo.png) | 系蓝丝带，抬起一只爪打招呼 | — |
| 琥珀 | [Hupo.png](../Assets/Art/Companions/Hupo.png) | 系着绿领巾低伏扑线球 | — |
| 榛子 | [Zhenzi.png](../Assets/Art/Companions/Zhenzi.png) | 邮差回头，护住信件 | — |
| 雪饼 | [Xuebing.png](../Assets/Art/Companions/Xuebing.png) | 戴睡帽，枕着红丝绒靠垫打盹 | — |

## 五只新增伙伴

品种造型参考 CFA 的[英国短毛猫](https://cfa.org/breed/british-shorthair/)、[布偶猫](https://cfa.org/breed/ragdoll/)、[孟加拉猫](https://cfa.org/breed/bengal/)、[阿比西尼亚猫](https://cfa.org/breed/abyssinian/)与[波斯猫](https://cfa.org/breed/persian/)资料。配色、服饰和动作是本项目的角色设计。

共用提示词如下。每张图按顺序传入列出的两张参考图，在共用段后换行接上对应角色的指令，开启透明背景。

```text
Use case: style-transfer. Please draw ONE original playable companion for the CatCard deck. These two clean transparent cutouts are the project's approved finished portraits. Use both for illustration style, the exact line and shading treatment, print texture, costuming quality and optical scale ONLY. Give this new cat its own face, clothing, unique action and body; do not copy any crown, facial markings, idle forward pose or costume from the two references.
Create a complete portrait with believable FELINE anatomy, just the expressive upper body from ears to front paws in an engaging action. Make the silhouette and expression immediately legible at the scale of a small playing card. A naturally proportioned head, in correct scale with the width of the shoulders and paws. The shoulders rise just under the cheeks. No long exposed neck, no bobblehead, no tiny torso, no humanoid arms or hands. Exactly two natural front paws and two ears. Use broad decisive dark espresso hand-inked contours, purposeful tapered tufts of layered gouache, clean graphic planes of opaque spot color, hints of vintage paper grain, warm highlights and a single small catchlight per open eye. It must look like the same illustrator as the two samples. No fine scratchy hair rendering, airbrushed gradients, 3-D, photorealism, flat modern mascot or exaggerated cartoon smile.
Genuine transparent PNG. Portrait canvas about 4:5, compact and centered with a thin safe margin on all four edges; every ear, paw, accessory and whisker inside the canvas. No scenery, text, symbols, humans, lettering, card borders, cast shadow, ground, floor, sticker rim, halo, additional cats or loose decorations. The entire illustration is one self-contained connected cutout. No body below front paws, no hind legs.
Character and pose:
```

### 蓝莓

[Lanmei.png](../Assets/Art/Companions/Lanmei.png)　参考图依次为 `K_Aoliao.png`、`J_Liaoli.png`。

```text
A blue British Shorthair dapper little timekeeper. Dense plush solid slate-blue fur with blue-grey and soft lavender-gray facets. Distinct British rounded face, round cheeks, compact short thick neck, widely spaced smallish rounded ears and very clear warm copper-orange eyes. A large sturdy rounded chest. Elegant, comically serious expression and a subtly raised eyebrow looking straight at us. Slight three-quarter turn to the LEFT side of the drawing. BOTH velvety blue forepaws crossed comfortably, one curled over the other along the bottom, like a relaxed cat waiting patiently, no visible human fingers. Wear a honey mustard tweed waistcoat over the front of the shoulders, a little turned white shirt collar and a fitted burgundy bowtie with just a few gold tartan threads under the chin. One small gold pocket watch and short draped chain clipped to the waistcoat on one side, plain gold case with a single glint and no numerals. Elegant economy of detail. No cape or hat.
```

### 云朵

[Yunduo.png](../Assets/Art/Companions/Yunduo.png)　参考图依次为 `Q_Nuomi.png`、`J_Liaoli.png`。

```text
A graceful seal-bicolor RAGDOLL cat, fluffy creamy white silky semi-longhair, chocolate-tipped rounded ears, rich seal areas over both eyes separated by a crisp broad white inverted V climbing between the eyes. Vivid sapphire blue eyes, small rose-pink nose and white muzzle. Noticeably full white ruff. Friendly gentle head tilt to the RIGHT. Distinct waving silhouette: on the LEFT of the drawing, lift ONE fluffy white forepaw in greeting to the height of her cheek, showing the underside to the viewer with four small rose pink toe beans and a central pad. The little bent foreleg grows naturally out of the shoulder. Its other white paw rests on the bottom edge. Head tipped curiously toward the resting side, ears relaxed, eyes looking at us. Outfit inspired by the sky: a blue cornflower silk short bolero with scalloped white lace edging and a loosely tied soft sky-blue ribbon with two fluttering ends across her chest. Pin a tiny white enamel cloud-shaped clasp with a single dangling tiny gold star drop at the knot. No crown or headwear. Simplify lace and fur at thumbnail size.
```

### 琥珀

[Hupo.png](../Assets/Art/Companions/Hupo.png)　参考图依次为 `J_Liaoli.png`、`K_Aoliao.png`。

```text
A playful agile brown rosetted domestic BENGAL cat in a LOW forward stalking crouch, front half only. Its shoulder on the viewer's right rises behind the cheek, and the cat turns toward the lower LEFT, eyes looking DOWN at a tight round vivid vermilion ball of yarn that one outstretched spotted forepaw has just pinned on the lower LEFT. The second forepaw tucked low near the chin. Yarn ball just a little bigger than the paw, with a single short curling tail of red thread near it. Fur is luminous warm honey gold with crisp, prominent two-tone dark chocolate outlined open rosettes over the visible shoulder, cheeks with dark horizontal spots and pronounced black eye-liner, pale ivory whisker pads, warm salmon brick nose, rounded medium ears and sharp clear yellow-green eyes. Short sleek fur, athletic lean shoulders, convincing adult domestic Bengal proportions. No tiger stripes. The outfit is a small jaunty emerald triangle kerchief fastened with one brass four-pointed star pin, and a slim warm russet utility harness with a brass ring over the opposite shoulder. No long coat, leave most of the neck, legs and shoulders free to see the rosettes, no hat. Make a lively diagonal action pose fitted in the portrait canvas, with the round yarn ball and paws forming the flat baseline, not the stock two-paws-together pose.
```

### 榛子

[Zhenzi.png](../Assets/Art/Companions/Zhenzi.png)　参考图依次为 `J_Liaoli.png`、`K_Aoliao.png`。

```text
A bright young adult ruddy Abyssinian cat as a vintage post messenger. Lithe golden-brown cinnamon and burnt sienna ticked shorthair with dark tips and darker spine, large wide-set alert cupped ears, fine wedge face with softly rounded contours, light buff muzzle, dark cheek line and black eyeliner around bright olive green almond eyes, elegant brick red nose. NO stripes across the body. A distinctive over-the-shoulder pose: the cat's shoulders face diagonally toward the RIGHT edge of the canvas while the slightly turned head looks back to the LEFT toward us as if someone just called. Neck is almost hidden against the raised shoulder. One forepaw is raised and rests gently OVER the flap of a small cognac leather courier satchel in front of the cat. A tiny ivory envelope closed with one scarlet wax seal (no letters or glyphs) peeks out, partially tucked into the satchel. Other paw visible resting low. Wear a snug peacock green tailored post vest with gold stitching and a jaunty small matching tilted post cap between the ears with a short dark visor, trimmed with a gold button; keep both ears fully visible. Include one natural brown strap running diagonally to the satchel. A compact bust, not a full-body anthropomorphic character.
```

### 雪饼

[Xuebing.png](../Assets/Art/Companions/Xuebing.png)　参考图依次为 `Q_Nuomi.png`、`K_Aoliao.png`。

```text
A snowy white Persian cat sleeping soundly with its cheek resting on ONE soft white paw and the second paw curled around the other side of a small plush oval pillow. Give this a charming asymmetric diagonal SLEEPING SILHOUETTE with her head leaning to the LEFT and cuddled down into her very large cloudlike long coat spilling around both paws. A distinctly Persian broad round head, very short natural rosy nose, short wide muzzle, small rounded ears well apart, full silky long fur in warm white, cream and soft lavender-grey shadows. BOTH eyes gently closed in little dark curved strokes, relaxed whiskers, tiny contented closed mouth, a peaceful expression. On the right of her head, resting between her ears and drooping to one side, a soft dusk-violet floppy sleeping cap with an ivory stripe on its folded band, sparse tiny gold embroidered star stitches and one round light golden tassel at its tip. Both ears visible at sides. She nestles into a single little oval plum velvet cushion with simple ochre gold piping at the bottom edge. No objects or dangling stars beyond her silhouette, no zzz or text anywhere. The pillow should be no larger than the width of the shoulders and is held in her paws, not a floor. Keep large bold simplified strokes like the original card paintings. One compact vertical cutout using the height of the nightcap for balanced proportions.
```

## 五套新动作与服饰

共用提示词如下。每张图按顺序传入列出的两张参考图，在共用段后换行接上对应角色的指令，开启透明背景。

```text
Use case: identity-preserve. Illustrate ONE additional action portrait of the exact same game cat as Image 1. This is an edit of that illustrated character's pose and outfit. Preserve the individual face, fur colors, pattern on the correct side, breed proportions, eye color and facial identity of Image 1. The second image is the approved CatCard court card style reference for the traditional matte gouache cutout illustration and strongly tapered ink contours only. Do NOT copy the second cat, colors or costume.
Keep the established style: visually crisp dark brown varied ink contour, a single small glint per open eye, bold shapes of layered opaque paint with pointed brush strokes, warm shadows and restrained vintage grain. Balanced feline anatomy from ear tips down to two front paws, an upper body portrait. Natural head size in relation to shoulders, very short visible neck, no giant head or tiny body. Exactly TWO natural feline forepaws, NO human hands or articulated fingers. A single legible gesture in one connected silhouette, visually expressive, legible as a small playing card icon. Keep every tip, both entire paws, clothing and all items fully inside the canvas with a little transparent margin all around. Genuine transparent alpha. Vertical compact 4:5 composition. No human body, no lower body or hind limbs, no other cat, no background, table, base shadow, frame, sticker outline, floating decorations, text, lettering, brands, numbers, anime sparkles, photorealism or 3D. No full playing-card frame.
Specific change:
```

### 饭团

[FantuanDetective.png](../Assets/Art/Companions/FantuanDetective.png)　参考图依次为 `Fantuan.png`、`K_Aoliao.png`。

```text
FANTUAN, the exact same orange mackerel-tabby-and-white cat wearing a little red cape with gold trim and small round gold collar bell. A curious little detective looking for a card. Turn his head toward the viewer with a slight intrigued tilt. One round white front paw is raised around the simple dark wooden handle of a single antique magnifying glass. Hold the small slender BRASS ring of the glass just over the eye on the LEFT of the picture as he peers through it intently; that eye should look just slightly larger, perfectly aligned, still golden amber with a black pupil. Keep BOTH amber eyes clearly visible. A tiny ivory glass glint inside the very edge, no opaque reflection. His other white forepaw reaches ahead at the lower right of the picture. A compact sturdy cat, healthy short neck with lifted shoulders. His original garnet red cape is now an elegant detective shoulder cape with a subtle darker red windowpane check, ochre edge stripe, and original brass bell at his white chest. A small panel of caramel tweed visible below cape. Cocoa brown expressive linework, white mittens, warm russet tabby stripes. No hat, no glasses on bridge of nose, no mustache, no book, no card, no letters. Make sure the single lens and grip are easy to read at small size. Preserve his appealing, very feline facial proportions.
```

### 乌梅

[WumeiMagician.png](../Assets/Art/Companions/WumeiMagician.png)　参考图依次为 `Wumei.png`、`J_Liaoli.png`。

```text
Reimagine WUMEI, this same midnight black cat with a sleek slim wedge face, bright GOLDEN eyes and alert large ears, as a tiny elegant card magician. Turn its face a little down and to the left of the canvas. A clever intrigued gaze falling toward a fan of exactly THREE small playing cards. One velvety black front paw is raised to its chest and rests naturally across the bottom of the cards, supporting them against its body. The other forepaw touches the lower tips of the fan. Show only the BACKS of the three cards, deep petrol-teal with simple thin ivory twin borders and a SINGLE clean small gold diamond ornament, no other graphics, markings or text. Cards are small and BELOW the chin so the face is unobstructed. The black cat wears a silk deep aubergine short stage jacket with lustrous plum lapels, thin gold piping and the original golden crescent moon fastening from Image 1, a small ivory cravat and a tiny jaunty tilted dark plum top hat with a violet band between the ears. Ears fully visible. High contrast highlights to keep its dark fur, dark paws and clothing separate. Keep upper body in the believable animal style of Image 1, no humanoid torso.
```

### 花卷

[HuajuanToy.png](../Assets/Art/Companions/HuajuanToy.png)　参考图依次为 `Huajuan.png`、`K_Aoliao.png`。

```text
HUAJUAN, the same calico with her black left ear and black patch on the viewer's left, orange right ear and orange cheek spots on the viewer's right, white center blaze, green eyes and pink nose. Adorable happy and contented expression, one open seafoam-green eye looking at us and the other eye winking shut. Give the cat a big cuddle gesture with two soft short white front paws CURLED AROUND a small handmade stuffed mint-green fish toy, held against its chest. Toy has a simple plump oval fish silhouette lying horizontally, a distinct teal tail and fins, one dark button eye with two little stitches, and one salmon-pink heart-shaped patch with ivory stitching. It is visibly a cloth cat toy, not a live animal. The cat's cheek leans affectionately toward the toy. Keep her coral scalloped pet collar with cream crochet trim and the same little blossom brooch on the viewer’s right. Add a small rose-pink checked maker's pinafore with ivory piping at the shoulders. Emphasize the contrast of mint fish, pink outfit and bright calico. Do not cover her bright muzzle or forehead. One connected portrait from ear tips down to the paws hugging the toy, no hat.
```

### 麦穗

[MaisuiField.png](../Assets/Art/Companions/MaisuiField.png)　参考图依次为 `Maisui.png`、`K_Aoliao.png`。

```text
MAISUI, the same athletic young Chinese Li Hua brown mackerel tabby with dark chocolate facial M and limb stripes, wheat colored muzzle and yellow-green eyes. A fresh harvest outfit, same moss green with gold wheat brooch as reference 1. Turn toward the LEFT EDGE of the canvas, one ear cocked, as this striped cat lifts one forepaw up beside its cheek to touch the outer edge of a jaunty warm woven STRAW SUN HAT and tip it in greeting. The second striped paw rests at the bottom of the portrait. Both ears poke through openings in the straw hat and stay clearly visible. The small-brimmed farmer's hat has a moss green band with two short golden wheat ears tucked diagonally into the band at one side. Chin level, friendly confident expression looking at the viewer from beneath hat brim; eyes fully visible. One small unbuttoned moss-green field jacket, muted flax shirt with two brass buttons and the original single wheat-sprig clasp at the throat. Keep straw texture as a few large angled golden graphic strokes, avoid intricate detail. Warm natural rustic personality. No other objects or items, no people, no scenery.
```

### 芝麻

[ZhimaSailor.png](../Assets/Art/Companions/ZhimaSailor.png)　参考图依次为 `Zhima.png`、`J_Liaoli.png`。

```text
ZHIMA, exactly the same cheerful little black-and-white cat with two black ears, a black patch ONLY around the eye on the viewer's RIGHT, a tiny black beauty spot on the viewer's left side of the pink nose, and clear pale-blue eyes. The tip of a little pink tongue peeks out as before. He has become a jaunty little sailor. An inviting and playful action pose: he peeks out OVER the upper front arc of a small plump classic vintage lifebuoy at the bottom of the portrait. Both of his soft white forepaws are loosely draped forward over the rim, one paw hanging lower than the other in a very relaxed asymmetric cat pose. His head is tilted quite noticeably toward the RIGHT edge of the canvas, looking up to the right. Short neck, head low, the two furry shoulders are lifted right under his ears. Keep his original sunny yellow neckerchief with a navy stripe and knot, wear a little navy sailor collar with two clean narrow cream stripes over the shoulders. The compact lifebuoy is ivory canvas with wide coral-red bands and a short section of twisted golden cord, seen at an angle and slightly foreshortened. It wraps close against his chest just under the scarf. Show a simple curved shape cupping the two paws with no big hole. Keep the whole bright cat much more prominent than this little prop. Entire connected silhouette, including paws and prop, within the canvas. No water, no legs, no extra paws, no hat, no boats, letters, flags or other marks.
```

## 先前的七张伙伴立绘

饭团、乌梅、花卷、麦穗、芝麻的初版造型现在用作备用立绘。米粒的歪头坐姿为主图，趴姿为备用图。两张都以提供的照片为形象依据，原始照片不放进项目。

### 饭团

[Fantuan.png](../Assets/Art/Companions/Fantuan.png)　J、K 成稿提供风格，桌边橘猫的上一稿提供花色与红项圈。

```text
Use case: style-transfer. Make ONE finished transparent CatCard portrait. Transfer the precise hand-drawn feline anatomy and screen-printed style of references 1 and 2 to the character shown in reference 3. Start from approved artworks #1 and #2 and draw a new ginger cat that belongs in this exact series.
References 1 (Siamese) and 2 (black-and-white cat with ribbon) are the two approved originals. Preserve their rendering, anatomical face and proportions, angular shadow planes, varied dark espresso ink outside lines, sharp groups of tapered fur, subtle matte paper grain and warm colors. The third image is an earlier mascot design named Fantuan, ONLY use its tangerine tabby coloring, white markings, red collar and golden bell. The old mascot's face is overly simplified. Completely REDRAW the face like a real young cat in the illustrated style of #1 and #2. It should look distinctly feline, with warm amber-brown eyes, dark oval pupils, small single white highlights, distinct dark eyelids, an expressive gaze up and to the viewer's LEFT, head at a subtle three-quarter angle toward the LEFT with a lifted little pink nose, realistic soft muzzle and closed natural cat mouth. NO cartoon smile, no W-shaped mouth, no dots or huge button eyes. The expression is gently hopeful as if waiting for a treat. Little white whiskers. Softly chubby cheeks but natural sized head and modest ears, like #1. Full ginger tabby fur with light apricot inner ears, caramel tapered tabby stripes, white chin and muzzle, fluffy warm-cream bib, two white front mittens. A short classic vermilion-red velvet shoulder cape with a thin gold edge and one round jingle bell at center on its red collar, kept simple. No headwear.
Exactly one compact bust from both ear tips to both complete front paws resting side by side on an implied ledge with no lower body. Normal cat anatomy: make the head narrower than the shoulders, with the chin at mid-height of the portrait, showing a generous white ruff, broad shoulders, forelegs, substantial white paws. Crisp triangular silhouette of #1. Small margin all around and no clipping. Vertical 4:5. Genuine alpha transparent PNG with no background, no backdrop, no frame, no base shadow, text, labels, suit symbols, number, logos, sticker outline, people or other objects. Avoid chibi and photorealism.
```

### 乌梅

[Wumei.png](../Assets/Art/Companions/Wumei.png)　J 和 K 成稿提供画风与半身构图。

```text
Use case: style-transfer. Create ONE game companion portrait for CatCard as a new companion variation of the supplied finished playing-card illustrations. These two reference cutouts are the art direction, scale, rendering and pose reference. Replace the subject and outfit with the new character described below. Make the new animal clearly a different individual; do not transfer the existing characters' face markings, bow or crown.
Make the art look like it was inked by exactly the same illustrator. Premium vintage children's book screen print, natural feline anatomy with an affectionate slightly oversized kitten head, painterly graphic planes of opaque spot color, warm dark espresso outer contour of varying weight, purposeful tapered fur tufts, hints of grain, a single clear catchlight per eye. Keep the details and gold trim bold and readable at thumbnail size. The animal is a compact vertical 4:5 bust icon, framed from the tips of BOTH ears down to BOTH forepaws resting side by side on the same invisible ledge at bottom. No lower body or tail. Head fills the upper 60%. Exactly one whole isolated cat on genuine transparent alpha, generous 5-7% clear margins around ears, whiskers, clothing and visible complete paws, nothing touches an edge. No ground shadow, border, magic effects, frame, floating decorations, backgrounds, numbers, text, typography, brands, suit symbols, human body, other subjects or props. No 3D, photorealism, super-deformed anime eyes or sticker outline.
Character design:
A young all-black shorthaired Bombay-like cat, a narrow wedge of a face with tall alert ears, sharp velvety midnight-black silhouette, subtle plum-charcoal facet highlights, graphite black nose, entirely black muzzle, chest and paws. Big luminous golden amber eyes with near-black pupils. Its gaze glances thoughtfully slightly upward to the viewer's left, head kept level in a restrained three-quarter turn. A few fine long pale whiskers. Its only accessory is a small cross-wrapped muted plum-purple velvet scarf across the chest fastened at the viewer's right by one plain little brushed-brass crescent brooch. A very slim warm gold piping follows the hem. Elegant, quiet, observant. No hat, no crown, no white markings.
```

### 花卷

[Huajuan.png](../Assets/Art/Companions/Huajuan.png)　J 和 K 成稿提供画风与半身构图。

```text
Use case: style-transfer. Create ONE game companion portrait for CatCard as a new companion variation of the supplied finished playing-card illustrations. These two reference cutouts are the art direction, scale, rendering and pose reference. Replace the subject and outfit with the new character described below. Make the new animal clearly a different individual; do not transfer the existing characters' face markings, bow or crown.
Make the art look like it was inked by exactly the same illustrator. Premium vintage children's book screen print, natural feline anatomy with an affectionate slightly oversized kitten head, painterly graphic planes of opaque spot color, warm dark espresso outer contour of varying weight, purposeful tapered fur tufts, hints of grain, a single clear catchlight per eye. Keep the details and gold trim bold and readable at thumbnail size. The animal is a compact vertical 4:5 bust icon, framed from the tips of BOTH ears down to BOTH forepaws resting side by side on the same invisible ledge at bottom. No lower body or tail. Head fills the upper 60%. Exactly one whole isolated cat on genuine transparent alpha, generous 5-7% clear margins around ears, whiskers, clothing and visible complete paws, nothing touches an edge. No ground shadow, border, magic effects, frame, floating decorations, backgrounds, numbers, text, typography, brands, suit symbols, human body, other subjects or props. No 3D, photorealism, super-deformed anime eyes or sticker outline.
Character design:
A plush, round-faced domestic calico kitten with a white ground coat, a rich dark ink patch covering the viewer's left ear and upper cheek, vivid toasted persimmon orange over the opposite ear and a separate orange spot on the rump of the cheek, white stripe down the middle of the face and round white chin. Compact rounded upright ears, sea-glass green eyes and a tiny pink nose. Cock her head to the viewer's right with a friendly inquisitive gaze straight at us. Short puffy milky fur frames the white chest and two rounded white paws. Small soft coral-pink pleated pet collar with pale ivory scallop trim and just one little enamel plum blossom clasp with a golden center at one side. Her two different ear colors and round cheeks must read clearly. No tiara or headwear.
```

### 麦穗

[Maisui.png](../Assets/Art/Companions/Maisui.png)　J 和 K 成稿提供画风与半身构图。

```text
Use case: style-transfer. Create ONE game companion portrait for CatCard as a new companion variation of the supplied finished playing-card illustrations. These two reference cutouts are the art direction, scale, rendering and pose reference. Replace the subject and outfit with the new character described below. Make the new animal clearly a different individual; do not transfer the existing characters' face markings, bow or crown.
Make the art look like it was inked by exactly the same illustrator. Premium vintage children's book screen print, natural feline anatomy with an affectionate slightly oversized kitten head, painterly graphic planes of opaque spot color, warm dark espresso outer contour of varying weight, purposeful tapered fur tufts, hints of grain, a single clear catchlight per eye. Keep the details and gold trim bold and readable at thumbnail size. The animal is a compact vertical 4:5 bust icon, framed from the tips of BOTH ears down to BOTH forepaws resting side by side on the same invisible ledge at bottom. No lower body or tail. Head fills the upper 60%. Exactly one whole isolated cat on genuine transparent alpha, generous 5-7% clear margins around ears, whiskers, clothing and visible complete paws, nothing touches an edge. No ground shadow, border, magic effects, frame, floating decorations, backgrounds, numbers, text, typography, brands, suit symbols, human body, other subjects or props. No 3D, photorealism, super-deformed anime eyes or sticker outline.
Character design:
A young, lively Chinese Li Hua brown mackerel tabby, lean athletic silhouette, balanced triangular ears with small russet tips, natural chocolate M-shaped forehead stripes and parallel dark cheek lines, a pale wheat-cream muzzle and chin, brick-pink nose and intelligent olive-green eyes. Strongly readable tawny-brown and charcoal striping on both front legs and paws. A slightly lifted chin and a lively focused gaze off to the viewer's right, slight three-quarter turn. Wear a short moss-green travelling cape with a very slim ochre-gold edge and a tiny bronze clasp formed like a single curved stalk of ripe wheat. One striped paw a little ahead of its neighbor, both resting completely on the same baseline. No loose stalk, no hat, no headwear.
```

### 芝麻

[Zhima.png](../Assets/Art/Companions/Zhima.png)　J 和 K 成稿提供画风与半身构图。

```text
Use case: style-transfer. Create ONE game companion portrait for CatCard as a new companion variation of the supplied finished playing-card illustrations. These two reference cutouts are the art direction, scale, rendering and pose reference. Replace the subject and outfit with the new character described below. Make the new animal clearly a different individual; do not transfer the existing characters' face markings, bow or crown.
Make the art look like it was inked by exactly the same illustrator. Premium vintage children's book screen print, natural feline anatomy with an affectionate slightly oversized kitten head, painterly graphic planes of opaque spot color, warm dark espresso outer contour of varying weight, purposeful tapered fur tufts, hints of grain, a single clear catchlight per eye. Keep the details and gold trim bold and readable at thumbnail size. The animal is a compact vertical 4:5 bust icon, framed from the tips of BOTH ears down to BOTH forepaws resting side by side on the same invisible ledge at bottom. No lower body or tail. Head fills the upper 60%. Exactly one whole isolated cat on genuine transparent alpha, generous 5-7% clear margins around ears, whiskers, clothing and visible complete paws, nothing touches an edge. No ground shadow, border, magic effects, frame, floating decorations, backgrounds, numbers, text, typography, brands, suit symbols, human body, other subjects or props. No 3D, photorealism, super-deformed anime eyes or sticker outline.
Character design:
A very white, cheeky, short-haired black-and-white cow-pattern kitten. It has a soft pear silhouette, small round-tipped BLACK ears spaced apart on a WHITE head, a single distinct black oval patch wrapping ONLY the viewer's right eye. The opposite eye has clean white fur all around it. A tiny round black sesame freckle alongside the pink nose on the opposite cheek. Arctic lagoon-blue wide eyes. The mouth is gently open showing just a hint of a tiny pink tongue, playful expression, facing us, chin slightly tucked. Chest predominantly white, two white front mittens, black spot on one elbow. Short sunny marigold-yellow sailor neckerchief with a folded triangle edged in narrow navy stripes. Distinctly white dominant, unlike the dark jack cat in the reference. No bell, no crown, no hat.
```

### 米粒 · 正面趴姿

[MiliRest.png](../Assets/Art/Companions/MiliRest.png)　猫咪合照提供体型，米粒近照提供花色，J 成稿提供风格，米粒上一稿保留青绿披肩与珍珠扣。

```text
Use case: identity-preserve. Carefully redraw one specific real silver-and-white short-haired cat, Mili, as a new illustrated CatCard portrait cutout in a compact natural pose. IMPORTANT: make the visible neck VERY SHORT by bringing the shoulders and cape up snugly under the cheeks, as in the first photo. It is a shorthaired cat at rest, not a long-necked cat. No upward gaze.
Reference 1 is the true proportion guide: the little pale SILVER TABBY WITH WHITE at the LEFT (ignore the Siamese in front). Reproduce her real anatomy, quiet curious expression, little mouth, white chin, short coat, correct head on a sturdy body. Reference 2 is the same real cat's face markings, olive-hazel irises, dark pupils and rose-pink triangular nose. Do not copy the close lens perspective of #2. Reference 3 (black and white cat with ribbon) is the finished CatCard illustration. It defines line quality, color planes, composition, compact seated pose, head-to-shoulders spacing and paw placement, but not breed or marking. Reference 4 is the previous Mili costume and artwork; keep ONLY her teal-and-gold cape, single creamy oval pearl and short silver tabby markings. Correct the pose of #4 entirely. That pose had far too long a neck and a lifted, narrow chin.
Natural and compact: a little silver-and-white domestic shorthair leaning forward with the chin tucked in, facing ALMOST STRAIGHT TOWARDS US, soft alert round olive hazel eyes with natural dark round pupils and one small catchlight looking at us. Soft full cheeks, small neat white muzzle, white blaze, silver grey crown with a few clearly separate grey forehead stripes as on the actual cat, subtle cheek bars, medium upright triangular ears with gently rounded tips and warm pink inner ears. Not a big chibi head. A broad visible body gently wider than the head; maximum face width around 75-78% of the shoulder span. Set her head directly on her shoulders. Bring the two rounded shoulder tops UP behind the cheeks, the top trim of the peacock teal cape sits DIRECTLY BELOW THE CHIN with just a sliver of white shadow under chin. The center gold-framed pearl sits HIGH between the shoulders. It is essential that there is NO long white area between chin and the collar. Place snowy short white chest BELOW the clasp, flanked by the dark teal gold-edged cape folds above well-formed silver forearms with two dainty white mittens at rest side by side on a common baseline. Natural middle-sized paws and balanced short fur, no shaggy mane or fluffy ruff.
Make it look painted by precisely the same illustrator as #3: bold warm espresso contours, clean tapered angular brush shapes and restrained vintage color planes with light matte print grain, luminous eyes, natural expression. No gradient airbrush, no flat mascot, no photorealism. Single complete cutout from both ear tips to both forepaws; portrait format approx 4:5, clear safety margin all sides. Full genuine transparency. No crop, no crown, no other cats, no background, body below paws, tail, props, people, letters, card border or cast shadow.
```

### 米粒 · 歪头坐姿

[Mili.png](../Assets/Art/Companions/Mili.png)　以正面趴姿为底稿，参考两张猫咪照片和 J 成稿，将下巴抬起到自然高度，眼睛平视。

```text
Use case: identity-preserve. Draw one new variant of image 1, the silver tabby Mili, as a transparent matching illustrated portrait. Keep the teal velvet cape with delicate gold edging, oval pearl brooch, pure white mittens resting next to each other at bottom, and the same clean vintage spot-color print in the style of the finished illustration #4. Change only the pose and fine anatomical proportions from image 1 to better match this individual young real shorthair in the two photographs.
Use the SILVER cat on the left of photo #2 as the body and head proportion reference, and the same cat in photo #3 as facial identity. Mili is a young, naturally built, compact yet lithe silver-tabby-and-white shorthair. A very distinctive short white muzzle and tiny rose pink nose, dark round lively pupils with a thin rim of hazel olive iris, a small glint in each, white blaze and little grey forehead bars, softly rounded cheeks, true medium-size lightly rounded erect silver ears with pink inside. She has a sweet interested expression as in photo 2. Turn her head just a little towards the LEFT EDGE OF THE CANVAS, still nearly frontal, making a soft curious 10-degree LEFT tilt. Level chin, gazing at us, at eye height. Show a SHORT white crescent of throat fur immediately under her chin about the height of ONE of her eyes, before the neckline of the cape. Comfortable natural feline pose. Shoulders sit high next to the lower jaw as in photo #2. A well-balanced small oval face, the width of cheeks is just over three quarters of the span of the shoulders. Neither overgrown head nor long neck. The additional white chest shows BELOW the clasp. Normal slim forelimbs with gently emphasized rounded white paws. Delicate and balanced little body the width of #4 beneath the cape. Do not make a stocky, heavy or very fat cat.
Match style reference #4 (black and white court portrait) exactly for bold ink contours, large clean flat layered tufts of opaque gouache, soft matte print surface, feline eyelids with single catchlights and elegant simplified details. No fuzzy shaded hair or forehead wrinkles. Single compact vertical bust cutout 4:5 with clear margin all sides including tips of ears, whiskers, both complete front paws and robe. True transparent PNG. No lower body, other cats, scenery, shadow, people, objects, letters, cards, sticker edge or frame. No crown. Avoid airbrush, 3D and photorealism.
```
