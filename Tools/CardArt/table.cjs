// Vector originals for the tabletop controls and the sleeping shop cat.
const fs = require('node:fs')
const path = require('node:path')
const { Resvg } = require('@resvg/resvg-js')
const out = path.resolve(__dirname, '../../Assets/Art/Interface')
fs.mkdirSync(out, { recursive: true })

function sprite(name, width, height, drawing, scale = 2) {
  const svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 '+width+' '+height+
    '" width="'+width*scale+'" height="'+height*scale+'" stroke-linecap="round" stroke-linejoin="round">'+drawing+'</svg>'
  const png = new Resvg(svg).render().asPng()
  fs.writeFileSync(path.join(out, name+'.png'), png)
}

function line(d, color, width, fill = 'none') {
  return '<path d="'+d+'" stroke="'+color+'" stroke-width="'+width+'" fill="'+fill+'"/>'
}
const icon = d => line(d, 'white', 3.6)
sprite('Pause', 48, 48, '<g fill="white"><rect x="12" y="9" width="8" height="30" rx="3.6"/><rect x="28" y="9" width="8" height="30" rx="3.6"/></g>')
sprite('Speaker', 48, 48, icon('M7 18H14L23 10V38L14 30H7ZM30 17C34 20 34 28 30 31M36 11C44 18 44 30 36 37'))
sprite('Mute', 48, 48, line('M6 5L42 43','#1f423b',7)+icon('M6 5L42 43'))
sprite('Close', 48, 48, icon('M12 12L36 36M12 36L36 12'))

// The same cut paper is used for the action pieces and partner cards.
const paper = 'M10 1 Q40 -.1 85 1 Q95 1 95 11 L95 84 Q96 95 85 95 L11 95 Q1 95 1 85 L1 11 Q1 1 10 1Z'
sprite('Stock',96,96, line(paper,'#c5bca6',1,'#fcfcfa')+
  line('M2 13Q1 2 11 2H85Q93 2 94 10','#fff',2)+line('M2 84Q2 94 11 94H85Q94 94 94 84','#e7e4dd',2.2))
sprite('Shade',96,96,'<defs><filter id="blur" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="5.2"/></filter></defs>'+
  '<rect x="12" y="12" width="72" height="72" rx="10" fill="white" filter="url(#blur)"/>')

// The cat curls over the logotype. Separate markings follow the back and tail.
const ink = '#4a3127', cream = '#fff2d3', fur = '#f4a044', stripe = '#c96832'
const shape = (d, c, width = 4.8) => line(d, ink, width, c)
const spot = (d,c) => line(d, c, 0, c)
const strokes = (d,c=ink,w=4) => line(d,c,w)
const cat =
  shape('M94 98 Q85 68 125 39 C164 9 222 7 259 33 C282 49 292 81 276 99 Q259 119 206 115 L129 114Z',fur)+
  spot('M144 31Q155 24 163 22Q172 28 171 45Q164 36 144 31M180 18L199 18Q208 29 202 46Q196 26 180 18M218 19Q235 22 243 28Q248 40 235 53Q238 33 218 19',stripe)+
  spot('M146 95Q172 67 216 86L260 106Q211 119 145 112Z',cream)+
  shape('M243 55C281 52 309 82 296 112Q288 130 244 127C201 124 180 122 176 143Q156 148 150 132Q148 108 180 101C216 91 235 109 259 98Q273 90 256 83',fur)+
  spot('M271 61Q282 66 285 71Q266 67 259 79Q256 68 271 61M294 87Q299 97 293 108Q290 91 274 88Q285 82 294 87M265 100Q266 111 276 123L259 125Q252 111 255 102M222 102Q236 102 239 102Q232 112 237 124L223 123Q215 114 222 102',stripe)+
  spot('M151 129Q160 107 182 105L196 123Q176 126 174 143Q151 147 151 129Z',cream)+
  strokes('M149 132Q148 111 180 101M175 143Q178 123 215 125M150 132Q154 148 175 143')+
  shape('M46 96C29 100 15 110 24 119Q29 125 64 118L94 114L141 118C176 130 184 105 158 97L123 88Z',cream)+
  shape('M44 58Q39 15 47 10Q53 6 86 32Q102 27 121 33Q150 5 155 11Q162 17 156 63Q171 104 127 113Q74 126 45 105Q26 88 44 58Z',fur)+
  spot('M51 47L51 22L72 39ZM134 40L151 22L148 50Z','#ea8a78')+
  spot('M43 83Q62 65 85 74Q102 81 114 76Q136 68 156 85Q151 114 103 113Q50 115 43 83Z',cream)+
  spot('M81 35L91 33L92 50M98 32L111 33L104 53M117 34L126 38L116 48M43 61L62 65L39 71M155 62L140 67L159 72',stripe)+
  strokes('M65 71Q74 79 82 71M118 71Q127 79 136 70M101 86Q93 94 88 87M101 86Q107 94 113 87',ink,4.3)+
  shape('M96 81Q100 79 106 81L101 86Z','#a55345',2.8)+
  strokes('M52 82L22 78M53 91L17 95M147 83L178 78M146 91L180 96',ink,3.2)+
  strokes('M35 109L33 119M46 111L43 119M151 109L151 117M161 110L162 117',ink,2.5)
sprite('Doze',318,155,cat,3)
