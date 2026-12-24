// Four static views for construction, and four independent surfaces per facing for the GPU.
const {createCanvas} = require('@napi-rs/canvas');
const {readFileSync,writeFileSync} = require('node:fs');
const {join} = require('node:path');
const ink='#101619', unit=112, px=unit*2;
const atlas=createCanvas(4*px,4*px);
let g;
function save(image,name) {
  const file=join(__dirname,'../../Textures',name+'.png');
  const bytes=image.toBuffer('image/png');
  if(process.argv.includes('--check')) {
    if(!bytes.equals(readFileSync(file)))throw Error('Out of date: '+file);
  }else writeFileSync(file,bytes);
}
function paint(fill,edge=ink,w=3) {
  if(fill){g.fillStyle=fill;g.fill()}
  if(edge){g.strokeStyle=edge;g.lineWidth=w;g.stroke()}
}
function rect(x,y,w,h,r,fill,edge,s) {
  g.beginPath();g.roundRect(x,y,w,h,r);paint(fill,edge,s);
}
function poly(p,fill,edge,w) {
  g.beginPath();g.moveTo(p[0],p[1]);
  for(let i=2;i<p.length;i+=2)g.lineTo(p[i],p[i+1]);
  g.closePath();paint(fill,edge,w);
}
function line(p,c,w) {
  g.beginPath();g.moveTo(p[0],p[1]);g.lineTo(p[2],p[3]);paint(null,c,w);
}
function disk(x,y,r,f,w) {g.beginPath();g.arc(x,y,r,0,Math.PI*2);paint(f,ink,w)}
function grad(x,y,u,v,colors) {
  const a=g.createLinearGradient(x,y,u,v);
  colors.forEach((c,i)=>a.addColorStop(i/(colors.length-1),c));return a;
}
function pivot(x,y) {
  disk(x,y,11.5,'#465052',3.5);disk(x,y,6,'#c3cac1',2);
  line([x-2,y+3,x+2,y-3],'#515d5e',2);
}
function arrow(x,y,angle,large) {
  g.save();g.translate(x,y);g.rotate(angle);
  if(large)g.scale(1.4,1.4);
  poly([-9,-15,6,0,-9,15,0,15,15,0,0,-15],'#344041',null);
  g.restore();
}
function draw(side,layer,icon=false) {
  const horizontal=side%2===1,north=side===0;
  const gold=grad(0,8,0,34,['#ffcb6b','#df973e','#ae642c']);
  if(layer===0){
    rect(-52,-45,105,96,9,'#242b2d',ink,5);
    rect(-51,-49,103,87,8,grad(0,-48,0,40,['#87918d','#4c585a','#384245']),ink,4);
    line([-45,40,45,40],'#606968',2.4);
    rect(-45,-40,86,72,5,'#1b2527',ink,2);
    return;
  }
  if(side===3)g.scale(-1,1);
  if(horizontal){
    if(layer===1){
      poly([-50,-37,46,-30,50,22,-45,21],grad(-50,-25,46,0,['#424946','#6e7975','#909891']),ink,4);
      poly([-50,-45,-37,-45,49,-38,49,-27,-38,-28,-34,19,-46,25],'#d99639',ink,4);
      line([-44,-41,44,-35],'#ffdb8c',3);
      arrow(5,-6,0,icon);
    }else if(layer===2){
      poly([-46,8,48,13,44,31,-33,34,-43,27],gold,ink,4);
      line([-40,12,40,17],'#ffda85',3.5);
    }else pivot(34,31);
    return;
  }
  if(layer===1){
    poly([-42,-39,42,-39,45,24,-45,24],grad(0,-36,0,24,north?
      ['#9ca5a0','#6e7975','#414c4c']:['#424946','#6e7975','#909891']),ink,4);
    if(!north)rect(-44,-44,88,15,4,'#d99639',ink,4);
    for(const sign of [-1,1]){
      g.save();g.scale(sign,1);
      poly(north?[31,-39,43,-39,49,24,34,26]:[33,-40,48,-40,42,27,29,27],
        grad(31,0,47,0,['#ffca6b','#d58835']),ink,4);
      line(north?[35,-34,38,16]:[37,-36,34,17],'#ffe199',2.6);g.restore();
    }
    arrow(0,-5,north?-Math.PI/2:Math.PI/2,false);
  }else if(layer===2){
    if(north){
      poly([-48,10,48,10,44,33,-44,33],gold,ink,4);
      line([-41,14,41,14],'#ffda85',3.5);
    }else rect(-41,22,82,10,3,'#828b85',ink,3);
  }else for(const x of [-36,36])pivot(x,north?-35:27);
}
for(const [side,name] of ['north','east','south','west','icon'].entries()){
  const view=createCanvas(px,px);
  for(let layer=0;layer<4;layer++){
    const piece=createCanvas(px,px);
    g=piece.getContext('2d');g.setTransform(2,0,0,2,px/2,px/2);
    g.lineJoin=g.lineCap='round';draw(side===4?1:side,layer,side===4);
    if(side<4)atlas.getContext('2d').drawImage(piece,layer*px,side*px);
    view.getContext('2d').drawImage(piece,0,0);
  }
  save(view,side===4?'ItemSlide':'ItemSlide_'+name);
}
save(atlas,'ChuteParts');
