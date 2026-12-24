// Ceramic hydraulic press. The 300-unit artboard covers three map cells.
// Call housing(), icon() or motion() in a browser to export a PNG data URL.
const TAU=2*Math.PI,ink='#191e20',black='#111619'
const clip=x=>Math.max(0,Math.min(1,x))
const ease=(t,a,b)=>{let p=clip((t-a)/(b-a));return p*p*(3-2*p)}
const lerp=(x,y,a)=>x+(y-x)*a
const canvas=document.createElement('canvas'), c=canvas.getContext('2d')
function grad(x,y,u,v,stops){
 let g=c.createLinearGradient(x,y,u,v)
 stops.forEach((s,i)=>g.addColorStop(i/(stops.length-1),s))
 return g
}
const vert=(y,v,...cols)=>grad(0,y,0,v,cols),horiz=(x,u,...cols)=>grad(x,0,u,0,cols)
function paint(col,edge,width){
 if(col){c.fillStyle=col;c.fill()}
 if(edge&&width){c.strokeStyle=edge;c.lineWidth=width;c.stroke()}
}
function box(x,y,w,h,r,col,edge=ink,width=0){
 c.beginPath();c.roundRect(x,y,w,h,r);paint(col,edge,width)
}
function poly(list,col,edge=ink,width=0){
 c.beginPath();for(const [x,y]of list)c.lineTo(x,y)
 if(col)c.closePath();paint(col,edge,width)
}
const line=(pts,color,w)=>poly(pts,null,color,w)
function disk(x,y,r,color,edge=ink,w=0){
 c.beginPath();c.arc(x,y,r,0,TAU);paint(color,edge,w)
}
function glow(x,y,rx,ry,color,a){
 if(a<=0)return
 c.save();c.translate(x,y);c.scale(rx,ry);c.globalAlpha*=clip(a)
 const g=c.createRadialGradient(0,0,0,0,0,1)
 g.addColorStop(0,'rgb('+color+')');g.addColorStop(.44,'rgba('+color+',.54)');g.addColorStop(1,'rgba('+color+',0)')
 c.fillStyle=g;c.fillRect(-1,-1,2,2);c.restore()
}
function bevel(x,y,w,h,q){
 return [[x+q,y],[x+w-q,y],[x+w,y+q],[x+w,y+h-q],[x+w-q,y+h],[x+q,y+h],[x,y+h-q],[x,y+q]]
}
function casing(path,col,under){
 poly(path.map(([x,y])=>[x,y+10]),under,black,7)
 poly(path,col,black,6)
}
function display(trim,shine){
 box(43,226,214,62,9,trim,ink,4.5)
 line([[49,229],[251,229]],shine,2)
 box(49,232,202,49,6,'#1c2928','#10191b',4)
}
function coats(x,y,w,h,color,shadow,high,cut=6,d=7){
 poly(bevel(x,y+d,w,h,cut),shadow,black,3.4)
 poly(bevel(x,y,w,h,cut),color,ink,3)
 line([[x+3,y+cut+1],[x+cut+1,y+3],[x+w-cut-1,y+3]],high,2.7)
}
const ceramic=['f8f1dc','e6e4d3','c8d1c9','8a9fa4','495b62','74c6cd','348297','1f586d','53b8c3'].map(hex=>'#'+hex)
function casting(x,y,w,h,p,q=6){
 const points=bevel(x,y,w,h,q)
 poly(points,vert(y,y+h,p[1],p[2],p[3]),black,4.3)
 line([[x+4,y+q+1],[x+q+2,y+4],[x+w-q,y+4]],p[0],2.7)
}
function crosspress(t,on,p){
 const travel=on?ease(t,.145,.425)-ease(t,.55,.748):0
 const contact=on?ease(t,.373,.436)-ease(t,.514,.636):0
 const face=116+87*travel
 const fusion=on?ease(t,.423,.536):0
 const stack=on?(1-ease(t,.006,.183))*-170+ease(t,.791,1)*170:0
 const bed=244, right=bed-2
 // The recessed frame steps back between the two projecting cylinder housings.
 const hull=[[39,10],[260,10],[285,31],[285,197],[292,211],[292,261],[269,282],[33,282],[10,261],[10,211],[30,192],[30,26]]
 casing(hull,vert(10,275,p[2],p[3],p[4]),p[4])
 box(38,28,218,176,6,'#22292e',black,4)
 box(93,37,154,155,5,'#151c22',ink,4)
 // Horizontal tie rods on the upper and lower edges of the working bay.
 for(const y of [32,178]){
  box(54,y,222,17,3,vert(y,y+17,'#475759','#a8b4ae','#4b5457'),black,3.3)
 }
 // The feed channel remains clear between the fixed die and the return stroke.
 box(151,6,101,210,6,'#11191c',black,4)
 box(159,10,82,199,4,'#252e31')
 for(let i=0;i<6;i++)box(164,16+36*i,72,12,3,'#3a4546',ink,2)
 for(const y of [71,155]){
  box(27,y-16,face-45,32,3,vert(y-16,y+16,'#657279','#d1d6cf','#b6c0bd','#536168'),black,4)
  line([[37,y-8],[face-22,y-8]],'#eef0df',2.6)
  // Cylinder sleeve, gland and piston share one axis.
  box(4,y-29,61,58,8,vert(y-29,y+29,p[3],p[1],p[2],p[3]),black,5)
  box(6,y-24,10,48,3,p[4],ink,3)
  box(53,y-26,12,52,3,vert(y-26,y+26,p[8],p[8],p[4]),ink,3.5)
  box(66,y-20,10,40,2,'#465054',black,3)
 }
 // Three layers travel together. Contact shortens only the polymer gap.
 if(on){
   c.save();box(154,15,91,192,2,null);c.clip()
   c.translate(0,stack)
   const start=Math.max(face,165), width=right-start
   const y=54,h=116
   const skin=horiz(164,243,'#d6e5e5','#8fbece','#659bb0')
   if(fusion<1){
      const w=Math.min(19,width*.345),gap=(width-2*w)*.17
      const sheet=(x,w,col,edge,highlight)=>coats(x,y,w,h,col,edge,highlight,Math.min(5,w*.26),4)
      sheet(start,w,vert(y,y+h,'#c8c6b8','#949b99','#798080'),'#475459','#e1e4da')
      sheet(start+w+gap,width-2*w-2*gap,vert(y,y+h,'#abf3f4','#5ac7d6','#398b98'),'#206675','#ddffff')
      sheet(right-w,w,vert(y,y+h,'#c8c6b8','#949b99','#798080'),'#475459','#e1e4da')
   }
   if(fusion>0){
     c.save();c.globalAlpha=fusion
     coats(203,y,39,h,skin,'#446779','#d4f8f7',7,5)
     c.save();c.beginPath();c.rect(206,y+3,33,h-6);c.clip()
     let s=lerp(19,184,ease(t,.57,.793))
     poly([[204,s],[241,s-17],[241,s+5],[204,s+22]],'rgba(239,255,255,.52)')
     c.restore();c.restore()
   }
   c.restore()
 }
 // The right side is a stationary die. No moving blades on either side.
 poly([[243,35],[277,35],[286,48],[286,182],[274,193],[243,193]],vert(35,193,'#737f82','#4f585e','#39464b'),black,4)
 box(244,40,13,147,2,horiz(244,257,'#bcc2b5','#788382'),black,3)
 casting(260,19,34,189,p,8)
 line([[280,40],[280,185]],p[3],5)
 // A single forged crosshead travels along both rods.
 const x=face-43
 box(x+4,24,22,178,4,'#3d494e',ink,4)
 poly([[x,46],[x+9,35],[face-13,35],[face-5,49],[face-5,175],[face-13,188],[x+9,188],[x,176]],
     horiz(x,face,p[7],p[5],p[6],p[7]),black,4.5)
 line([[x+11,42],[face-15,42],[face-10,51]],p[0],3.2)
 box(face-9,47,10,131,2,horiz(face-10,face,'#c5cabe','#717d7e'),ink,3.5)
 box(x+9,81,12,63,4,'#392e28',ink,2.8)
 box(x+12,85,6,55,3,on?'#f4a254':'#58453c')
 if(contact>0){
    const length=56*contact
    glow(222,113,47,103,'248,134,51',.9*contact)
    line([[222,113-length],[222,113+length]],'#ffad58',11*contact)
    line([[222,113-length],[222,113+length]],'#fff3c6',5*contact)
    for(const y of [113-length,113+length])glow(222,y,24,34,'255,178,86',contact)
 }
 casting(24,6,139,31,p,8)
 casting(244,6,41,31,p,8)
 for(const x of [41,144,265])disk(x,22,5.5,p[4],ink,2.5)
 box(163,6,81,10,2,'#3a4347',black,4)
 poly([[10,214],[30,196],[147,196],[164,209],[241,209],[253,196],[276,196],[293,214],[293,262],[270,283],[31,283],[8,261]],
     vert(195,284,p[1],p[2],p[3]),ink,4.3)
 line([[17,216],[34,202],[145,202],[162,215],[242,215],[256,202],[272,202]],p[0],3.5)
 display('#404a50','#879397')
}

