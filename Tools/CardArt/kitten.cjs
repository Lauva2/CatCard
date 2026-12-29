// Original cut-paper tabby for the left edge of the scratcher.
// Rectangles and pivots are in drawing units, Y down. Keep the gutters
// clear so adjacent parts stay separate in Unity's smaller mip levels.
const path = require('node:path')
const fs = require('node:fs')
const { p, e, at, group, ink, paper, white, fur, acc, star, exportPng } = require('./ink.cjs')
const ginger = fur[0], amber = acc[0], crust = '#dc7839'
const line = (d,w=3,c=ink) => p(d,'none',c,w)
const both = art => art + group(art,'scale(-1 1)')
const stripe = '#d67c36', light = '#ffd487', milk = '#fff7e4'
const defs = `<defs>
  <linearGradient id="coat" x2="0%" y2="100%">
    <stop stop-color="#ffbd59"/><stop offset=".66" stop-color="${ginger}"/><stop offset="1" stop-color="#ed9044"/>
  </linearGradient>
  <linearGradient id="cream" x2="10%" y2="100%">
    <stop stop-color="#fffbed"/><stop offset=".76" stop-color="${white}"/><stop offset="1" stop-color="#f3d6a6"/>
  </linearGradient>
</defs>`
const coat='url(#coat)', cream='url(#cream)'

// A soft triangular ear. The root tucks under the head and turns independently.
const ear = p('M-29 1 Q-19 -18 6 -38 C12 -43 19 -46 23 -40 C30 -31 31 2 25 21 L-17 26Z',coat,ink,4.1)
  + line('M-16 -13 Q7 -37 16 -39',3.2,light)
  + p('M-14 -1 Q2 -23 15 -30 Q20 -31 21 -27 Q25 -11 21 8Z','#e88266')
  + p('M-5 -5 Q9 -18 16 -20 Q22 -19 21 6Z','#fda78e')
  + p('M0 1 L3 -8 Q10 -2 10 0 L16 -6 Q17 -2 15 7Z',white)

const cheeks = e(54,16,13.3,7.6,'#fc9982')
  + line('M47 17l3 -4M54 18l3 -4M61 17l2 -3',1.65,'#e87965')
  + p('M73 -12 Q49 -7 57 -4 Q62 -2 76 -4 M77 1 Q50 3 61 7 L78 9',stripe)
  + line('M65 13 Q79 10 92 6 M68 22 Q84 22 95 25 M64 30 Q80 34 87 40',2.5)
const contour='M-69 -20 C-58 -44 -33 -55 -4 -55 Q50 -57 69 -22 C76 -12 75 -6 78 0 L83 4 L79 9 Q81 30 58 44 C43 54 24 58 0 58 C-37 58 -72 48 -79 22 L-78 12 L-83 8 L-78 3 Q-78 -8 -69 -20Z'
const head = p(contour,coat)
  + line('M-71 -15 C-66 -27 -59 -38 -44 -44 M-32 -48 Q-12 -55 11 -52 M40 -45 Q56 -40 64 -25',3.5,light)
  + p('M-29 -49Q-27 -40 -18 -34 Q-13 -32 -17 -52Z M-10 -54 Q-8 -27 0 -30 Q5 -32 9 -54Z M17 -53 Q13 -32 18 -34 Q26 -39 29 -50Z',stripe)
  + p('M-76 24 C-68 14 -61 19 -50 20 C-26 23 -21 10 -9 9 Q-2 7 9 9 C21 10 28 23 50 20 Q68 16 76 24 C66 46 42 57 0 57 Q-57 55 -76 24Z',cream)
  + line('M-29 -52 Q-1 -59 29 -52 M70 -20 Q75 -12 78 0 L82 4 L79 9 Q81 30 58 44 C43 54 24 58 0 58 C-37 58 -72 48 -79 22 L-78 12 L-82 8 L-78 3 Q-78 -8 -69 -20',4.2)
  + both(cheeks)
const eye = e(0,0,7.7,9.65,'#392829') + e(0,3,6,5.1,'#503336') + e(-2.2,-3.6,2.55,2.75,paper)
const joy = line('M-10 3 Q0 -9 10 3',4.5)
const asleep = line('M-9 -2 Q0 5 9 -2',3.7)
const nose = p('M-5 -1 Q0 -3 5 -1 Q6 1 0 4 Q-6 1 -5 -1Z','#b76250',ink,1.9)
const smile = line('M-11 7 Q-5 11 0 4 Q4 11 11 7',3.2) + nose
const meow = p('M-8 6 C-5 23 6 23 8 6 L0 4Z','#823f39',ink,2.25) + p('M-4 14 Q0 9 5 14 Q1 21 -4 14Z','#ff9983') + smile
const snooze = line('M-8 6 Q-4 8 0 4 Q4 8 8 6',2.7) + nose

