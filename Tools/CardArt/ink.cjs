// Shared vector primitives and inks for the cards and the tabletop kitten.
const fs = require("node:fs")
const {Resvg} = require('@resvg/resvg-js')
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
const fur=['#f3a749','#e2b79a','#535565','#e79048','#ece0cb']
const acc=['#c87a3a','#8d5748','#343649','#ad5830','#b69b88']
module.exports = {p,e,rect,group,at,loop,ink,paper,gold,white,star,exportPng,fur,acc}
