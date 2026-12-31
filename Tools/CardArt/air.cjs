// Export the hand-authored table atlases and screen-printed button skins.
const fs = require('node:fs')
const path = require('node:path')
const {Resvg} = require('@resvg/resvg-js')
const root = path.resolve(__dirname, '../..')

function print(folder, files) {
  const output = path.join(root, 'Assets/Art', folder)
  fs.mkdirSync(output, {recursive: true})
  for (const file of files) {
    const svg = fs.readFileSync(path.join(root, 'ArtSource', folder, file + '.svg'))
    const image = new Resvg(svg, {font: {loadSystemFonts: false}}).render()
    fs.writeFileSync(path.join(output, file + '.png'), image.asPng())
  }
}

print('Tables', ['Air', 'Tap', 'Skylight', 'TabbyArm'])
print('Interface', [
  'HandAction', 'HandSort', 'StockPanel', 'Tally', 'Rulebook', 'CardTag', 'PointTag',
  'RecordBook', 'PawKnob', 'ResultCard', 'ResultStamp', 'ResultCrown', 'ResultMenu'
])
