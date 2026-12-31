# 牌面与牌背印版

`Palette.json` 每行依次为资源前缀、黑桃、红桃、方块、梅花的 sRGB 油墨。行序就是存档中的编号 1 至 6。编号 0 保留原版，直接引用红桃 Q 和原始牌背。新增样式时把新行加到末尾，已有编号会继续指向原来的印版。

每份 SVG 按 360 × 510 设计。`paper` 只放底纸与边饰，`reverse` 放整幅牌背。用浏览器打开 SVG 可以直接查看牌背。两个 PNG 插画母版只供离线印刷，Unity 使用 `Assets/Art/Cards/Skins` 内的成品。

在仓库根目录运行 `node Tools/CardArt/skins.cjs` 可重新导出。依赖沿用 `Tools/CardArt` 的 npm 锁文件。新增资源需经 Unity 导入生成 .meta，再运行 `node Tools/CardArt/skins.cjs --bind`，将纹理引用和油墨同步到 `Deck.prefab`。修改色板也需要带 `--bind`。

每套导出一张 576 × 816 纸张、一张同尺寸牌背和一张 360 × 510 菜单样张。样张用原版红桃 Q 的角标、框架和糯米肖像合版。桌面与预览共用原始牌印，使用同一份着色器叠印纸张并替换花色油墨。人头牌保留中央肖像与动作，裁切边界对应 `Court.svg`。

Unity 导入时取邻近的二次幂尺寸，保留多级纹理并使用高质量压缩。原稿均为全幅不透明印刷，Alpha Source 选择 None。卡片网格与菜单的 RawImage 均按 12∶17 显示整张纹理，勿用导入后的像素尺寸改变显示比例。

## 插画母版

`Watercolour.png` 和 `Kraft.png` 为本项目用 ImageGen 原创生成的无字插画。各自的生成提示词如下。

### Watercolour

Original watercolor illustration for the back of a premium cat-themed playing card. Single tall full-bleed flat painting, portrait orientation, aspect ratio 12:17, front-on print registration, artwork touches all edges. A wonderfully expressive small calico kitten sleeping, its soft white body with chestnut orange and indigo spots curled up in one round continuous shape like a crescent among oversized soft blue hydrangea petals, head tilted to the right, closed curved eyes, small peach-colored ears, nose snug on front paws and striped tail encircling it. The kitten is a single large and recognizable focal shape spanning 70 percent of the width, centered vertically and horizontally, recognizable in a 90-pixel thumbnail. Delicate fern leaves and flower clusters painted up the left and down the right on diagonal opposite corners, framed by generous open light. Palette of pale mint, sea blue, lilac and very restrained apricot accents, charismatic Japanese picture book, translucent pigment blooms and granulation with a few crisp indigo pencil contour marks. Show the watercolor paper tooth, genuine hand-painted emotional detail, confident negative space, airy edges. No border lines or frame, no text, no ranks or pips, no signatures, no mockup, no outer background, no shadows outside, no lettering or numbers. The final output consists only of the rectangular full sheet of paper art.

### Kraft

A single original tall rectangular graphite and colored-pencil drawing on warm light brown kraft paper, printed illustration for the back of a playing card in a handmade cat-themed card game. Portrait aspect ratio 12:17. Orthographic scan across the entire artwork, directly front-on. One very charming and lively young striped tabby kitten stands on hind feet in profile with body arced, both forepaws reaching upward toward a tiny burnt vermilion paper airplane with an elegantly looping short flight trail. A very long ringed tail curls beneath the kitten and balances the composition. Kitten takes up 68 percent of the width and 74 percent of the height, centered in a generous empty margin untouched by its silhouette. Its nose is lifted in curiosity, two bright friendly wide eyes, soft rounded cheeks, expressive triangular ears, cream chin, white whiskers, white paws. A loose little red neckerchief echoes the airplane. Loose gestural dark cocoa-black and white chalk mark-making with expressive fine slanted hatching, caramel colored paper visible through pencil shading, cream highlights, lively sketchbook lines, masterful handmade character drawing with a clear high contrast silhouette seen from thumbnail size, natural charming anatomy. Dry-media children's book illustrator. No framing lines, no borders, no props beyond the one airplane, no mockup, no white edges, no shadows outside the page, no text or lettering or numbers, no signature, no digital 3d shading, no photorealism. Kraft paper fills the canvas all the way out to the edges.
