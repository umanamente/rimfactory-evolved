// Source artwork for the three network stores. Run with Node and @napi-rs/canvas.
// Coordinates are in 40 units per tile, relative to the middle of the footprint.
const {createCanvas:surface, Path2D}=require('@napi-rs/canvas');
const {join}=require('node:path');
const {writeFileSync}=require('node:fs');
const save=(name,image)=>writeFileSync(join(__dirname,'../../Textures',name+'.png'),image.toBuffer('image/png'));
const {min,max,floor,round,PI,sin,cos}=Math;
const limit=x=>min(1,max(0,x));
const cache=new Map(),atlas=[];
const caps=[768,10000,512];
const palette=['#548dff','#81c1ed','#7cddcc','#97da86','#ecc077','#ee917e','#ec9ec5','#bfa4f5','#dedfd8'];
const defaults=[[4,2,5,7],[0],[1,7,4,5,3,8,2,6]].map(row=>row.map(i=>palette[i]));
let g,fx={frost:0,icicles:0,glow:0};
const hues=[
  {caseTop:'#8d9d91',caseEdge:'#53655d',side:'#3d4a47',lid:'#8eb49d',shine:'#bed1b6',face:'#668373',strap:'#435b55',mark:'#aed9c1'},
  {caseTop:'#7f8585',caseEdge:'#565f62',side:'#3f4749',lid:'#d0a361',shine:'#e0c48f',face:'#936d49',strap:'#664f3b',mark:'#edc789'},
  {caseTop:'#c5ceca',caseEdge:'#82989e',side:'#586d78',lid:'#a4d0e3',shine:'#e1efec',face:'#7f9faf',strap:'#52768a',mark:'#bae0ed'}
];
const ink='#181918',black='#0f1314',well='#242a2c',alert='#fa927c';
function grad(x,y,u,v,...colors){
  const z=g.createLinearGradient(x,y,u,v);colors.forEach((c,i)=>z.addColorStop(i/(colors.length-1),c));return z;
}
function style(fill,stroke,lw){
  if(fill){g.fillStyle=fill;g.fill()}
  if(stroke){g.strokeStyle=stroke;g.lineWidth=lw;g.stroke()}
}
function box(x,y,w,h,r,fill,stroke,lw=1.6){
  g.beginPath();g.roundRect(x,y,w,h,r);style(fill,stroke,lw);
}
function poly(a,fill,stroke,lw=1.6){
  g.beginPath();g.moveTo(a[0],a[1]);for(let i=2;i<a.length;i+=2)g.lineTo(a[i],a[i+1]);g.closePath();style(fill,stroke,lw);
}
function line(a,k,lw=1.6){
  g.beginPath();g.moveTo(a[0],a[1]);for(let i=2;i<a.length;i+=2)g.lineTo(a[i],a[i+1]);style(null,k,lw);
}
function bevel(x,y,w,h,r,fill,edge,lw=1.7){
  poly([x+r,y,x+w-r,y,x+w,y+r,x+w,y+h-r,x+w-r,y+h,x+r,y+h,x,y+h-r,x,y+r],fill,edge,lw);
}
function random(seed){return ()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296)}
const light=['#8bdbbc','#f2c477','#97ddf2'];
function bay(i){
  const w=55;
  return {x:-49+w/2,y:20.3-18.65*i,w,h:16.9};
}
function oval(x,y,rx,ry,fill,stroke,lw=1.5){
  g.beginPath();g.ellipse(x,y,rx,ry,0,0,2*PI);style(fill,stroke,lw);
}
function snow(x,y,r,c){
  g.save();g.translate(x,y);g.scale(r,r);
  for(let j=0;j<6;j++){
    g.rotate(PI/3);
    line([0,0,0,-8],c,1.65);line([-2,-6.1,0,-4.4,2,-6.1],c,1.2);
  }
  g.restore();
}
function texture(seed,n,x,y,w,h){
  const R=random(seed);
  g.save();g.globalCompositeOperation='source-atop';
  for(let i=0;i<n;i++){
    g.fillStyle=R()<.5?'#0005090e':'#fff5cd0a';
    g.fillRect(x+R()*w,y+R()*h,.24+R()*.88,.18+R()*.57);
  }
  g.restore();
}
function sheet(){
  const img=surface(520,520);
  g=img.getContext('2d');g.setTransform(4,0,0,4,260,260);g.lineCap=g.lineJoin='round';
  return img;
}
function frame(m){
  const img=sheet(),p=hues[m];
  bevel(-55,-52,110,108,4.5,p.side,black,2.9);
  box(-53.4,30,106.8,22.8,1.5,grad(0,30,0,52,p.side,'#242c2f'));
  bevel(-56,-55,112,90,4,grad(0,-55,0,36,p.caseTop,p.caseEdge),ink,2.5);
  line([-53.7,28,-53.7,-50,-51,-52.7,51,-52.7],'#f2f5db74',1.7);
  if(m===0)for(let i=0;i<4;i++){
    const {x,y,w,h}=bay(i);
    g.save();g.translate(x,y);
    box(-w/2,-h/2,w,h,2,grad(0,-h/2,0,h/2,'#15191a','#303738'),black,2.05);
    box(-w/2+1,-h/2+1,w-2,5,1,'#0c0e1194');
    line([-w/2+2,h/2+.85,w/2-2,h/2+.85],'#ecf4e925',1);
    g.restore();
  }
  line([-52.5,36.1,52.5,36.1],'#edf4dc3a',1);
  bevel(-13,36.5,26,12.5,2,p.caseEdge,ink,1.45);
  line([-8,41.8,8,41.8],ink,3.2);
  line([-8,44.3,8,44.3],'#fbf5db58',1);
  texture(348+m*17,9400,-55,-54,110,108);
  return img;
}
function mix(a,b,t){
  let value='#';
  for(let i=1;i<=5;i+=2){
    value+=round(parseInt(a.slice(i,i+2),16)*(1-t)+parseInt(b.slice(i,i+2),16)*t).toString(16).padStart(2,'0');
  }
  return value;
}
function paint(hex){
  const base=mix(hex,'#acb6ae',.16);
  return {lid:base,face:mix(base,'#263136',.31),strap:mix(base,'#19232a',.55),shine:mix(hex,'#f1f7e6',.48)};
}
function cargo(hex){
  if(cache.has(hex))return cache.get(hex);
  const prior=g,img=sheet(),p=paint(hex);
  const {w,h}=bay(0),l=-w/2+.6,r=-l,t=-h/2+.1,b=h/2-.8;
  const f=b-6.2;
  bevel(l,t,r-l,b-t,2.15,grad(l,t,r,b,p.face,p.strap),ink,1.65);
  bevel(l,t,r-l,f-t,2.1,grad(l,t,r*.58,f,p.lid,p.lid,p.face),ink,1.45);
  line([l+1.8,f-2,l+1.8,t+3,l+3.5,t+1.7,r-3,t+1.7],p.shine,1.34);
  const mid=(b+t)/2-.5;
  const length=14;
  box(-length/2,mid-1.6,length,5.3,1.35,well,ink,1.05);
  line([-length/2+2,mid+3.8,length/2-2,mid+3.8],p.shine,1);
  texture(1173,1180,l,t,r-l,b-t);
  g=prior;
  if(cache.size>24)cache.delete(cache.keys().next().value);
  cache.set(hex,img);return img;
}
function drawCargo(i,q,hex){
  if(q<=0)return;
  const {x,y,w,h}=bay(i);
  g.save();g.translate(x,y);
  box(-w/2,-h/2,w,h,2,null,null);g.clip();
  g.translate(w*(1-q),0);
  g.drawImage(cargo(hex),-65,-65,130,130);
  if(q<1){
    line([-w/2+1.85,-h/2+2,-w/2+1.85,h/2-2],paint(hex).shine,1.8);
  }
  g.restore();
}
function antenna(m){
  const p=hues[m],theta=-.51;
  g.save();g.translate(0,-48.8);
  bevel(-11.5,-5.5,23,9.5,2.4,p.side,black,1.85);
  oval(0,-4.4,9.1,3.6,p.caseTop,ink,1.65);
  line([0,-4.5,0,-13.5],black,7.8);line([0,-4.5,0,-13.5],p.caseTop,4.4);
  g.translate(0,-11.2);g.rotate(theta);
  g.beginPath();g.moveTo(3,-16.3);
  g.bezierCurveTo(-15.4,-14.6,-15.4,14.6,3,16.3);
  g.closePath();style(grad(0,-16,0,16,'#a9b3ac','#717b7b','#485356'),ink,2.1);
  oval(3,0,7.6,16.3,grad(-4,0,10,0,'#889599','#d0d4c9','#f3edda'),ink,1.95);
  oval(1.6,0,3.4,10.9,'#47585b5e');
  line([1,0,16.4,0],black,4.6);line([1,0,16.4,0],'#a4afae',1.9);
  oval(16.8,0,3.4,3.55,'#d0d2c4',ink,1.52);
  g.restore();
}
function mark(m,x,y,s,c,b){
  g.save();g.translate(x,y);g.scale(s,s);
  if(m===0){
    poly([-11,-6,0,-12.2,11,-6,0,.1],c,b,1.35);
    poly([-11,-6,0,.1,0,12.8,-11,6.4],c,b,1.35);
    poly([0,.1,11,-6,11,6.4,0,12.8],c,b,1.35);
    poly([.6,.6,10.3,-5,10.3,6, .6,11.6],'#10181b22');
  }else if(m===1){
    for(const cy of [-5.8,5.8]){
      box(-11,cy-5.3,22,10.6,1.2,c,b,1.2);
      box(-4,cy-2.5,8,2.8,.8,b);
    }
  }else snow(0,0,1.48,c);
  g.restore();
}
// Original condensed numerals. The display is also legible at map zoom.
const paths=[
  "M0 -6 Q-3.6 -6 -3.6 0 Q-3.6 6 0 6 Q3.6 6 3.6 0 Q3.6 -6 0 -6 Z",
  "M-2.8 -3.7 L.5 -6 V6 M-2.6 6 H3.4",
  "M-3.3 -3.3 Q-2.9 -6 0 -6 Q3.3 -6 3.3 -3 Q3.3 -.7 .5 1.2 L-3.4 5.8 H3.6",
  "M-3 -4 Q-1.8 -6 .1 -6 Q3.1 -6 3.1 -3 Q3.1 -.5 .1 -.4 Q3.5 -.4 3.5 2.9 Q3.5 6 .1 6 Q-2.6 6 -3.4 3.8",
  "M2 6 V-6 L-3.8 2.3 H3.9",
  "M3.2 -6 H-2.6 L-3 -.8 Q3.5 -3 3.5 2.1 Q3.5 6 -.1 6 Q-2.5 6 -3.3 4",
  "M2.9 -4.9 Q2 -6 .1 -6 Q-3.5 -6 -3.5 .7 Q-3.5 6 .2 6 Q3.5 6 3.5 2.3 Q3.5 -1.3 .2 -1.3 Q-2 -1.3 -3.4 .7",
  "M-3.5 -6 H3.6 Q-.5 0 -1.1 6",
  "M0 -.4 C-4.2 -.4 -4.2 -6 0 -6 C4.2 -6 4.2 -.4 0 -.4 C-4.7 -.4 -4.7 6 0 6 C4.7 6 4.7 -.4 0 -.4 Z",
  "M-2.9 4.9 Q-2 6 -.1 6 Q3.5 6 3.5 -.7 Q3.5 -6 -.2 -6 Q-3.5 -6 -3.5 -2.3 Q-3.5 1.3 -.2 1.3 Q2 1.3 3.4 -.7"
].map(p=>new Path2D(p));
function digit(i,x,y,color='#ffffff'){
  g.save();g.translate(x,y);g.strokeStyle=color;g.lineWidth=2.35;g.stroke(paths[i]);g.restore();
}
function readout(m,n,on){
  const p=hues[m],metal=['#abd3bd','#d6b77d','#d2e4e4'][m];
  g.save();g.translate(29,-8.2);
  bevel(-20,-36.3,40,73,4,p.side,ink,1.85);
  bevel(-19.5,-36.1,39,69.8,3.6,grad(-12,-33,18,25,metal,p.caseTop),ink,1.26);
  line([-17.4,-18,-17.4,-31.8,-15,-34,14,-34],'#fffde274',1.3);
  mark(m,0,-20,.93,['#2e5047','#634a2e','#365669'][m],metal);
  box(-17.9,-3,35.8,33.2,2.1,'#192124',black,1.65);
  if(on){
    line([-12.4,13.5,12.4,13.5],'#77807b',1.1);
    for(const [value,y,color] of [[n,5.7,'#f3f0dc'],[caps[m],21.7,light[m]]]){
      const digits=String(value);
      g.save();g.translate(0,y);g.scale(min(.72,32/(digits.length*11.4)),.75);
      for(let i=0;i<digits.length;i++)digit(+digits[i],(i-(digits.length-1)/2)*11.4,0,color);
      g.restore();
    }
  }
  g.restore();
}
function archive(q,hex){
  g.save();g.translate(-21.5,-8);
  bevel(-27.5,-36.5,55,73,3.7,'#434c4f',black,2.15);
  bevel(-25.7,-34.8,51.4,68.8,2.6,grad(0,-33,0,32,'#242929','#0f1314'),black,1.5);
  line([-23.7,33,23.7,33],'#728485',1.25);
  const seq=[1,5,3,6,0,4,7,2];
  const color=['',mix(hex,'#182737',.08),hex,mix(hex,'#e6efe5',.16),mix(hex,'#192433',.14),hex];
  for(let i=0;i<80;i++){
    const r=floor(i/8),c=seq[i%8],x=-23.35+c*5.97,y=24.9-r*6.08;
    const k=limit(q*80-i);
    box(x,y,4.85,4.85,.42,'#3b3d37');
    if(k>0){
      g.save();g.globalAlpha*=k;
      box(x,y,4.85,4.85,.42,color[1+(c*7+r*3+c*r)%5]);
      g.restore();
    }
  }
  poly([-24.9,-31.5,-22.5,-34,14,-34,-24.9,11],'#fbf6cf0a');
  g.restore();
}
function glow(x,y,a,b,c){
  g.save();g.translate(x,y);g.scale(a,b);
  const z=g.createRadialGradient(0,0,0,0,0,1);
  z.addColorStop(0,c);z.addColorStop(1,'#83defc00');
  box(-1,-1,2,2,0,z);g.restore();
}
function lockers(n,swatches){
  for(let r=0;r<4;r++){
    const y=31.9-r*16.11;
    line([-25,y,25,y],'#08131b',2.65);
    line([-25,y-.85,25,y-.85],'#88a4ae',1.25);
    for(let c=0;c<2;c++){
      const t=limit(n/64-(2*r+c)),x=c?1.27:-22.85;
      if(!t)continue;
      g.save();g.translate(x,y-15.67);
      box(-.5,.24,22.6,14.5,1.25,null,null);g.clip();
      g.translate(0,7.1*(1-t));
      const hue=swatches[(3-r)*2+c];
      const base=mix(hue,'#bcdaeb',.18),band=mix(hue,'#2b5062',.4);
      const lid=mix(base,'#e2f3f3',.60);
      bevel(0,.7,21.64,13.94,2.65,grad(0,2,0,14.6,lid,base,mix(base,'#294760',.24)),'#142d3d',1.4);
      poly([.9,4.8,3.25,1.26,18.5,1.26,20.9,4.8,17,4.4,14.7,5.7,13,4.8,6.3,4.8,5.4,6.1,3.65,4.8],mix(lid,'#f3fffa',.3));
      line([1.2,5,20.4,5],mix(base,'#2c485b',.38),.94);
      poly([8.9,1.08,12.9,1.08,13.1,14,8.55,14,8.55,4.7],band);
      line([1.4,6.2,1.4,11.35,3.6,13.25,18.25,13.25],'#1f485748',1.4);
      g.restore();
    }
  }
  line([0,-33,0,33],'#0c1f28',2.65);
  line([-.4,-33,-.4,32],'#7799a5',.96);
}
function fern(x,y,angle,length,width){
  g.save();g.translate(x,y);g.rotate(angle);
  line([0,0,length,0],'#dbf7fee0',width);
  for(let i=0;i<3;i++){
    const r=length*(.12+i*.226),b=length*(.31-.058*i);
    line([r+b*.83,-b*.88,r,0,r+b*.91,b*.84],'#e7f7fecf',width*.75);
    if(i===0&&length>10){
      line([r+b*.45,-b*.46,r+b*.9,-b*.43],'#e3f9ffcb',width*.58);
      line([r+b*.56,b*.51,r+b*1.02,b*.55],'#e3f9ffbb',width*.58);
    }
  }
  g.restore();
}
function hoarfrost(){
  const R=random(671);
  for(const [x,y,sx,sy,size] of [[-24.5,-33.4,1,1,1.12],[24.5,32.5,-1,-1,.9],[24.5,-33.4,-1,1,.73],[-24.5,32.5,1,-1,.52]]){
    const k=size*(.42+.345*fx.frost);
    g.save();g.translate(x,y);g.scale(sx*k,sy*k);
    glow(1,1,27,29,'#c0f1fff1');
    poly([0,0,21,0,14,2.3,11,2,12.6,4.66,7.4,4.05,7.8,7.65,4.3,6.3,4.7,11.9,2.5,10.3,2.2,17.5,0,22],'#caf0f5cf');
    fern(.4,1.7,.33,16,1.22);fern(0,3.2,.77,16.7,1.05);
    fern(.3,4.2,1.35,17.7,1.17);
    for(let i=0;i<48;i++){
      const a=R()*PI*.5,r=4+R()*15;
      oval(cos(a)*r,sin(a)*r,.14+.57*R(),.18+.6*R(),i%3?'#e6fbffaa':'#8fd8eeaa');
    }
    g.restore();
  }
  for(let i=0;i<4;i++){
    g.save();g.rotate(i*PI*.5);
    const x=i%2?-33:-24.7,w=i%2?24.5:33.3;
    const edge=[x,-w,x,w];
    for(let j=0;j<40;j++)edge.push(x+R()*1.9+.4,w-2*w*j/39);
    poly(edge,'#daf7fdc5');
    g.restore();
  }
}
function iceCap(x,y,width,h,seed,bites){
  g.save();g.translate(x,y);
  g.scale(1,.22+.78*fx.icicles);
  g.globalAlpha*=min(1,fx.icicles*4);
  const R=random(seed),side=[0,1.5,2,-1];
  for(let i=4;i<width-3;i+=4)side.push(i,-R()*2.56);
  side.push(width-2,-.7,width,1.54,width-.56,h-1.4);
  const lower=[];
  for(let i=width-1;i>1;i-=3.35)lower.push(i,h-1.35+R()*2.6);
  poly([...side,...lower,0,h-1],grad(0,-1,0,h,'#eef8f8','#d6f2f6','#7db5cb'),'#335666',1.41);
  for(const [cx,w,d] of bites){
    const t=h-.78;
    poly([cx-w/2-1.5,t-2.1,cx-w/2,t+1,cx-.72,t+d,cx+.68,t+d-.9,cx+w*.55,t+.45,cx+w/2+1.45,t-1.8],grad(cx-w*.5,0,cx+w*.5,0,'#d8fcfc','#abdae8','#5394b3'),'#426c7e',1.1);
    poly([cx-w*.56-1.4,t-2.22,cx+w*.63+1.4,t-2.28,cx+.9,t+.45,cx-.45,t+d-1.4,cx-w*.26,t+1.1],'#d1f3f8');
    line([cx-w*.37,t-1.82,cx-.76,t+d*.51],'#fffef2',1.08);
  }
  line([2.6,1.3,6.4,.04,width*.34,1.26,width*.68,.34,width-3,1.58],'#fbfced',1.33);
  g.restore();
}
function icicles(){
  iceCap(-55,-55,43,6.45,19,[[6,4.6,7.9],[13,6.4,12.5],[32,3.7,5.2]]);
  iceCap(29,-54.6,25.5,5.23,29,[[17.6,4.4,6.15]]);
  iceCap(-53.1,31.35,34.6,5,21,[[5.1,4.3,6.5],[12,5.9,11.45],[20.56,3.8,5.2]]);
  iceCap(26.7,32.2,26.3,4.25,24,[[8.6,3.6,4.5],[18.9,5.2,8.6]]);
}
function illumination(){
  box(-25,-34,50,68,0,grad(0,-33,0,25,'#4cbfe881','#2d91c13b','#2c80ab23'));
  for(const sign of [-1,1]){
    const x=22.8*sign;
    glow(x,-1,9,62,'#69eaffb3');
    line([x,-30.5,x,30.5],'#60d5ec',1.25);
  }
  glow(0,-34,38,17.3,'#8ffaffee');
  line([-20.5,-31.64,20.5,-31.64],'#defdff',2.2);
  for(const y of [-16.9,-.69,15.45,31.4]){
    line([-22,y,22,y],'#68d9f094',1.23);
  }
}
function inside(n,swatches){
  const rime=fx.frost,lit=fx.glow;
  g.save();g.translate(-21.5,-8);
  bevel(-27.5,-36.5,55,73,4,'#658493',black,2.25);
  bevel(-25.1,-34.2,50.2,67.4,2.1,grad(0,-33,0,33,'#111c25','#274652','#1d323b'),ink,1.5);
  g.save();
  box(-24.55,-33.5,49.1,66,2,null,null);g.clip();
  lockers(n,swatches);
  g.fillStyle=grad(-25,-33,19,33,'#c0f4ff32','#67bce017','#5399d115');
  g.fillRect(-25,-34,50,68);
  if(lit){
    g.save();g.globalAlpha*=lit;
    illumination();g.restore();
  }
  poly([-25,1,-25,-14,-9,-34,3,-34],'#d4f5ff32');
  poly([-25,13,-25,7,8,-34,13,-34],'#e1f8ff1c');
  if(rime){
    g.save();g.globalAlpha*=rime;
    hoarfrost();g.restore();
  }
  g.restore();
  line([-25.6,30,-25.6,-31.6,-23,-34.25,22.8,-34.25],'#f5fff781',1.2);
  line([-23.4,35,23.4,35],'#b2c8c8',1.2);
  if(lit){
    g.save();g.globalAlpha*=min(1,lit*1.02);
    glow(-1,-34,34,7.8,'#7cdefdae');
    glow(-24,1,6.65,49,'#7cdefd67');
    line([-20,-32.25,19,-32.25],'#bff8ff',1.34);g.restore();
  }
  g.restore();
}
function storage(m,swatches,amount,withAntenna=true){
  const cap=caps[m],n=round(cap*amount);
  bevel(-54,-42,112,106,5,'#0d0d1142');
  bevel(-53,-30,109,90,4,'#07091045');
  g.drawImage(atlas[m].frame,-65,-65,130,130);
  if(m===0){
    for(let i=3;i>=0;i--)drawCargo(i,limit(n*4/cap-i),swatches[3-i]);
  }else if(m===1)archive(n/cap,swatches[0]);
  else inside(n,swatches);
  readout(m,n,n>0);
  if(m===2&&fx.icicles)icicles();
  g.save();g.translate(0,-48.8);
  oval(2,1.2,15,4.9,'#0e141579');
  g.restore();
  if(withAntenna)antenna(m);
  if(n===cap)line([40,50,47.3,39.6],alert,3.2);
}

