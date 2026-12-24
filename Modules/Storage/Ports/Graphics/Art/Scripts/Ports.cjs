// Port artwork. Run with Node and @napi-rs/canvas. The origin is the center of a 100-unit tile.
const {createCanvas:surf}=require('@napi-rs/canvas');
const {join}=require('node:path');
const {writeFileSync}=require('node:fs');
const {cos,sin,exp,PI}=Math;
const rim='#101215', ink='#141719', idle='#565e60';
let g;
function save(name,draw){
  const c=surf(512,512);
  g=c.getContext('2d');g.setTransform(5.12,0,0,5.12,256,256);
  g.lineCap='round';g.lineJoin='round';
  draw();
  const out=surf(256,256),ctx=out.getContext('2d');
  ctx.imageSmoothingQuality='high';ctx.drawImage(c,0,0,256,256);
  writeFileSync(join(__dirname,'../../Textures',name+'.png'),out.toBuffer('image/png'));
}
function rand(seed){return ()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)}
function paint(f,e,k=2){if(f){g.fillStyle=f;g.fill()}if(e){g.strokeStyle=e;g.lineWidth=k;g.stroke()}}
function rect(x,y,w,h,r,f,e,k){g.beginPath();g.roundRect(x,y,w,h,r);paint(f,e,k)}
function oval(x,y,w,h,f,e,k){g.beginPath();g.ellipse(x,y,w,h,0,0,2*PI);paint(f,e,k)}
function poly(p,f,e,k){g.beginPath();g.moveTo(p[0],p[1]);for(let i=2;i<p.length;i+=2)g.lineTo(p[i],p[i+1]);if(f)g.closePath();paint(f,e,k)}
function line(p,e,k){poly(p,null,e,k)}
function grad(y,b,...cs){const d=g.createLinearGradient(0,y,0,b);cs.forEach((c,i)=>d.addColorStop(i/(cs.length-1),c));return d}

function body(){
  rect(-48.2,-47.8,96.4,96,13.8,grad(27,48,'#9c9e9d','#737676'),rim,3.7);
  rect(-46.4,-46.1,92.8,79.1,12,grad(-46,33,'#fafaf5','#edede9','#dbdfdc'));
}
function marker(color,split){
  if(split){
    rect(-23.5,36.6,21,6.1,3,color);rect(2.5,36.6,21,6.1,3,color);
  }else rect(-23,36.6,46,6.1,3,color);
}
function mask(split){
  rect(-50,-50,100,100,0,'#000');
  marker('#f00',split);
}

// The small recessed insert remains visible on placement previews. In play
// its face is painted by the linked store, including the two-piece advanced band.
function band(split,color,frame=false){
  for(const x of split?[-29,2.2]:[-29]){
    const w=split?26.8:58;
    if(frame)rect(x-1.3,33.7,w+2.6,12,3.8,'#303638');
    rect(x,34.9,w,9.5,2.5,color);
    if(!frame)rect(x,34.9,w,9.5,2.5,grad(34.9,44.4,'#00000000','#00000000','#141b222e'));
  }
}
function housing(split){
  body();
  band(split,idle,true);
  marker('#fff',split);
}
const intake=['#883a9f','#d980ed'],outlet=['#285faa','#62a5ff'];
function glow(x,y,rx,ry,c,a){
  g.save();g.translate(x,y);g.scale(rx,ry);
  const d=g.createRadialGradient(0,0,0,0,0,1);
  d.addColorStop(0,c);d.addColorStop(.46,c+'a0');d.addColorStop(1,c+'00');
  g.globalAlpha*=a;rect(-1,-1,2,2,0,d);g.restore();
}
function well(colors){
  oval(0,-6,37.4,36.6,grad(-42,30,'#737675','#393e40'),rim,1.65);
  oval(0,-6,35.1,34.1,grad(-41,28,'#303033','#191a1d','#131418'));
  if(!colors)return;
  const [base,light]=colors;
  g.save();g.clip();
  glow(0,-9,46,36,base,.43);
  glow(0,-21,34,23,light,.23);
  glow(0,-27,26,10,light,.10);
  const shade=g.createRadialGradient(0,-2,18,0,-5.5,35.7);
  shade.addColorStop(0,'#0d101200');shade.addColorStop(.71,'#0d101200');shade.addColorStop(1,'#0a0e1294');
  rect(-36,-42,72,72,0,shade);
  g.restore();
}
function pointer(input){
  const y=-36.9, s=input?3.6:-3.6;
  const path=[-8.2,y-s,0,y+s,8.2,y-s];
  line(path,'#101419',7.8);
  line(path,input?'#e28af7':'#74b9ff',4.6);
}
// The cold port uses the freezer's blue glass and default light level. Bake the
// lighting behind the cargo so it never changes the color of the goods.
function chest(lit){
  rect(-48,-47.7,96,95.9,10.5,grad(28,47,'#a2a8a6','#72797b'),rim,3.65);
  rect(-46.25,-46,92.5,79.3,8.95,grad(-46,33,'#fafaf4','#edede9','#d3dcda'));
  line([-39,33,39,33],'#53606370',1.2);
  marker(lit?'#90deff':'#fff');
  rect(-42.5,-42.4,85,62,8.4,grad(-39,16,'#26373c','#465257','#839598'),'#10191d',1.8);
  cavity(lit);
  rect(-29,20.8,58,10.4,4.2,'#a3aeae');
  rect(-24.6,23.1,50,8,2.8,'#13232b65');
  rect(-25,21,50,8,2.9,grad(21,29,'#49565b','#26343a'),'#0e191f',1.9);
  line([-22,22.9,22,22.9],'#bcc7c8',1.4);
}
function windowPath(){
  g.beginPath();g.roundRect(-39,-39,78,55,5.6);
}
function cavity(lit){
  windowPath();
  paint(grad(-39,16,'#111c25','#274652','#1d323b'),'#131f24',1.5);
  if(!lit)return;
  g.save();g.clip();
  rect(-39,-39,78,55,0,grad(-39,16,'#c0f4ff32','#67bce017','#5399d115'));
  g.globalAlpha=.32;
  rect(-39,-39,78,55,0,grad(-39,16,'#4cbfe881','#2d91c13b','#2c80ab23'));
  for(const x of [-36,36]){
    glow(x,-12,12,52,'#69eaff',.7);
    line([x,-36,x,13],'#60d5ec',1.6);
  }
  glow(0,-39,58,15,'#8ffaff',.94);
  line([-29,-36,29,-36],'#defdff',2.6);
  g.restore();
}

