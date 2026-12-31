// Offline print export only. Unity loads the PNGs bound to the prefab materials.
const fs = require('node:fs')
const path = require('node:path')
const { Resvg } = require('@resvg/resvg-js')
const palette = require('./suits.json')
const root = path.resolve(__dirname, '../..')
const source = name => fs.readFileSync(path.join(root, 'ArtSource/Cards', name + '.svg'), 'utf8')
const art = path.join(root, 'Assets/Art/Cards')
const prints = path.join(root, 'Builds')
const suits = ['Spades', 'Hearts', 'Diamonds', 'Clubs']
const ranks = ['A', '2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K']
const paper = '#fffdf3'
const paths = source('Ranks')
const symbols = source('Suits')
const frame = source('Court').match(/<g id="frame"[\s\S]*<\/g>/)[0]
const label = i => String(i + 1).padStart(2, '0') + '_' + ranks[i]
const at = (item, x, y, scale = 1, angle = 0) =>
  '<g transform="translate(' + x + ' ' + y + ') rotate(' + angle + ') scale(' + scale + ')">' + item + '</g>'
const both = item => item + at(item, 360, 510, 1, 180)
const wrap = (w, h, body) => '<svg xmlns="http://www.w3.org/2000/svg" width="' + w +
  '" height="' + h + '" viewBox="0 0 ' + w + ' ' + h + '">' + body + '</svg>'
function save(dst, svg, width) {
  fs.mkdirSync(path.dirname(dst), {recursive: true})
  const img = new Resvg(svg, {font: {loadSystemFonts: false}, fitTo: {mode: 'width', value: width}}).render()
  fs.writeFileSync(dst, img.asPng())
}
function cut(svg, id) {
  const node = svg.split('id="' + id + '"')[1]
  if (!node) throw Error('Missing artwork for ' + id)
  return node.match(/ d="([^"]+)"/)[1]
}
const rank = (i, ink) => '<path fill-rule="evenodd" fill="' + ink + '" d="' + cut(paths, 'rank-' + ranks[i]) + '"/>'
const two = [[180, 81], [180, 429]]
const corners = [[124, 81], [236, 81], [124, 429], [236, 429]]
const six = [...corners, [124, 255], [236, 255]]
const sides = [...corners, [124, 197], [236, 197], [124, 313], [236, 313]]
const middle = [180, 255]
const layouts = {
  2: two, 3: [...two, middle], 4: corners, 5: [...corners, middle],
  6: six, 7: [...six, [180, 168]], 8: [...six, [180, 168], [180, 342]],
  9: [...sides, middle], 10: [...sides, [180, 139], [180, 371]]
}

// The transparent portrait masters are kept independent of ink, frame and indices.
const portraits = {
  J: {file: 'J_Liaoli.png', x: 182, y: 85, height: 330},
  Q: {file: 'Q_Nuomi.png', x: 180, y: 100, height: 310},
  K: {file: 'K_Aoliao.png', x: 180, y: 86, height: 328}
}
function png(data, x, y, w, h) {
  return '<image xmlns:xlink="http://www.w3.org/1999/xlink" x="' + x + '" y="' + y +
    '" width="' + w + '" height="' + h + '" xlink:href="data:image/png;base64,' + data.toString('base64') + '"/>'
}
function portrait(r) {
  const {file, x, y, height} = portraits[r]
  const data = fs.readFileSync(path.join(art, 'Portraits', file))
  const width = height * data.readUInt32BE(16) / data.readUInt32BE(20)
  return png(data, x - width / 2, y, width, height)
}

// Fixed-size miniatures keep every rank readable when all 52 slots are shown.
const stock = []
function courtPanel(suit, r) {
  const {ink, background} = palette[suit.toLowerCase()]
  const pip = '<path fill-rule="evenodd" fill="' + ink + '" d="' +
    cut(symbols, suit) + cut(symbols, suit + '-cat') + '"/>'
  const indices = both(at(rank(ranks.indexOf(r), ink), 12, 18) + at(pip, 42, r === 'Q' ? 136 : 131, .53))
  return '<rect width="360" height="510" fill="' + paper + '"/>' + indices +
    frame.replaceAll('currentColor', background) + both(at(pip.replace(ink, paper), 180, 72, .4))
}

