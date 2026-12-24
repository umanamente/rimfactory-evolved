// Run with Node and @napi-rs/canvas. Coordinates use 139 design units per cell.
const {createCanvas} = require('@napi-rs/canvas');
const {writeFileSync} = require('node:fs');
const {join} = require('node:path');
const destinations = {
  "Bolt": "../../../../Slaughterhouses/Graphics/Textures/Bolt.png",
  "BoltBar": "../../../../Slaughterhouses/Graphics/Textures/BoltBar.png",
  "BoltBlast": "../../../../Slaughterhouses/Graphics/Textures/BoltBlast.png",
  "BoltGas": "../../../../Slaughterhouses/Graphics/Textures/BoltGas.png",
  "BoltIcon": "../../../../Slaughterhouses/Graphics/Textures/BoltIcon.png",
  "BoltLeft": "../../../../Slaughterhouses/Graphics/Textures/BoltLeft.png",
  "BoltOpen": "../../../../Slaughterhouses/Graphics/Textures/BoltOpen.png",
  "BoltRight": "../../../../Slaughterhouses/Graphics/Textures/BoltRight.png",
  "BoltSpots": "../../../../Slaughterhouses/Graphics/Textures/BoltSpots.png",
  "Feed": "../../Textures/Feed.png",
  "Harvester": "../../Textures/Harvester.png",
  "HarvesterIcon": "../../Textures/HarvesterIcon.png",
  "HarvesterT3": "../../Textures/HarvesterT3.png",
  "HarvesterT3Icon": "../../Textures/HarvesterT3Icon.png",
  "Milker": "../../Textures/Milker.png",
  "MilkerIcon": "../../Textures/MilkerIcon.png",
  "MilkingCup": "../../Textures/MilkingCup.png",
  "Shearer": "../../Textures/Shearer.png",
  "ShearerIcon": "../../Textures/ShearerIcon.png",
  "ShearingTools": "../../Textures/ShearingTools.png",
  "Slaughter": "../../../../Slaughterhouses/Graphics/Textures/Slaughter.png",
  "SlaughterFinger": "../../../../Slaughterhouses/Graphics/Textures/SlaughterFinger.png",
  "SlaughterGrip": "../../../../Slaughterhouses/Graphics/Textures/SlaughterGrip.png",
  "SlaughterIcon": "../../../../Slaughterhouses/Graphics/Textures/SlaughterIcon.png",
  "SlaughterLeft": "../../../../Slaughterhouses/Graphics/Textures/SlaughterLeft.png",
  "SlaughterOpen": "../../../../Slaughterhouses/Graphics/Textures/SlaughterOpen.png",
  "SlaughterRight": "../../../../Slaughterhouses/Graphics/Textures/SlaughterRight.png",
  "SlaughterScorched": "../../../../Slaughterhouses/Graphics/Textures/SlaughterScorched.png"
};
function save(canvas, name) {
  writeFileSync(join(__dirname,destinations[name]),canvas.toBuffer('image/png'));
}
const PI=Math.PI, TAU=2*PI, {min}=Math;
function rng(seed){
  return ()=>{seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/4294967296};
}
let c;
const ink='#201914', metalEdge='#262124';
function context(canvas){
  const g=canvas.getContext('2d');
  g.setTransform(canvas.width/360,0,0,canvas.height/360,0,0);
  g.lineJoin='round';g.lineCap='round';
  return g;
}
function paint(fill,edge,width=1.5){
  if(fill){c.fillStyle=fill;c.fill()}
  if(edge){c.strokeStyle=edge;c.lineWidth=width;c.stroke()}
}
function rect(x,y,w,h,r,f,s,n){
  c.beginPath(); c.roundRect(x,y,w,h,r);paint(f,s,n);
}
function ellipse(x,y,w,h,f,s,n,rot=0){
  c.beginPath();c.ellipse(x,y,w,h,rot,0,TAU);paint(f,s,n);
}
function path(pts,f,s,n){
  c.beginPath(); c.moveTo(pts[0],pts[1]);
  for(let i=2;i<pts.length;i+=2)c.lineTo(pts[i],pts[i+1]);
  if(f)c.closePath(); paint(f,s,n);
}
function curve(x,y,a,b,u,v,f,w){
  c.beginPath();c.moveTo(x,y);c.quadraticCurveTo(a,b,u,v);paint(null,f,w);
}
function grad(x0,y0,x1,y1,...colors){
  const g=c.createLinearGradient(x0,y0,x1,y1);
  colors.forEach((v,i)=>g.addColorStop(i/(colors.length-1),v));return g;
}
function metal(x,y,w,h,r){
  rect(x,y,w,h,r,grad(x,y,x+w*.82,y+h,'#75706e','#e3e1d9','#a29e9d','#a4a0a0','#736c68'),metalEdge,2.9);
  path([x+3,y+h-3,x+w-3,y+h-3],null,'#504543a0',2.5);
  path([x+3,y+2,x+w-4,y+2],null,'#fffbeeae',1.55);
}
function bolt(x,y,r=4.2){
  ellipse(x+.5,y+1,r+.6,r+.8,'#332823');
  ellipse(x,y,r,r,grad(x,y-r,x,y+r,'#faf6e7','#aba499','#544944'),ink,1.3);
  ellipse(x-r*.21,y-r*.5,r*.44,r*.19,'#fff9e7');
}
function wood(x,y,w,h,seed,rail=false){
  const r=rng(seed);
  const cols=rail?['#a26738','#ce8d53','#a36334','#854929']:['#77452a','#9e643b','#8d5432','#784526'];
  rect(x,y,w,h,rail?2:1,grad(x,y,x,y+h,...cols),'#3e261c',rail?2.3:1.4);
  const line=(y1,f,n)=>path([x+2,y1,x+w-2,y1],null,f,n);
  line(y+2,'#fac9887a',1.7);line(y+h-2,'#51291075',2.1);
  for(let k=0;k<18;k++){
    const a=x+3+r()*(w-8), b=y+3+r()*(h-6),d=min(w+x-3-a,14+r()*80);
    if(d>2)curve(a,b,a+d*.46,b+r()*3-1.5,a+d,b+r()*1.2-.6,r()<.62?'#3a1a1037':'#f3b16f47',.5+r()*1.2);
  }
  if(r()>.43){
    const u=x+15+r()*(w-30),v=y+h*.54;
    ellipse(u,v,6,1.8,'#522e1f88');
    curve(u-15,v-.3,u-4,v-7,u+15,v,'#532a1b76',1);
    curve(u-13,v+1,u+4,v+6,u+12,v+1,'#f2b56b63',.9);
  }
}
function base(rack=true,fill=0){
  const b=createCanvas(720,720);c=context(b);
  c.clearRect(0,0,360,360);
  rect(42,47,281,280,8,'#2c231b4a');rect(44,45,277,279,5,'#281d13a0');
  rect(42,42,276,276,5,'#46281c',ink,5);
  if(!rack)wood(56,49,248,16,2480);
  for(let j=0;j<9;j++)wood(56,64+j*27.6,248,27.5,21169+j*2739);
  rect(50,80,260,218,0,grad(0,83,0,298,'#241309ac','#210d001c','#46271d04','#27140615'));
  rect(54,95,38,210,0,grad(57,0,92,0,'#281407a8','#36170700'));
  rect(272,95,38,210,0,grad(272,0,308,0,'#34170900','#28140785'));
  wood(44,302,272,14,424,true);
  for(const x of [43,294]){
    c.save();c.translate(x+22,43);c.rotate(PI/2);wood(0,0,274,22,427+x,true);c.restore();
    rect(x-1,43,24,273,3,null,ink,2.9);
    for(const y of [142,273]){
      rect(x-2,y,29,22,3,'#32170dab');
      metal(x-3,y-2,30,21,2);bolt(x+12,y+8);
    }
  }
  if(!rack){
    wood(45,43,270,14,424,true);
    return b;
  }
  rect(47,48,267,55,4,'#29140785');
  rect(42,42,276,55,4,'#4b2815',ink,3.6);
  wood(45,43,270,10,42,true);
  rect(60,52,240,34,2,grad(0,53,0,87,'#321910','#804115'),ink,2);
  for(let i=0;i<Math.round(fill*12);i++)hayBundle(i,81+i*18,81);
  wood(51,82,258,15,616,true);
  for(const x of [43,292]){
    c.save();c.translate(x+24,43);c.rotate(PI/2);wood(0,0,56,24,90+x,true);c.restore();
    rect(x,42,24,57,3,null,ink,2.7);
  }
  for(const x of [99,252])metal(x,81,12,17,2);
  return b;
}
// Each fan has a permanent silhouette. Its outer stalks remain visible until
// the neighbouring bundle is laid over them.
function hayBundle(i,x,y){
  const r=rng(3206+i*7427);
  const height=[22,26,19,24,21,26,23,18,25,20,26,22][i];
  const lean=[3,-4,2,5,-3,1,-5,3,4,-2,1,-4][i];
  c.save();c.translate(x,y);
  function blade(base,tip,h,w,bow,front){
    const middle=(base+tip)/2+bow;
    c.beginPath();c.moveTo(base-w,0);
    c.quadraticCurveTo(middle-w,-h*.64,tip,-h);
    c.quadraticCurveTo(middle+w,-h*.55,base+w,0);
    c.closePath();
    const colors=front?['#ba6c1b','#f1b640','#ffe58a']:['#955117','#d88726','#f5bd51'];
    paint(grad(0,0,0,-h,...colors),'#854613',1.05);
    if(front)curve(base-.5,-2,middle-.5,-h*.58,tip*.86+base*.14,-h*.83,'#ffe9a2',1.04);
  }
  for(let j=-3;j<=3;j++){
    blade(j*2.25,j*4.1+lean*.52+r()*3-1.5,
      height*(.91+r()*.09-.15*Math.abs(j)),3.4,r()*5-2.5,false);
  }
  for(const j of [-2,2,-1,1,0]){
    const tip=lean+j*5.7+r()*3-1.5;
    blade(j*3,tip,height*(.81+r()*.18-.17*Math.abs(j)),3.55,r()*5-2.5,true);
  }
  for(const s of [-1,1]){
    const h=5+r()*6;
    curve(4*s,-1,8*s,-h,14*s,-h-1,'#8d501b',2.6);
    curve(4*s,-1,8*s,-h,14*s,-h-1,'#f5c85d',1.15);
  }
  c.restore();
}
function tuft(x,y,size,angle,alpha,style){
  c.save();c.translate(x,y);c.scale(size,size);c.rotate(angle);c.globalAlpha*=alpha;
  c.beginPath();c.moveTo(-.98,.06);
  c.bezierCurveTo(-1.04,-.25,-.87,-.58,-.5,-.51);
  c.bezierCurveTo(-.47,-.83,.18,-1,.4,-.59);
  c.bezierCurveTo(.78,-.71,1.21,-.32,.9,.06);
  c.bezierCurveTo(1.1,.41,.62,.77,.3,.57);
  c.bezierCurveTo(.12,.94,-.42,.85,-.55,.5);
  c.bezierCurveTo(-.88,.61,-1.12,.34,-.98,.06);
  paint(grad(-.3,-.7,.3,.7,'#fffdf1','#fff9ea','#f2e6cd','#c6ad8c'),'#534232',min(.26,1.8/size));
  if(style){
    curve(-.55,.11,-.22,.46,.08,.11,'#d3bf9f',.11);
    curve(-.2,-.31,.07,-.6,.33,-.3,'#fffffc',.15);
  }
  c.restore();
}
const woodFloor=base();
const iconFloor=base(true,.75);
const plainFloor=base(false);
function sleeve(x,y,theta,len,r){
  c.save();c.translate(x,y);c.rotate(theta);
  rect(0,-r,len,r*2,3,grad(0,-r,0,r,'#58633b','#a6b778','#718148','#40482c'),ink,2.05);
  rect(len-5,-r-.25,5.5,2*r+.5,1.8,grad(0,-r,0,r,'#fff1c5','#b9b19d','#716653'),ink,1.5);
  path([3,-r*.55,len-7,-r*.55],null,'#f5efbaac',1.5);
  c.restore();
}

