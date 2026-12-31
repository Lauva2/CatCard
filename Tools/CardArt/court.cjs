// Prepress only. Use the existing transparent portraits, not a second drawing
// of each cat. All pieces use the registration of the original 576 × 816 face.
const path = require('node:path')
const {source, art, suits, at, wrap, save, portrait, courtPanel} = require('./deck.cjs')
const print = (name, svg, width) => save(path.join(art, name + '.png'), svg, width)
const cats = ['J', 'Q', 'K']
const parts = source('CourtParts').match(/<defs>([\s\S]+)<\/defs>/)[1]
const w = 416, h = 512
const use = id => '<use xmlns:xlink="http://www.w3.org/1999/xlink" xlink:href="#' + id + '"/>'
const cut = id => '<g clip-path="url(#' + id + ')">' + use(id[0]) + '</g>'
const layers = {
  J: [cut('J-head'), cut('J-left'), cut('J-right'), cut('J-ribbon')],
  Q: [cut('Q-ruff'), use('Q-half'), use('Q-blink'), use('Q-brow')],
  K: [cut('K-head') + use('K-eyes'), cut('K-pupils'), cut('K-collar'), '']
}

function sheet(cards, columns, portraits) {
  const tile = '<clipPath id="tile"><rect width="' + w + '" height="' + h + '"/></clipPath>'
  const art = portraits.map(r => '<g id="' + r + '">' + at(portrait(r), 0, 0, 1.6) + '</g>').join('')
  const cells = cards.map((item, i) =>
    at('<g clip-path="url(#tile)">' + at(item, -80, -112) + '</g>', w*(i%columns), h*Math.floor(i/columns)))
  return wrap(w*columns, h*cards.length/columns, '<defs>' + parts + tile + art + '</defs>' + cells.join(''))
}

for (const r of cats) print('Portraits/' + r + '_Parts', sheet(layers[r], 2, [r]), 2*w)
// Q's eyes and ruff move over the intact print. Only J and K expose the background.
const plates = suits.flatMap(suit => ['J','K'].map(r =>
  at(courtPanel(suit, r), 0, 0, 1.6) + use(r + '-neck')))
print('Portraits/Plates', sheet(plates, 2, []), 2*w)
print('Slot', source('Slot'), 360)
