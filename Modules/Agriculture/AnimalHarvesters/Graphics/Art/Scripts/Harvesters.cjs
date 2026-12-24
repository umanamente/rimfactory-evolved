// Run with Node and @napi-rs/canvas. All farm stations use 139 design units per cell.
const farmCanvas = require('./Shearing.cjs');
const {PI, cos, sin, max} = Math;

function harvester(advanced, icon) {
  const size = icon ? 256 : 600;
  const {view,c,woodFloor,ink,rect,ellipse,grad,paint,path,bolt,curve,save} = farmCanvas(size,icon);
  const scale = size/(139*2.1);
  c.scale(scale,scale);
  c.drawImage(woodFloor,-180,-180,360,360);

  const steel=['#fff7d5','#bbbaab','#787973','#575755'];
  const honey=['#fff3a5','#dda349','#af5b29','#69331d'];
  const bronze=['#ffce8e','#d78247','#a4482a','#5b2c23'];
  const petrol=['#95d3cd','#387680','#274550','#1c3039'];
  const blue=['#bbe9f3','#62aace','#326c93','#1e4562'];
  const leaf=['#dce6a2','#95b66a','#5a833f','#3b5732'];
  const slate=['#778799','#434d63','#283243','#182534'];
  const light=['#e5ffff','#8cf1e8','#37bab8','#248187'];
  function slab(x,y,w,h,r,tones,edge=3.8){
    rect(x,y,w,h,r,grad(x,y,x,y+h,...tones),ink,edge);
    rect(x+4,y+4,w-8,h-8,max(1,r-3),null,'#ffffdc63',1.9);
    if(w>27)path([x+max(r,9),y+5,x+w-max(r,9),y+5],null,'#ffffd958',1.8);
  }
  function dial(x,y,r,pal,w=3.5){
    ellipse(x,y,r,r,grad(x-r*.31,y-r,x+r*.23,y+r,...pal),ink,w);
    c.beginPath();c.arc(x,y,r-4.3,-2.96,-.36);paint(null,'#fffdd18c',2.4);
    c.beginPath();c.arc(x,y,r-3.3,.18,2.94);paint(null,'#140d1958',2.8);
  }
  function chamfer(x,y,w,h,d,fill,stroke,width){
    path([x+d,y,x+w-d,y,x+w,y+d,x+w,y+h-d,x+w-d,y+h,x+d,y+h,x,y+h-d,x,y+d],fill,stroke,width);
  }
  function snipsMark(x,y,k,rotation){
    c.save();c.translate(x,y);c.scale(k,k);c.rotate(rotation);
    const pale='#fff6ce',outline='#473e2d';
    for(const pass of [0,1]){
      for(const sign of [-1,1]){
        c.save();c.scale(sign,1);c.rotate(.42);
        c.beginPath();c.moveTo(-3.8,14);c.lineTo(-5,-11);c.quadraticCurveTo(-3,-29,1,-38);
        c.quadraticCurveTo(5,-45,5,-35);c.lineTo(4,13);c.closePath();
        paint(pass?pale:outline,pass?null:outline,4);
        ellipse(-5.5,22,10.3,12.4,null,pass?pale:outline,pass?6:10.4);c.restore();
      }
    }
    ellipse(0,0,3.1,3.1,'#58594a');c.restore();
  }
  function dropMark(x,y,k,white=false){
    c.save();c.translate(x,y);c.scale(k,k);
    c.beginPath();c.moveTo(0,-34);
    c.bezierCurveTo(-4,-24,-24,-5,-24,8);
    c.ellipse(0,8,24,23,0,PI,0,true);
    c.bezierCurveTo(24,-5,4,-24,0,-34);c.closePath();
    paint(white?grad(0,-32,0,31,'#ffffff','#fff6d8','#dddeb9'):grad(0,-33,0,31,'#dbfeff','#72cef0','#3f9abb','#27628f'),white?'#293f4a':'#153a4b',3.5);
    curve(-13,8,-15,0,-6,-9,'#ffffffc7',4.2);c.restore();
  }
  function canMark(x,y,k){
    c.save();c.translate(x,y);c.scale(k,k);
    const nickel=grad(-28,0,28,0,'#727c76','#ffffec','#c0cbc7','#819395','#566466');
    rect(-16,-30,32,18,4,nickel,ink,3);
    rect(-25,-34,50,8,3,nickel,ink,3.4);
    rect(-29,-19,58,53,10,nickel,ink,3.4);
    rect(-28,-13,56,41,6,grad(0,-13,0,28,'#5c9bc5','#28567b'),'#26333d',2.4);
    dropMark(0,7,.55,true);
    rect(-29,28,58,7,3,nickel,ink,2.7);c.restore();
  }
  function inlay(x,y,w,color){
    rect(x-w/2,y-5,w,10,4,'#193033',ink,2.2);
    rect(x-w/2+3,y-2.7,w-6,5.4,2.6,color);
    path([x-w/2+6,y-1.5,x+w/2-6,y-1.5],null,'#ffffff75',1.5);
  }
  function port(x,y){
    c.save();c.translate(x,y);c.scale(Math.sign(x),1);
    rect(-14,-17,34,38,7,'#25191176');
    slab(-17,-18,35,35,8,advanced?steel:honey,3.1);
    rect(-10,-13,29,25,5,'#253030',ink,2.3);
    rect(-7,-10,10,19,3,grad(0,-11,0,10,'#768286','#404b4d','#1c2628'),ink,1.8);
    rect(4,-11,5.8,21,1.7,advanced?'#88e3db':'#e6aa5e',ink,1.7);
    c.restore();
  }
  function bracket(s){
    c.save();c.scale(s,1);
    chamfer(107,-52,24,151,7,grad(107,0,131,0,...steel),ink,3);
    rect(112,-43,14,135,5,'#27383c',ink,2);
    for (const y of [-33,79])bolt(119,y,4);
    rect(115,-19,8,84,3,grad(0,-18,0,63,...light),'#162b31',1.6);
    rect(117,-16,2.6,76,1,'#c9fff4');
    c.restore();
  }
  function duo(){
    slab(-95,-52,190,148,19,bronze);
    slab(-81,-36,162,112,14,steel,3);
    for(const s of [-1,1]){
      const x=39*s;
      slab(x-37,-32,74,103,14,s<0?leaf:blue,3.2);
      for(const y of [-41,85])bolt(s*65,y,4.4);
    }
    snipsMark(-39,22,icon?1.13:1.02,-.18);canMark(39,18,icon?1.1:.98);
    inlay(0,85,62,'#ffbc60');
  }
  function medallion(){
    chamfer(-102,-62,204,170,31,grad(0,-62,0,108,...slate),ink,4.4);
    for(const s of [-1,1])bracket(s);
    const oct=(r,y,s,edge,w)=>{
      const p=[];
      for(let i=0;i<8;i++){const a=(i+.5)*PI/4;p.push(r*cos(a),y+r*sin(a))}
      path(p,s,edge,w);
    };
    oct(95,19,grad(0,-70,0,106,...steel),ink,4.2);
    oct(86,19,grad(0,-61,0,100,...petrol),ink,3.9);
    dial(0,19,72,['#4d716c','#182c35','#0d1e28'],3.5);
    for(let q=0;q<4;q++){
      const a=q*PI/2;
      c.beginPath();c.arc(0,19,65,a-.65,a+.65);paint(null,'#7cfbed',6.4);
      bolt(80*cos(a+PI/4),19+80*sin(a+PI/4),4.5);
    }
    dial(0,19,57,['#567680','#304853','#22333e'],2.7);
    snipsMark(-21,20,icon?1.02:.94,-.17);dropMark(28,16,icon?.82:.75);
  }
  rect(-97,-35,196,149,22,'#2413066e');
  if(advanced)medallion();else duo();
  for(const s of [-1,1])for(const y of [0,57])port(s*94,y);
  save(view,(advanced?'HarvesterT3':'Harvester')+(icon?'Icon':''));
}
for(const advanced of [false,true])for(const icon of [false,true])harvester(advanced,icon);