// Frost accumulates in the corners. Keep the reflection away from the item.
function glass(){
  const rnd=rand(2024);
  g.save();windowPath();g.clip();
  poly([-39,-20,-24,-39,-14,-39,-39,-8],'#d4f5ff32');
  poly([-39,-3,-10,-39,-6,-39,-39,2],'#e1f8ff1c');
  for(let edge=0;edge<4;edge++){
    const length=edge%2?55:78;
    g.save();g.translate([-39,39,39,-39][edge],[-39,-39,16,16][edge]);g.rotate(edge*PI/2);
    const strength=[.48,.54,.83,.64][edge];
    const depth=t=>strength*(1.45+7*exp(-t*10)+9*exp(-(1-t)*9)+1.15*(1+cos(8*t+1.8*edge))
      +.6*sin(32*t+edge)+.48*cos(67*t));
    for(const [scale,color] of [[1.35,'#c8edff32'],[.94,'#dbf5ff5e'],[.56,'#f1fcff9e']]){
      g.beginPath();g.moveTo(0,-2);
      for(let p=0;p<=96;p++)g.lineTo(length*p/96,depth(p/96)*scale+rnd());
      g.lineTo(length,-2);g.closePath();paint(color);
    }
    for(let j=0;j<116;j++){
      const t=rnd(),r=rnd()*.9+.14;
      oval(t*length,depth(t)*(.45+rnd()*.97),r,r*.83,j%4?'#e2f9ffad':'#b1e7fca0');
    }
    g.restore();
  }
  rect(-38.4,-38.4,76.8,53.8,5,null,'#d4f9ff99',1.2);
  g.restore();
}

for(const [name,split,color] of [['IO_Port',false,intake],['IO_Advanced',true,outlet]]){
  save(name,()=>{housing(split);well()});
  save(name+'_m',()=>mask(split));
  save(name+'Icon',()=>{body();band(split,idle,true);well(color);pointer(!split)});
  save(split?'PortBandSplit':'PortBand',()=>band(split,'#fff'));
}
save('IO_Fridge',()=>chest(false));
save('IO_Fridge_m',()=>mask(false));
save('IO_FridgeIcon',()=>{chest(true);glass()});
save('PortGlass',glass);
save('PortCold',()=>cavity(true));
save('PortIntake',()=>well(intake));
save('PortOutlet',()=>well(outlet));
save('PortInMark',()=>pointer(true));
save('PortOutMark',()=>pointer(false));

// Matte white enamel appears only with cargo. The dark rim separates the tray
// from the body while keeping both the recess light and the stack in view.
function enamel(){
  return grad(-26,26,'#fcfcf7','#f2f2eb','#d4d8d6');
}
save('PortLift',()=>{
  oval(0,4,30,26,'#4a535a',ink,2);
  oval(0,0,30,26,enamel(),ink,2);
});
save('PortRectTray',()=>{
  rect(-32,-21,64,48,5,'#485a61','#16262c',2);
  rect(-32,-24,64,48,5,enamel(),'#16262c',2);
});

// The top rotates with the output cell. The front edge always faces the camera.
const arrowColor='#6489ae';
function arrow(c){
  line([-14,0,20,0],c,8);line([6,-14,20,0,6,14],c,8);
}
function pusher(angle,icon=false){
  if(icon){body();band(false,idle,true)}else housing(false);
  g.save();g.translate(0,-6);g.rotate(angle);
  rect(-34,-29,69,58,5,grad(-29,29,'#8a989e','#d0d6d5','#c5caca'));
  line([-14,0,20,0],'#28343e',12);line([6,-14,20,0,6,14],'#28343e',12);
  arrow(icon?arrowColor:'#697174');
  rect(-38,-12,10,24,3,'#586061',ink,2.2);
  g.restore();
}
function piston(){
  rect(-6,-22,11,44,3,'#545f5f',ink,2.6);
  rect(-4,-20,3.6,40,1.7,'#c2cbc8');
}
for(const [side,a] of [['east',0],['south',PI/2],['west',PI],['north',-PI/2]]){
  save('IO_Pusher_'+side,()=>pusher(a));
  save('IO_Pusher_'+side+'m',()=>mask(false));
}
save('IO_PusherIcon',()=>{pusher(0,true);g.translate(-30,-6);piston()});
save('PortArrow',()=>arrow(arrowColor));
save('PortPiston',piston);
save('PortRod',()=>{
  rect(-50,-7,100,14,2,'#535c5e',ink,2.3);
  rect(-50,-5,100,5,1,'#b8c5c3');
});
