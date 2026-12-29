// Optional offline artwork generator. Unity reads the exported PNG files directly.
const fs=require("node:fs")
const path=require("node:path")
const palette=require("./suits.json")
const {Resvg}=require('@resvg/resvg-js')
const base=path.resolve(__dirname,'../../Assets/Art') + path.sep
for(const d of ['Cards','Interface'])fs.mkdirSync(base+d,{recursive:true})
const p=(d,f='none',s='none',w=0)=>'<path d="'+d+'" fill="'+f+'" stroke="'+s+'" stroke-width="'+w+'"/>'
const e=(x,y,a,b,f,s='none',w=0)=>'<ellipse cx="'+x+'" cy="'+y+'" rx="'+a+'" ry="'+b+'" fill="'+f+'" stroke="'+s+'" stroke-width="'+w+'"/>'
const rect=(x,y,w,h,r,f,s='none',n=0)=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="'+r+'" fill="'+f+'" stroke="'+s+'" stroke-width="'+n+'"/>'
const group=(s,t,opacity=1)=>'<g transform="'+t+'" opacity="'+opacity+'">'+s+'</g>'
const at=(s,x,y,scale=1,rot=0)=>group(s,'translate('+x+' '+y+') rotate('+rot+') scale('+scale+')')
const loop=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('')
const ink='#3c2c2c',paper='#fffbec',gold='#e4ae58'
const star=(x,y,size,f=gold)=>at(p('M0 -1 Q.08 -.12 .76 0 Q.1 .1 0 1 Q-.1 .1 -.76 0 Q-.1 -.12 0 -1Z',f),x,y,size)
const white='#fff5df'
function exportPng(file,w,h,src,z=1){
 const svg='<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 '+w+' '+h+'" width="'+w*z+'" height="'+h*z+'" stroke-linejoin="round" stroke-linecap="round">'+src+'</svg>'
 const img=new Resvg(svg,{font:{loadSystemFonts:false}}).render()
 fs.writeFileSync(file,img.asPng())
}
// The atlas index follows CatCard.RummyRules.Suit.
const ordered = [palette.spades, palette.hearts, palette.diamonds, palette.clubs]
const suits = ordered.map(suit => suit.ink)
const bg = ordered.map(suit => suit.background)
const fur=['#f3a749','#e2b79a','#535565','#e79048','#ece0cb']
const acc=['#c87a3a','#8d5748','#343649','#ad5830','#b69b88']
function paw(color,edge='none',w=0){
 return p('M-30 10 Q-5 -28 18 -4 C27 7 45 16 36 29 C29 39 13 34 4 32 C-8 28 -19 41 -31 33 Q-43 25 -30 10Z',color,edge,w)+[-1,1].map(d=>e(15*d,-27,10,14,color,edge,w)+e(36*d,-10,9,12,color,edge,w)).join('')
}
function mini(s){
 const c=suits[s]
 if(s===0)return p('M0 -48C-12 -30 -44 -15 -44 8C-44 31 -18 39 -6 19L-8 29L-18 43H18L8 29L6 19C18 39 44 31 44 8C44 -15 12 -30 0 -48Z',c)+p('M-25 0Q-8 -19 12 -5L23 -11L21 -1L23 9L12 4Q-9 17 -25 0Z',paper)+e(-14,-2,2.7,2.7,c)
 if(s===1)return p('M0 45C-11 32 -45 11 -45 -16C-45 -44 -12 -51 0 -27C12 -51 45 -44 45 -16C45 11 11 32 0 45Z',c)+stripe('M-29 -23Q-2 -20 14 10M-14 -27Q7 -18 21 1M-10 13Q-7 4 4 -4M-2 21L10 6',paper,4)
 if(s===2)return p('M0 -49L40 0L0 49L-40 0Z',c)+stripe('M-24 -3L0 10L24 -3M0 10V30M-10 -17L12 3',paper,4.5)
 return p('M-13 -10C-38 -55 38 -55 13 -10C51 -23 58 36 17 28Q9 25 6 17Q5 30 18 44H-18Q-5 30 -6 17Q-9 25 -17 28C-58 36 -51 -23 -13 -10Z',c)+at(paw(paper),0,1,.43)
}
const digits=['','M-15 -24L3 -34V33 M-15 33H20','M-19 -17C-19 -40 21 -41 20 -19C21 0 -18 14 -20 32H21','M-18 -24C0 -46 35 -24 5 -3C33 3 21 41 -7 33Q-18 31 -21 25','M14 34V-33H9L-23 12H24','M19 -33H-15L-17 -3C23 -18 34 27 6 34Q-10 39 -21 25','M15 -29C-9 -49 -30 4 -16 24C0 47 30 27 19 6Q10 -12 -18 4','M-22 -32H22Q0 2 -7 33','M0 0C-33 -16 -20 -35 0 -35C25 -35 25 -10 0 0C-32 12 -23 34 0 34C28 34 28 10 0 0Z','M-15 29C9 49 30 -4 16 -24C0 -47 -30 -27 -19 -6Q-10 12 18 -4']
function corner(s,n){
 return at(p(digits[n],'none',suits[s],13.8),49,65,1.06)+at(mini(s),49,135,.5)
}
const stripe=(d,c,w)=>p(d,'none',c,w)
function face(s,n=1,variant=0){
 const c=fur[s],a=acc[s],dark=s===2,f=s===1?white:c
 const eyes=(variant===0&&[4,8].includes(n))||variant===2
 let cat=p('M-88 -15 Q-95 -83 -78 -94 Q-66 -99 -30 -65 Q0 -73 31 -65 Q67 -99 80 -92 Q94 -82 86 -14 C113 51 60 74 0 74 C-61 74 -116 42 -88 -15Z',f,ink,5.2)
 if(s===1)cat+=p('M-86 -16L-88 -64Q-89 -113 -59 -89L-30 -64Q-3 -57 -19 -21Q-43 11 -83 12Z',c)+p('M34 -64Q70 -97 80 -89Q92 -79 85 -14C68 1 29 -19 34 -64Z',c)
 cat+=p('M-78 -42 Q-80 -91 -67 -79L-45 -58Q-66 -55 -78 -42M78 -42 Q80 -91 67 -79L45 -58Q66 -55 78 -42','#ed927e')
 cat+=p('M-78 37Q-64 16 -48 21 Q-20 25 -12 14 Q0 3 12 14Q20 25 48 21Q64 16 78 37Q63 68 0 71Q-63 68-78 37Z',dark?'#777888':white)
 if(s!==1)cat+=p('M-12 -65Q-2 -23 5 -39L12 -65Q0 -68 -12 -65M-39 -60Q-18 -24 -20 -50L-23 -64ZM39 -60Q18 -24 20 -50L23 -64Z',a)
 for(const sign of [-1,1]){
   let cheek=e(65,17,15,8,dark?'#ca8585':'#ffab9a')+stripe('M57 16L60 13 M64 18L67 15 M70 17L73 14','#f58f80',1.5)
   if(eyes||(!variant&&[3,7].includes(n)&&sign===1))cheek+=stripe('M23 5Q38 -13 51 4',dark?'#ffedc2':ink,6)
   else cheek+=e(37,-1,13,17,dark?'#f9cd70':ink)+e(37,0,dark?7:9,13,'#372832')+e(33,-7,4.8,5,'#fffdec')+e(41,6,2,2,'#ffe69c')
   cheek+=stripe('M76 17L104 10 M79 26L105 30 M73 34L98 45',ink,3)
   cheek+=p('M87 -9L73 -2L91 0M91 6L74 12L92 14',a)
   cat+=group(cheek,'scale('+sign+' 1)')
 }
 if(!variant&&[2,5,8].includes(n))cat+=p('M-10 27Q0 44 10 27L5 23L0 24L-6 23Z','#ee8278',ink,2.2)
 cat+=stripe('M0 19 Q-3 31 -15 24 M0 19 Q3 31 15 24',ink,3.8)+p('M-7 14 Q0 11 7 14 Q8 16 0 21 Q-8 16 -7 14Z',dark?'#f2b4a3':'#914538',ink,1.9)
 if(!variant&&[6,9].includes(n))cat+=at(p('M-2 0Q-36 -28 -22 6Q-20 20 -1 7Q22 26 25 4Q26 -20 -2 0Z',s===1?'#68b4ac':'#dd5960',ink,3)+e(1,3,7,7,'#ffce58',ink,2.6),-61,-58,1,-15)
 return cat
}
function figure(s,n){
 const F=fur[s],A=acc[s]
 const foot=(x,y,rot=0)=>at(p('M-22 5C-24 -26 22 -26 22 6 C18 22 -17 21 -22 5Z',s===2?F:white,ink,4)+stripe('M-8 15L-7 7M7 16L7 8',ink,2.5),x,y,.96,rot)
 let o=p('M-72 99Q-89 -11 0 -10Q85 -14 72 99Z',F,ink,4)+e(0,64,46,41,white)+stripe('M-48 34Q0 56 48 34','#bf5045',14)
 o+=at(face(s,n),0,-36,.98,[0,-3,4,6,-5,0,-7,-2,6,5][n])
 if(s===0){
  const fish=p('M-88 0Q-54 -59 47 -16L88 -39L80 1L88 40L47 15Q-55 56 -88 0Z','#63b7cf',ink,5)+p('M-84 3Q-41 23 46 11Q-52 50 -84 3','#b4e3df')+e(-59,-5,6,6,ink)+e(-61,-7,2,2,white)+stripe('M-31 -27Q-10 -4 -30 28M-2 -22L13 -15M14 -14L28 -8M42 -7L42 5M67 -9L73 -16M67 10L73 16','#276790',4)+p('M0 0L19 -6L17 12Z','#397c9f',ink,2.4)
  o+=at(fish,1,67,1.13,-10)+foot(-59,51,18)+foot(49,37,-16)
 }
 if(s===1){
  o+=stripe('M17 109C52 134 96 89 103 110Q109 132 69 143','#c74459',6)
  o+=e(0,74,56,55,'#e76773',ink,5)+e(-9,64,44,43,'#f58187')+stripe('M-38 36Q13 30 43 101M-18 23Q18 31 53 79M8 21Q39 40 47 52M-53 58Q-41 41 -1 57M-50 80Q-34 60 -14 63M-42 102Q-30 66 7 52M-31 114Q-15 76 20 64M-14 124Q-1 89 29 78M8 128Q15 104 39 92','#b03a54',4)
  o+=foot(-54,69,66)+foot(54,69,-66)
 }
 if(s===2)o+=p('M-88 34L0 57L88 34V100L0 132L-88 100Z','#d9934e',ink,4.8)+p('M0 57L88 34V100L0 132Z','#bc713e',ink,4)+p('M-88 34L0 57L-19 87L-108 56ZM88 34L0 57L19 87L108 56Z','#ffce84',ink,4)+at(paw('#89482a'),-43,96,.34,12)+stripe('M33 96L61 86M33 105L55 97','#f7b46d',4)+foot(-58,42,14)+foot(58,42,-14)
 if(s===3)o+=at(p('M-26 48Q-53 13 -45 -7Q-45 -30 -29 -27Q-25 -44 -9 -43Q3 -63 17 -44Q41 -44 40 -23Q61 -13 47 14Q30 44 23 47Z',white,ink,4)+at(paw('#e68a83'),0,-2,.96),55,49,1.18,21)+foot(-59,85,12)+stripe('M-8 105L-4 81M-38 68L-39 76',A,4)
 return o
}
function front(s,n){
 const c=suits[s]
 let b=rect(0,0,360,510,0,paper)+rect(12,12,336,486,21,'none',c,3)+rect(18,18,324,474,16,'none','#dbb476',1.7)
 b+=e(180,255,137,153,bg[s]) + e(180,255,129,145,'none',white,2)
 b+=loop(20,i=>{const a=i*Math.PI/10;return e(180+Math.sin(a)*122,255+Math.cos(a)*139,2,2,white)})
 b+=at(figure(s,n),180,256,1.06)
 b+=star(115,92,16)+star(245,412,15)+star(228,83,8)+star(118,436,8)+star(64,190,12,white)+star(296,297,12,white)
 const sprig=stripe('M87 34Q122 26 159 38Q140 30 127 48M201 38Q242 25 273 34Q291 36 309 58Q325 82 321 112',c,2.3)+star(180,37,14,c)+star(318,47,10)+e(106,48,3.5,3.5,c)+e(161,39,2.7,2.7,gold)+e(199,39,2.7,2.7,gold)
 let k=corner(s,n)+sprig
 return b+k+group(k,'rotate(180 180 255)')
}
function back(){
 let b=rect(0,0,360,510,0,'#163f4e')+rect(10,10,340,490,22,'none','#f1cc8e',4)+rect(18,18,324,474,16,'none','#ce9253',2)
 for(let j=0;j<10;j++)for(let i=0;i<6;i++){
  const x=39+i*50+(j%2)*25,y=42+j*47
  b+=((i+j)%2?star(x,y,9,'#37717a'):at(paw('#356471'),x,y,.22,15))
 }
 const g='#ffd78b', f='#183e4a'
 b+=p('M180 56 L310 255 L180 454 L50 255Z',f,g,3)+p('M180 84L293 255L180 426L67 255Z',f,g,1.8)
 b+=e(180,255,107,107,f,g,4)+e(180,255,97,97,f,g,1.8)+star(180,117,18,g)+star(180,393,18,g)
 b+=at(p('M-67 -4L-70 -58Q-68 -72 -52 -61L-22 -38Q0 -44 22 -38L52 -61Q68 -72 70 -58L67 -4Q87 51 0 58Q-87 51 -67 -4Z',g)+stripe('M-44 8Q-32 -6 -20 8M20 8Q32 -6 44 8M-10 23Q0 32 0 19Q0 32 10 23',f,5)+p('M-9 -40L0 -20L9 -40M-21 -39L-12 -23L-12 -40M21 -39L12 -23L12 -40',f),180,260,1.06)
 for(let k=0;k<4;k++)b+=star(k%2===0?50:310,k>=2?462:48,21,g)
 return b
}
let all=''
for(let i=0;i<36;i++) all+=at(front(Math.floor(i/9),i%9+1),360*(i%6),510*Math.floor(i/6))
exportPng(base+'Cards/Faces.png',2160,3060,all,16/15)
exportPng(base+'Cards/Back.png',360,510,back(),1.6)
for(let i=0;i<5;i++){
 let n=[3,0,4,1,2][i]
 exportPng(base+'Interface/Buddy'+i+'.png',240,240,e(120,120,116,116,'#123c37')+e(120,120,112,112,i===4?'#ffc470':'#f4cf8a',paper,5)+e(120,120,101,101,['#165851','#c65a38','#5e8493','#bb6a61','#a96037'][i])+at(face(n,1,1),120,136,.99)+star(37,55,12,paper)+star(209,164,10,paper),1.4)
}
exportPng(base+'Interface/Badge.png',144,144,at(paw('#ffffff'),72,73,1.5))
exportPng(base+'Interface/Panel.png',96,96,rect(1,1,94,94,24,'white'))
exportPng(base+'Interface/Pill.png',96,96,rect(0,0,96,96,48,'white'))
exportPng(base+'Interface/Edge.png',96,96,rect(2,2,92,92,22,'none','white',3))
const preview=path.resolve(__dirname, '../../Builds/Suits.png')
fs.mkdirSync(path.dirname(preview), {recursive:true})
exportPng(preview,1440,510,loop(4,i=>at(front(i,[1,8,5,3][i]),i*360,0)),.8)