function begin(w,h,x,y,scale=4){
  const image=surface(w*scale,h*scale);
  g=image.getContext("2d");g.setTransform(scale,0,0,scale,x*scale,y*scale);g.lineJoin=g.lineCap="round";return image;
}
for(let m=0;m<3;m++)atlas.push({frame:frame(m)});
for(const [m,name] of ['CargoPlatform','ColdStorageUnit','CoolDSU'].entries()){
  const preview=begin(120,160,60,80);
  storage(m,defaults[m],0);
  save(name,preview);
  const body=begin(120,160,60,80);
  storage(m,defaults[m],0,false);
  save(name+'_Body',body);
  // Crop the raised part to x [-24,24], y [-80,-40] in footprint units.
  const raised=begin(48,40,24,80);
  antenna(m);
  save(name+'_Antenna',raised);
}
fx={frost:.66,icicles:.52,glow:.32};
for(const [m,name] of ['Digital','Archive','Refrigerated'].entries()){
  const icon=begin(144,144,72,82,2);
  storage(m,defaults[m],.89);
  save(name+'Icon',icon);
}
// The shader uses the unlit channels as the neutral ink and the red difference as tint.
const image=begin(256,256,0,0);
for(let i=0;i<10;i++)digit(i,8+16*i,10);
g.drawImage(cargo('#ff0000'),32-65,36-65,130,130);
g.save();g.translate(92,12);box(-25,15,25,20,0,null,null);g.clip();lockers(64,['#ff0000','#ff0000','#ff0000','#ff0000','#ff0000','#ff0000','#ff0000','#ff0000']);g.restore();
g.save();g.translate(105,-8);poly([1,38,-5,45,-1,45,-2,51,5.6,43,1,43,3,38],'#e7c981');g.restore();
g.save();g.translate(32,92);box(-24.55,-33.5,49.1,66,2,null,null);g.clip();hoarfrost();g.restore();
g.save();g.translate(96,92);box(-24.55,-33.5,49.1,66,2,null,null);g.clip();illumination();g.restore();
fx.icicles=1;
g.save();g.translate(192,88);icicles();g.restore();
save('StorageDisplay',image);
const action=begin(48,48,0,0,3);
for(let i=0;i<4;i++){
  const x=3+(i%2)*22,y=3+floor(i/2)*22;
  bevel(x,y,20,20,4,palette[[0,4,3,5][i]],ink,2);
  line([x+2,y+14,x+2,y+5,x+5,y+2,x+14,y+2],'#ffffff80',1.6);
}
save('Appearance',action);