function station(icon){
  const size=icon?256:600;
  const view=createCanvas(size,size);
  c=view.getContext('2d');c.lineJoin=c.lineCap='round';
  c.translate(size/2,size/2);
  const scale=size/(139*2.1);
  c.scale(scale,scale);
  c.drawImage(icon?iconFloor:woodFloor,-180,-180,360,360);
  c.save();
  rect(-92,-49,190,162,25,'#28170783');
  rect(-94,-56,188,158,26,grad(0,-55,0,98,'#d2d697','#79955e','#546b40','#3c4e2c'),ink,4);
  rect(-87,-51,174,145,21,null,'#dfebad91',2.8);
  for(const s of [-1,1]){
    for(const y of [-13,56]){
      c.save();c.translate(s*84,y);c.scale(s,1);
      rect(-23,-22,47,46,11,'#282616a6');
      rect(-21,-23,44,43,9,grad(0,-21,0,20,'#eee2ba','#aea68e','#7f745e'),ink,3.7);
      rect(-14,-15,37,28,7,'#35392c',ink,2.4);
      sleeve(-10,0,0,15,14);
      c.restore()
    }
    for(const y of [-40,85])bolt(s*64,y,4.7);
  }
  rect(-51,-37,102,114,23,grad(0,-37,0,77,'#475433','#39492c','#26331f'),ink,3.2);
  rect(-47,-34,94,105,21,grad(-18,-34,32,71,'#a3b97b','#789550','#51703a'),'#b6c685',2);
  if(!icon)for(let i=0;i<2;i++)path([-20,49+9*i,20,49+9*i],null,'#2f3924',4);

  c.save();c.translate(0,icon?16:8);
  if(icon)c.scale(1.43,1.43);
  c.rotate(-.22);
  for(const s of [-1,1]){
    c.save();c.scale(s,1);
    ellipse(13,21,8.6,10,null,'#43552a',7);
    ellipse(13,20,8.6,10,null,'#fff3c5',4.5);
    path([9,13,-15,-24,-8,-2,4,14],'#fff3c5','#fff3c5',3.4);
    c.restore();
  }
  ellipse(0,1,2.8,2.8,'#52673b');
  c.restore();
  rect(-34,85,68,9,4,'#27321b',ink,1.8);
  rect(-28,87,56,4.5,2,'#81e3c6');
  c.restore();
  save(view,icon?'ShearerIcon':'Shearer');
}

