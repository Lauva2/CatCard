// Offline interface asset export. Playing cards use the separate vector masters in ArtSource/Cards.
const fs=require("node:fs")
const path=require("node:path")
const {p,e,rect,group,at,ink,paper,white,star,exportPng,fur,acc}=require('./ink.cjs')
const base=path.resolve(__dirname,'../../Assets/Art') + path.sep
fs.mkdirSync(base+'Interface',{recursive:true})
function paw(color,edge='none',w=0){
 return p('M-30 10 Q-5 -28 18 -4 C27 7 45 16 36 29 C29 39 13 34 4 32 C-8 28 -19 41 -31 33 Q-43 25 -30 10Z',color,edge,w)+[-1,1].map(d=>e(15*d,-27,10,14,color,edge,w)+e(36*d,-10,9,12,color,edge,w)).join('')
}
const stripe=(d,c,w)=>p(d,'none',c,w)
function face(s){
 const c=fur[s],a=acc[s],dark=s===2,f=s===1?white:c
 let cat=p('M-88 -15 Q-95 -83 -78 -94 Q-66 -99 -30 -65 Q0 -73 31 -65 Q67 -99 80 -92 Q94 -82 86 -14 C113 51 60 74 0 74 C-61 74 -116 42 -88 -15Z',f,ink,5.2)
 if(s===1)cat+=p('M-86 -16L-88 -64Q-89 -113 -59 -89L-30 -64Q-3 -57 -19 -21Q-43 11 -83 12Z',c)+p('M34 -64Q70 -97 80 -89Q92 -79 85 -14C68 1 29 -19 34 -64Z',c)
 cat+=p('M-78 -42 Q-80 -91 -67 -79L-45 -58Q-66 -55 -78 -42M78 -42 Q80 -91 67 -79L45 -58Q66 -55 78 -42','#ed927e')
 cat+=p('M-78 37Q-64 16 -48 21 Q-20 25 -12 14 Q0 3 12 14Q20 25 48 21Q64 16 78 37Q63 68 0 71Q-63 68-78 37Z',dark?'#777888':white)
 if(s!==1)cat+=p('M-12 -65Q-2 -23 5 -39L12 -65Q0 -68 -12 -65M-39 -60Q-18 -24 -20 -50L-23 -64ZM39 -60Q18 -24 20 -50L23 -64Z',a)
 for(const sign of [-1,1]){
   let cheek=e(65,17,15,8,dark?'#ca8585':'#ffab9a')+stripe('M57 16L60 13 M64 18L67 15 M70 17L73 14','#f58f80',1.5)
   cheek+=e(37,-1,13,17,dark?'#f9cd70':ink)+e(37,0,dark?7:9,13,'#372832')+e(33,-7,4.8,5,'#fffdec')+e(41,6,2,2,'#ffe69c')
   cheek+=stripe('M76 17L104 10 M79 26L105 30 M73 34L98 45',ink,3)
   cheek+=p('M87 -9L73 -2L91 0M91 6L74 12L92 14',a)
   cat+=group(cheek,'scale('+sign+' 1)')
 }
 cat+=stripe('M0 19 Q-3 31 -15 24 M0 19 Q3 31 15 24',ink,3.8)+p('M-7 14 Q0 11 7 14 Q8 16 0 21 Q-8 16 -7 14Z',dark?'#f2b4a3':'#914538',ink,1.9)
 return cat
}
for(let i=0;i<5;i++){
 let n=[3,0,4,1,2][i]
 exportPng(base+'Interface/Buddy'+i+'.png',240,240,e(120,120,116,116,'#123c37')+e(120,120,112,112,i===4?'#ffc470':'#f4cf8a',paper,5)+e(120,120,101,101,['#165851','#c65a38','#5e8493','#bb6a61','#a96037'][i])+at(face(n),120,136,.99)+star(37,55,12,paper)+star(209,164,10,paper),1.4)
}
exportPng(base+'Interface/Badge.png',144,144,at(paw('#ffffff'),72,73,1.5))
exportPng(base+'Interface/Panel.png',96,96,rect(1,1,94,94,24,'white'))
exportPng(base+'Interface/Pill.png',96,96,rect(0,0,96,96,48,'white'))
exportPng(base+'Interface/Edge.png',96,96,rect(2,2,92,92,22,'none','white',3))
