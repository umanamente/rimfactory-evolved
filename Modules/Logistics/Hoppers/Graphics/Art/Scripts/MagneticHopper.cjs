// Run with Node and @napi-rs/canvas. The shader uses the same 112-unit coordinate system.
const {createCanvas} = require('@napi-rs/canvas');
const {readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');
const {PI} = Math, TAU=PI*2, ink='#12191c';
const clamp=x=>Math.max(0,Math.min(1,x));
let g,rotation;

function grad(x,y,x2,y2,...stops){
  const h=g.createLinearGradient(x,y,x2,y2);
  stops.forEach((c,i)=>h.addColorStop(i/(stops.length-1),c));return h;
}
function fill(f,s,w=2){
  if(f){g.fillStyle=f;g.fill()}
  if(s){g.strokeStyle=s;g.lineWidth=w;g.stroke()}
}
function box(x,y,w,h,r,f,s,l){g.beginPath();g.roundRect(x,y,w,h,r);fill(f,s,l)}
function oval(x,y,w,h,f,s,l){g.beginPath();g.ellipse(x,y,w,h,0,0,TAU);fill(f,s,l)}
function local(x,y,angle,fn){
  g.save();g.translate(x,y);g.rotate(angle);fn();g.restore();
}
function arc(r,start,end,c,w){
  g.beginPath();g.arc(0,0,r,start,end);fill(null,c,w);
}
function alpha(f,fn){
  if(f<=0)return;
  g.save();g.globalAlpha*=clamp(f);fn();g.restore();
}
function glow(x,y,r,tint,opacity){
  alpha(opacity,()=>{
    const q=g.createRadialGradient(x,y,0,x,y,r);
    q.addColorStop(0,tint);q.addColorStop(1,tint+'00');
    oval(x,y,r,r,q);
  });
}
function emblem(charge){
  local(0,-1,.52+rotation*PI/2,()=>{
    const path=(y,stroke,w)=>{
      g.beginPath();g.moveTo(-15,-20+y);g.lineTo(-15,3+y);
      g.arc(0,3+y,15,PI,0,true);g.lineTo(15,-20+y);fill(null,stroke,w);
    };
    g.lineCap='butt';
    path(1.8,'#121b1d',19.5);
    path(0,'#22181a',17.5);
    path(0,grad(0,-9,0,24,'#de7054','#c84c37','#9e3020'),13.4);
    path(-.85,grad(0,-6,0,20,'#e97a59','#dd5840','#c4452e'),10);
    for(const x of [-15,15]){
      box(x-7.7,-21,15.4,12,1.2,'#d7dcd0','#242729',2.1);
      box(x-6.2,-20,12.4,3.1,.8,'#fff5d6');
      alpha(charge,()=>box(x-6.7,-20,13.4,10,1,'#bcfff1'));
      glow(x,-17,17,'#61f4de',charge*.43);
      glow(x,-20,8,'#ecfff8',charge*.77);
    }
  });
}
function platform(power){
  oval(3,13,53,43,'#0f121569');
  oval(0,9,51,43,'#283137',ink,4.4);
  box(-51,-5,102,14,2,grad(-51,0,51,0,'#202627','#485454','#5e6a6a','#3c4549','#222b2c'),ink,3);
  local(0,4,0,()=>{
    g.scale(1,.846);
    arc(50,.02,PI-.02,grad(-50,0,50,0,'#353e40','#64726f','#505a5a','#343c3e'),8);
    arc(54,.1,PI-.1,ink,2.7);
    arc(50,1.25,1.89,'#11191b',6);
    arc(50,1.34,1.8,'#78918d',2.8);
    alpha(power,()=>arc(50,1.34,1.8,'#a7f3db',3.25));
  });
  local(0,-5,0,()=>{
    g.scale(1,.858);
    oval(0,0,52,52,grad(0,-47,0,53,'#a3aaa1','#737e7d','#4a5559'),ink,4.2);
    arc(48.7,3.46,5.52,'#d4d9c7',2.4);
    oval(0,0,44,44,'#364144','#1a2125',2.5);
    oval(0,0,38,38,grad(0,-34,0,42,'#354145','#495759','#384448'),'#1a2223',2.9);
    arc(36,.45,2.52,'#64716c',1.6);
    for(let i=0;i<4;i++){
      const a=i*PI/2;
      const low=a-.47,high=a+.47;
      arc(43,low,high,'#121a1d',8.2);
      arc(43,low+.02,high-.02,'#51716f',4.9);

      if(power>0){
        alpha(power*.55,()=>arc(43,a-.42,a+.42,'#4bdccb',8));
        alpha(power,()=>arc(43,a-.42,a+.42,'#9bf1d8',4.9));
      }
    }
    emblem(power);
    alpha(power*.8,()=>{
      arc(35,-2.01,-1.07,'#9fe8d5',1.3);
      arc(35,1.13,2.04,'#9fe8d5',1.3);
    });
  });
}

function exportPad(name,dir,power){
  const canvas=createCanvas(256,256);
  g=canvas.getContext('2d');
  g.translate(128,128);
  g.scale(256/112,256/112);
  g.lineJoin=g.lineCap='round';
  rotation=dir;
  platform(power);
  const file=join(__dirname,'../../Textures',name+'.png');
  const bytes=canvas.toBuffer('image/png');
  if(process.argv.includes('--check')){
    if(!bytes.equals(readFileSync(file)))throw Error('Out of date: '+file);
  }else writeFileSync(file,bytes);
}
['north','east','south','west'].forEach((side,i)=>exportPad('vacuum_'+side,i,0));
exportPad('MagneticHopperIcon',0,.85);
