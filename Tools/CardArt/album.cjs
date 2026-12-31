// The collection's enamel pins and engraved details share one SVG plate.
// Only the exported PNGs are imported by Unity.
const fs = require('node:fs')
const path = require('node:path')
const { Resvg } = require('@resvg/resvg-js')
const root = path.resolve(__dirname, '../..')
const file = fs.readFileSync(path.join(root, 'ArtSource/Interface/Album.svg'), 'utf8')
const defs = file.match(/<defs>[\s\S]*?<\/defs>/)[0]
for (const [, name, w, h, box, content] of file.matchAll(/<svg id="(\w+)"[^>]* width="(\d+)" height="(\d+)" viewBox="([^"]*)">([\s\S]*?)<\/svg>/g)) {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"
    width="${2 * w}" height="${2 * h}" viewBox="${box}" stroke-linecap="round"
    stroke-linejoin="round">${defs}${content}</svg>`
  const png = new Resvg(svg).render().asPng()
  fs.writeFileSync(path.join(root, 'Assets/Art/Interface', name + '.png'), png)
}