// Allow the motion plates to use exactly the same frame and source coordinates.
if (require.main !== module) {
  module.exports = {source, art, suits, at, wrap, save, portrait, courtPanel}
  return
}

function printSuit(suit) {
  const {ink} = palette[suit.toLowerCase()]
  // Cut the expression through the ink. The same negative space works
  // on an ivory face, a transparent icon and the reversed court print.
  const outline = cut(symbols, suit)
  const shape = d => '<path fill-rule="evenodd" fill="' + ink + '" d="' + d + '"/>'
  const pip = shape(outline + cut(symbols, suit + '-cat'))
  const detail = symbols.split('id="' + suit + '-detail"')[1].split('</g>')[0]
  const ace = shape(outline) + '<g' + detail.replace('transform="translate(0 110)"', '')
    .replaceAll('currentColor', ink) + '</g>'
  for (const [folder, shape] of [['Suits', pip], ['Aces', ace]]) {
    save(path.join(art, folder, suit + '.png'), wrap(108, 108, at(shape, 54, 54)), 432)
  }
  return ranks.map((r, i) => {
    const x = i === 9 ? 44 : 42
    const mark = rank(i, ink)
    const small = '<rect x="3" y="3" width="122" height="82" rx="12" fill="' + paper + '"/>' +
      at(mark, 17, 16, .63) + at(pip, 89, 44, .49)
    stock.push(at(small, i * 128, suits.indexOf(suit) * 88))
    const corners = both(at(mark, x - 30, 18) + at(pip, x, i === 11 ? 136 : 131, .53))
    let center
    if (i === 0) center = at(ace, 180, 255, 1.95)
    else if (i < 10) {
      const slots = layouts[i + 1]
      if (slots.length !== i + 1) throw Error('Pip count for ' + r)
      center = slots.map(([x, y]) => at(pip, x, y, i < 3 ? .9 : .71, y > 255 ? 180 : 0)).join('')
    }
    const body = i < 10 ? '<rect width="360" height="510" fill="' + paper + '"/>' + corners + center :
      courtPanel(suit, r) + portrait(r)
    const dst = path.join(art, 'Faces', suit, label(i) + '.png')
    save(dst, wrap(360, 510, body), 576)
    return png(fs.readFileSync(dst), 0, 0, 360, 510)
  })
}
for (let i = 0; i < ranks.length; i++) {
  save(path.join(art, 'Ranks', label(i) + '.png'), wrap(78, 100, at(rank(i, '#ffffff'), 9, 5)), 312)
}
save(path.join(art, 'Back.png'), source('Back'), 576)
const all = suits.map(printSuit)
save(path.join(art, '../Interface/StockFaces.png'), wrap(1664, 352, stock.join('')), 1664)
function proof(rows, name, width) {
  const w = 360 + 20, h = 510 + 20
  const output = rows.map((row, y) => row.map((card, x) =>
    at('<g clip-path="url(#trim)">' + card + '</g>', 20 + x * w, 20 + y * h)).join('')).join('')
  const bg = '<rect width="100%" height="100%" fill="#193d3e"/>'
  const clip = '<defs><clipPath id="trim"><rect width="360" height="510" rx="29"/></clipPath></defs>'
  save(path.join(prints, name + '.png'), wrap(w * rows[0].length + 20, h * rows.length + 20, clip + bg + output), width)
}
proof(all, 'Deck', 2976)
fs.copyFileSync(path.join(prints, 'Deck.png'), path.join(art, 'Faces.png'))
proof(all.map(row => row.slice(1, 10)), 'Numbers', 2752)
const examples = Array.from({length: 9}, (_, i) => all[i % 4][i + 1])
proof([examples.slice(0, 3), examples.slice(3, 6), examples.slice(6)], 'NumberCards', 1160)
proof([[all[0][1], all[1][4], all[2][6], all[3][9]]], 'Suits', 1232)
proof([10, 11, 12].map(i => all.map(row => row[i])), 'Court', 1540)
proof([[all[0][10], all[1][11], all[3][12]]], 'JQK', 1160)