// Keep the hay rack, timber and metalwork identical across the farm stations.
module.exports = function farmCanvas(size,icon=false) {
  const view=createCanvas(size,size);
  c=view.getContext('2d');
  c.lineJoin=c.lineCap='round';
  c.translate(size/2,size/2);
  return {view,c,woodFloor:icon?iconFloor:woodFloor,plainFloor,ink,rect,ellipse,grad,paint,path,bolt,curve,save,rng};
};

if (require.main === module) {
  station(false);
  station(true);
  // FeedRack places these 48 by 40 unit tiles at an 18-unit pitch.
  const feed=createCanvas(384,240);
  c=feed.getContext('2d');c.scale(2,2);c.lineJoin=c.lineCap='round';
  for(let i=0;i<12;i++)hayBundle(i,24+48*(i%4),34+40*Math.floor(i/4));
  save(feed,'Feed');

  // Each tool sprite has a common pivot in the center of its tile.
  const sheet=createCanvas(512,512);
  c=sheet.getContext('2d');c.lineJoin=c.lineCap='round';
  function tile(x,y,draw){
    c.save();c.translate(128+256*x,128+256*y);c.scale(3.8,3.8);draw();c.restore();
  }
  tile(0,0,()=>{
    rect(-16,-9,17,18,4,'#596838',ink,2.6);
    sleeve(-29,0,0,17,11);
  });
  tile(1,0,()=>{
    path([-13,-3,6,-3.3,31,-.7,27,2,10,5.3,0,5,-13,3],grad(0,-4,0,5,'#fff9ea','#e2e1d9','#928984'),ink,2.1);
    path([5,-1,27,-.5,9,1.7],'#fffbf2');
    ellipse(-12,-3.6,6.6,4.6,'#d68e1f',ink,2.1);
    ellipse(-12,-3.6,3.1,1.9,'#403524');
  });
  tile(0,1,()=>bolt(0,0,4.4));
  tile(1,1,()=>tuft(0,0,25,0,1,true));
  save(sheet,'ShearingTools');
}