// The body is complete even when the editor camera shows the far edge.
const body = p('M-101 9 Q-103 -19 -77 -35 C-49 -53 -15 -52 5 -47 C50 -49 98 -27 98 8 Q100 41 73 46 Q26 53 -50 46 C-88 46 -103 34 -101 9Z',coat,ink,4.4)
  + p('M-77 -32 Q-68 -14 -53 -9 Q-49 -8 -57 -42Z M-47 -45 Q-35 -15 -27 -18 Q-24 -22 -31 -47Z M-18 -47 Q-10 -23 -4 -26 L-3 -45Z',stripe)
  + p('M-98 14 Q-83 39 -37 34 Q5 25 44 38 L85 38 Q75 52 -48 44 Q-91 45 -98 14Z',crust)
  + p('M12 36 Q3 6 40 -5 L84 -2 Q99 26 80 43 Q53 54 12 43Z',cream)
  + p('M4 -12 Q34 22 90 9 L88 19 Q34 34 4 -2Z','#d34e3e',ink,3.5)
  + line('M21 5 Q29 10 39 11',2.7,'#ff9574')
  + p('M-92 5 Q-76 -8 -48 6 C-42 10 -31 15 -17 15 Q-2 16 2 30 Q5 49 -25 50 L-76 46 Q-110 42 -92 5Z',ginger,ink,3.8)
  + p('M-30 16 C-21 18 -4 14 0 30 Q3 49 -31 47 Q-40 34 -30 16Z',cream)
  + line('M-10 45 Q-12 41 -11 37M-20 47 L-21 40',2.6)
const bell = p('M-3 2 Q-7 -6 0 -6 Q6 -6 3 2', '#ffce61',ink,2.7)
  + e(0,10,10.9,10.4,'#ffcc59',ink,2.85) + p('M-8 14 Q0 17 9 11Q5 24 -8 14Z','#ed9335')
  + line('M-9 8 Q-2 6 10 8',1.9,amber) + e(-1,13,2.5,2.2,ink) + line('M-1 14L-1 19',2.2) + e(-4,4.6,2.6,1.5,paper)
const paw = p('M-24 -2 C-24 -28 14 -26 23 -8 Q33 10 20 16 C13 21 -5 21 -14 17 Q-27 12 -24 -2Z',cream,ink,4)
  + line('M-8 17 Q-11 12 -8 8M6 19 Q2 14 5 10',2.7)
  + line('M-17 -5 Q-15 -12 -9 -13',3.6,'#ffffff')
// Curl the elbow back beneath the cheek when the little paw comes up.
const beans = p('M-46 30 Q-24 26 -17 7 L17 8 Q28 34 -5 37 Q-35 43 -46 30Z',ginger,ink,4)
  + p('M-13 15 Q-32 35 -43 30 Q-40 36 -16 36 Q-4 36 5 27L1 14Z',cream)
  + p('M-16 25 Q-11 16 -23 4 C-34 -6 -29 -18 -19 -19 Q-18 -31 -6 -29 Q2 -40 13 -30 Q22 -31 23 -21 Q35 -17 28 -1 C24 6 19 10 20 21 Q9 31 -12 24Z',cream) + line('M-19 9 Q-36 -5 -27 -15 Q-24 -19 -19 -19 Q-18 -31 -6 -29 Q2 -40 13 -30 Q22 -31 23 -21 Q35 -17 28 -1 Q20 8 20 22',4.2)
  + p('M-14 7 Q-15 3 -10 0 Q2 -14 10 0 C24 10 10 14 6 12 Q2 10 -6 13 Q-13 14 -14 7Z','#f28d7e')
  + e(-19,-9,4.5,5.8,'#f59588')+e(-8,-18,5,6.75,'#f59588')+e(6,-21,5.2,7.1,'#f59588')+e(19,-12,4.9,6,'#f59588')
// A palm seen edge-on for two beats while it turns towards the player.
const curl = p('M-31 4 Q-26 -9 -8 -14 C7 -20 19 -17 23 -8 Q31 3 21 11 C12 18 -23 21 -31 4Z',cream,ink,3.8)
  + p('M-25 7 Q-15 11 -3 11 L-5 16 Q-17 16 -25 7Z',ginger)
  + line('M1 3 Q-3 -4 3 -7 M12 1 Q9 -5 14 -8',2.6)
  + e(18,5,4.3,3.3,'#f59588') + e(8,8,4,3.9,'#f59588')
const heart = p('M0 15 Q-23 0 -14 -11 Q-7 -18 0 -8 Q10 -19 15 -10 Q21 -2 0 15Z','#f57866',white,2.75)
  + e(-8,-7,2.7,2.2,'#ffdaca')

const parts = [
  ['Head',0,0,200,140,100,70,head], ['Body',0,140,220,125,110,65,body],
  ['Ear',200,0,80,85,40,52,ear], ['Paw',220,85,75,60,37.5,30,paw],
  ['Beans',220,145,100,85,58,40,beans], ['Bell',220,230,45,45,22.5,13,bell],
  ['Eye',280,0,40,35,20,17.5,eye], ['Joy',280,35,40,25,20,12.5,joy],
  ['Asleep',280,60,40,25,20,12.5,asleep], ['Smile',0,265,50,45,25,15,smile],
  ['Meow',50,265,50,45,25,15,meow], ['Doze',100,265,50,45,25,15,snooze],
  ['Curl',200,275,80,45,42,22.5,curl],
  ['Heart',155,265,45,45,22.5,22.5,heart], ['Glint',270,230,45,45,22.5,22.5,star(0,0,16,'#ffe398')]
]
if (require.main === module) {
  const out=path.resolve(__dirname,'../../Assets/Art/Tables')
  fs.mkdirSync(out,{recursive:true})
  exportPng(path.join(out,'Kitten.png'),320,320,defs+parts.map(([,x,y,,,cx,cy,art])=>at(art,x+cx,y+cy)).join(''),3.2)
}
module.exports={defs,parts}
