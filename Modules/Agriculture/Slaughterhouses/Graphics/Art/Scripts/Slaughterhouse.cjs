// Run with Node and @napi-rs/canvas. The moving leaves use the same pivots as the closed hatch.
const farmCanvas = require('../../../../AnimalHarvesters/Graphics/Art/Scripts/Shearing.cjs');
const {Path2D,createCanvas}=require('@napi-rs/canvas');
const {PI}=Math;

function render(size,icon){
  const {view,c,plainFloor,ink,rect,ellipse,grad,paint,path,bolt,curve,save,rng}=farmCanvas(size);
  const form=(s,f,edge,w)=>{
    const p=new Path2D(s);c.fillStyle=f;c.fill(p);
    c.lineWidth=w;c.strokeStyle=edge;c.stroke(p);
  };
  const frameRed=['#ffbea1','#dd6551','#a63931','#6e2423'];
  const darkRed=['#be5140','#932926','#63221f','#491d17'];
  const slot=(x,y,a,f)=>{
    c.save();c.translate(x,y);c.rotate(a);f();c.restore();
  };
  function slab(x,y,w,h,r,tones,edge){
    rect(x,y,w,h,r,grad(x,y,x,y+h,...tones),ink,edge);
    rect(x+4,y+4,w-8,h-8,r-3,null,'#ffffdc63',1.9);
  }
  function knife(){
    slot(-5,-5,-.81,()=>{
      if(icon)c.scale(1.23,1.23);
      const cream='#fff0bf',shadow='#682420';
      form('M-51 -13 Q-55 -10 -52 -3 Q-50 -1 -46 -2 L-9 -3 L-7 -16 L-47 -16 Q-50 -16 -51 -13Z',cream,shadow,2.4);
      form('M-10 -21 H44 Q48 -21 48 -17 L48 15 Q47 19 44 19 Q25 24 -10 19 Q-14 18 -14 14 L-14 -17 Q-14 -21 -10 -21Z',cream,shadow,2.6);
      ellipse(38,-12,4.3,4.3,'#a1392c');
      ellipse(-42,-9,2.1,2.1,'#9f372c');
      curve(-8,13,15,17,42,12,'#d9916e',2.6);
    });
  }
  function barnLeaf(sign){
    const x=sign<0?-82:0;
    rect(x,-61,82,122,6,grad(x,-60,x,61,'#ef8367','#c34839','#a43430','#862726'),ink,3);
    c.save();rect(x,-60,82,120,6,null);c.clip();
    const r=rng(713+sign);
    for(let j=0;j<3;j++){
      const v=x+27.35*j;
      rect(v,-59,27,118,1,j===1?'#70101b24':'#fff3ad08');
      if(j!==0){
        path([v,-59,v,58],null,'#6d2522',1.8);
        path([v+1.6,-59,v+1.6,58],null,'#ffb0847a',1.35);
      }
      for(let i=0;i<8;i++){
        const gx=v+4+r()*19,gy=-52+r()*87;
        curve(gx,gy,gx-1+r()*3,gy+11,gx+r()-.5,gy+12+21*r(),i%2?'#65222047':'#ffa17c44',.8+r()*.9);
      }
    }
    c.restore();
    for(let s of [-1,1]){
      rect(x+2,s*51-7,78,14,3,grad(0,s*51-7,0,s*51+7,'#ef9b7c','#d25642','#a2392f'),'#722623',1.9);
      path([x+5,s*51-5,x+76,s*51-5],null,'#ffd2a84d',1.5);
    }
    c.save();rect(x,-59,82,118,2,null);c.clip();knife();c.restore();
    rect(x+2,-59,78,118,4,null,'#ffc99078',1.6);
    path([0,-59,0,59],null,'#481915',3.3);
  }
  function hinge(s,d){
    c.save();c.scale(s,1);c.translate(84,d*33);
    rect(-14,-10,31,23,6,'#34191080');
    rect(-14,-12,31,22,6,grad(0,-11,0,11,'#e2dabe','#a29782','#534c45'),ink,2.8);
    rect(-8,-7,20,12,4,'#433c32',ink,1.6);
    rect(-4,-9,8,16,2,grad(-4,0,4,0,'#e4c698','#f3d7a7','#ac7854'),ink,1.7);
    c.restore();
  }
  // 292 design units span the 3.15-cell sprite. Use integral crop boundaries.
  c.scale(size/292,size/292);
  c.drawImage(plainFloor,-180,-180,360,360);
  rect(-95,-73,195,167,21,'#20150e83');
  slab(-96,-79,192,163,19,darkRed,4.6);
  slab(-96,-81,192,160,19,frameRed,3.9);
  rect(-85,-65,170,130,10,'#491c1b',ink,3.4);
  rect(-82,-62,164,124,8,grad(0,-62,0,62,'#160f0e','#382521','#221514'),ink,2);
  rect(-75,-54,150,106,8,'#170f0f','#402c23',2.2);
  for(let s of [-1,1])for(let d of [-1,1])bolt(s*70,d*71,4.6);
  for(let sign of [-1,1])for(let y of [-1,1])hinge(sign,y);
  function crop(name,x,w){
    const out=createCanvas(3*w,384);
    out.getContext('2d').drawImage(view,(x+146)*3,82*3,w*3,384,0,0,w*3,384);
    save(out,name);
  }
  if(!icon)crop('SlaughterOpen',-84,168);
  for(let sign of [-1,1])barnLeaf(sign);
  for(let sign of [-1,1])for(let y of [-1,1])hinge(sign,y);
  if(!icon){
    crop('SlaughterLeft',-84,84);
    crop('SlaughterRight',0,84);
  }
  save(view,icon?'SlaughterIcon':'Slaughter');
  if(!icon){
    // Char one leaf and its frame. The opposite door and the cleaver stay legible.
    const random=rng(8801);
    c.globalCompositeOperation='source-atop';
    function soot(x,y,r,weight){
      const g=c.createRadialGradient(x,y,0,x,y,r);
      g.addColorStop(0,'#100e12');
      g.addColorStop(.55,'#211b1b');
      g.addColorStop(.82,'#401c0f94');
      g.addColorStop(1,'#56291100');
      c.globalAlpha=weight;
      ellipse(x,y,r,r,g);
    }
    soot(-58,-32,116,.85);
    soot(-28,43,79,.74);
    soot(42,-56,58,.81);
    for(let i=0;i<70;i++){
      const x=-123+random()*161,y=-98+random()*151;
      if(x>26-y*.5)continue;
      soot(x,y,6+random()*22,.26+random()*.43);
    }
    c.globalAlpha=1;
    for(let i=0;i<170;i++){
      const x=-116+random()*148,y=-92+random()*144;
      if(x>5-y*.5)continue;
      const w=1+random()*5;
      path([x-w,y,x+w,y-w*.68,x+w*.62,y+w*.54,x,y+w*.5],i%3?'#100e11a0':'#a19a8540');
    }
    for(let side of [-1,1])for(let i=0;i<5;i++){
      const x=-44+random()*82,y=-32+random()*66,angle=PI*i*.21+.52;
      let points=[x,y];
      for(let j=1;j<6;j++)points.push(x+side*j*13*Math.cos(angle)+random()*9,y+side*j*13*Math.sin(angle)+random()*8);
      path(points,null,'#120f13',3.6);
      path(points.slice(0,6),null,'#d96b28b0',1.25);
    }
    save(view,'SlaughterScorched');
  }
}
function clamp(){
  const {view,c,ink,rect,grad,paint,bolt,save}=farmCanvas(384);
  c.scale(3,3);c.translate(-48,-48);
  const frameRed=['#ffbea1','#dd6551','#a63931','#6e2423'];
  for(const [col,w] of [[ink,18],['#6d665d',12],['#dad7bf',8]]){
    c.beginPath();c.moveTo(0,0);c.bezierCurveTo(50,3,73,26,59,79);paint(null,col,w);
  }
  c.save();c.translate(59,77);c.rotate(.19);
  rect(-13,-23,21,46,8,grad(-9,-20,9,22,...frameRed),ink,3.7);
  rect(-15,-20,7,40,3,'#4c3a2e',ink,2.2);c.restore();
  rect(-12,-10,25,22,8,grad(0,-11,0,15,...frameRed),ink,3);
  bolt(0,0,6);save(view,'SlaughterGrip');
}
// The middle finger hangs behind the animal and shows its inner side.
function finger(){
  const {view,c,ink,rect,grad,paint,bolt,save}=farmCanvas(384);
  c.scale(3,3);c.translate(0,-48);
  const frameRed=['#ffbea1','#dd6551','#a63931','#6e2423'];
  for(const [col,w] of [[ink,18],['#6d665d',12],['#dad7bf',8]]){
    c.beginPath();c.moveTo(0,0);c.lineTo(0,62);paint(null,col,w);
  }
  rect(-10,27,20,9,3,grad(0,27,0,37,...frameRed),ink,2.6);
  rect(-14,54,28,44,9,grad(0,54,0,98,...frameRed),ink,3.7);
  rect(-8.5,61,17,30,4,'#4c3a2e',ink,2.2);
  for(const y of [68,76,84]){c.beginPath();c.moveTo(-5,y);c.lineTo(5,y);paint(null,'#7a604c',2);}
  rect(-12,-10,24,22,8,grad(0,-11,0,15,...frameRed),ink,3);
  bolt(0,0,6);save(view,'SlaughterFinger');
}
render(876,false);
render(256,true);
clamp();
finger();
