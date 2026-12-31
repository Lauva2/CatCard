// Offline press. The two full-size sides and a small UI proof share one paper master.
const fs = require('node:fs')
const path = require('node:path')
const {source, art, wrap, save, portrait, courtPanel} = require('./deck.cjs')
const plates = require('../../ArtSource/Cards/Skins/Palette.json')
const hearts = require('./suits.json').hearts.ink
const folder = path.resolve(__dirname, '../../ArtSource/Cards/Skins')
const output = path.join(art, 'Skins')
const use = name => '<use href="#' + name + '"/>'
const queen = courtPanel('Hearts', 'Q').replace(/^<rect[^>]+>/, '')
const split = queen.indexOf('<g id="frame"')
if (split < 0) throw Error('Missing court frame')

for (const [style, , red] of plates) {
  const defs = source('Skins/' + style).match(/<defs>[\s\S]*<\/defs>/)[0]
    .replace(/href="(\w+\.png)"/g, (_, name) =>
      'href="data:image/png;base64,' + fs.readFileSync(path.join(folder, name)).toString('base64') + '"')
  const layer = (name, svg, width) => save(path.join(output, style + name + '.png'), wrap(360, 510, defs + svg), width)
  layer('Back', use('reverse'), 576)
  layer('Paper', use('paper'), 576)
  const indices = queen.slice(0, split).replaceAll(hearts, red)
  layer('Sample', use('paper') + indices + queen.slice(split) + portrait('Q'), 360)
}

// The gallery is already addressable. Bind the prints there, without a
// second atlas, material variants or individual runtime texture requests.
if (process.argv.includes('--bind')) {
  const texture = name => {
    if (!name) return '{fileID: 0}'
    const meta = fs.readFileSync(path.join(art, name + '.png.meta'), 'utf8')
    const guid = meta.match(/^guid: ([a-f0-9]{32})$/m)[1]
    return '{fileID: 2800000, guid: ' + guid + ', type: 3}'
  }
  const deck = path.join(art, '../../Prefabs/Cards/Deck.prefab')
  const prefab = fs.readFileSync(deck, 'utf8')
  const start = prefab.indexOf('\n  skins:') + 1 || prefab.indexOf('\n  linen:') + 1
  const end = prefab.indexOf('\n  linen:') + 1
  if (start <= 0 || end < start) throw Error('Cannot find deck print bindings')
  const data = ['  skins:']
  for (const [style, ...inks] of [[''], ...plates]) {
    const base = style && 'Skins/' + style
    data.push('  - sample: ' + texture(style ? base + 'Sample' : 'Faces/Hearts/12_Q'),
      '    back: ' + texture(style ? base + 'Back' : 'Back'),
      '    paper: ' + texture(style && base + 'Paper'),
      '    inks:' + (style ? '' : ' []'))
    for (const ink of inks) {
      const [r, g, b] = ink.match(/\w\w/g).map(n => Number((parseInt(n, 16) / 255).toFixed(7)))
      data.push('    - {r: ' + r + ', g: ' + g + ', b: ' + b + ', a: 1}')
    }
  }
  fs.writeFileSync(deck, prefab.slice(0, start) + data.join('\n') + '\n' + prefab.slice(end))
}