function setup(w,h) {
 canvas.width=w
 canvas.height=h
 c.lineJoin=c.lineCap='round'
}
function housing() {
 setup(620,620)
 c.scale(2,2)
 c.translate(5,5)
 crosspress(0,false,ceramic)
 return canvas.toDataURL()
}
function icon() {
 setup(310,310)
 c.translate(5,5)
 crosspress(.27,true,ceramic)
 // The build menu has no live recipe, so use two overlapping metal plates.
 for(const x of [57,70]){
  poly([[x,269],[x+13,240],[x+29,244],[x+15,274]],'#91b9bd','#0c181b',3)
  line([[x+4,265],[x+14,243],[x+24,246]],'#daefea',2.4)
 }
 box(111,250,123,13,2,'#40534b')
 box(111,250,81,13,2,'#a6c2b0')
 return canvas.toDataURL()
}
function motion() {
 // Export only the moving bay. Six pixels of overlap protect each UV edge.
 const columns=12, rows=8, width=216, height=208
 setup(columns*width,rows*height)
 for(let i=0;i<columns*rows;i++){
  c.save()
  c.translate((i%columns)*width,Math.floor(i/columns)*height)
  c.beginPath()
  c.rect(0,0,width,height)
  c.clip()
  c.translate(6-68,6-14)
  // Keep the enamel on the housing layer so the game's lighting stays
  // continuous across the castings. Follow the inside edges of the frame.
  poly([[68,37],[163,37],[163,16],[244,16],[244,37],[258,37],
        [258,196],[253,196],[241,209],[164,209],[147,196],[68,196]],null)
  c.clip()
  crosspress(i/(columns*rows),true,ceramic)
  c.restore()
 }
 return canvas.toDataURL()
}
