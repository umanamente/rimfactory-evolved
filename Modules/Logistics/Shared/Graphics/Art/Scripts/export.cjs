// Rebuild with Node and @napi-rs/canvas. All coordinates use a 112-unit cell.
const {createCanvas} = require('@napi-rs/canvas');
const {mkdirSync, readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');
const destinations = {
  "Arm1": "../../../../Pullers/Graphics/Textures/Arm1.png",
  "Arm2": "../../../../Pullers/Graphics/Textures/Arm2.png",
  "ArmClockwise": "../../../../Pullers/Graphics/Textures/ArmClockwise.png",
  "ArmCounter": "../../../../Pullers/Graphics/Textures/ArmCounter.png",
  "ArmHub": "../../../../Pullers/Graphics/Textures/ArmHub.png",
  "ArmPlatform": "../../../../Pullers/Graphics/Textures/ArmPlatform.png",
  "ArmSide": "../../../../Pullers/Graphics/Textures/ArmSide.png",
  "ArmThrough": "../../../../Pullers/Graphics/Textures/ArmThrough.png",
  "ArmWall": "../../../../Pullers/Graphics/Textures/ArmWall.png",
  "Belt1": "../../../../Conveyors/Graphics/Textures/Belt1.png",
  "Belt2": "../../../../Conveyors/Graphics/Textures/Belt2.png",
  "Belt3": "../../../../Conveyors/Graphics/Textures/Belt3.png",
  "ClawL": "../../../../Pullers/Graphics/Textures/ClawL.png",
  "ClawR": "../../../../Pullers/Graphics/Textures/ClawR.png",
  "Crosshead": "../../../../Pullers/Graphics/Textures/Crosshead.png",
  "Elbow": "../../../../Pullers/Graphics/Textures/Elbow.png",
  "Entrance": "../../../../Conveyors/Graphics/Textures/Entrance.png",
  "EntranceBase": "../../../../Conveyors/Graphics/Textures/EntranceBase.png",
  "EntranceLid": "../../../../Conveyors/Graphics/Textures/EntranceLid.png",
  "Exit": "../../../../Conveyors/Graphics/Textures/Exit.png",
  "ExitBase": "../../../../Conveyors/Graphics/Textures/ExitBase.png",
  "ExitLid": "../../../../Conveyors/Graphics/Textures/ExitLid.png",
  "ExtractionCommand": "../../../../Pullers/Graphics/Textures/ExtractionCommand.png",
  "ExtractionForbidden": "../../../../Pullers/Graphics/Textures/ExtractionForbidden.png",
  "ExtractionPortion": "../../../../Pullers/Graphics/Textures/ExtractionPortion.png",
  "ExtractionWork": "../../../../Pullers/Graphics/Textures/ExtractionWork.png",
  "FeedBase1": "../../../../Pullers/Graphics/Textures/FeedBase1.png",
  "FeedBase2": "../../../../Pullers/Graphics/Textures/FeedBase2.png",
  "FeedBoom": "../../../../Pullers/Graphics/Textures/FeedBoom.png",
  "FeedGrip": "../../../../Pullers/Graphics/Textures/FeedGrip.png",
  "FeedHub": "../../../../Pullers/Graphics/Textures/FeedHub.png",
  "Forearm": "../../../../Pullers/Graphics/Textures/Forearm.png",
  "Input": "../../Textures/Input.png",
  "Output": "../../Textures/Output.png",
  "Overlay": "../../Textures/Overlay.png",
  "Rotor": "../../../../Conveyors/Graphics/Textures/Rotor.png",
  "Shoulder": "../../../../Pullers/Graphics/Textures/Shoulder.png",
  "Slide": "../../Textures/Slide.png",
  "Slit": "../../Textures/Slit.png",
  "SnipL": "../../../../Pullers/Graphics/Textures/SnipL.png",
  "SnipR": "../../../../Pullers/Graphics/Textures/SnipR.png",
  "Table": "../../../../Conveyors/Graphics/Textures/Table.png",
  "TableBase": "../../../../Conveyors/Graphics/Textures/TableBase.png",
  "TakeBase1": "../../../../Pullers/Graphics/Textures/TakeBase1.png",
  "TakeBase2": "../../../../Pullers/Graphics/Textures/TakeBase2.png",
  "TakeBoom": "../../../../Pullers/Graphics/Textures/TakeBoom.png",
  "TakeGrip": "../../../../Pullers/Graphics/Textures/TakeGrip.png",
  "TakeHub": "../../../../Pullers/Graphics/Textures/TakeHub.png",
  "Tunnel": "../../../../Conveyors/Graphics/Textures/Tunnel.png",
  "TunnelTable": "../../../../Conveyors/Graphics/Textures/TunnelTable.png",
  "Wall": "../../../../Conveyors/Graphics/Textures/Wall.png",
  "WallTable": "../../../../Conveyors/Graphics/Textures/WallTable.png",
  "Wrist": "../../../../Pullers/Graphics/Textures/Wrist.png"
};
const check = process.argv.includes('--check');

const {sin,cos,PI} = Math, half=PI/2, tau=PI*2, ink='#15191c', black='#0f1519';
const col=x=>x;
let g;
function save(name,c) {
  if (!destinations[name]) throw Error('Unknown sprite: '+name);
  const path=join(__dirname,destinations[name]), bytes=c.toBuffer('image/png');
  if (!check) mkdirSync(require('node:path').dirname(path), {recursive:true});
  if(check) {
    if(!bytes.equals(readFileSync(path)))throw Error('Out of date: '+path);
  } else writeFileSync(path,bytes);
}
function init(c,scale) {
  g=c.getContext('2d');
  g.setTransform(scale,0,0,scale,c.width/2,c.height/2);
  g.lineJoin=g.lineCap='round';
}
function sprite(name,fn,span=112) {
  const c=createCanvas(2*span,2*span);
  init(c,2);
  fn();
  save(name,c);
}
function gradient(x0,y0,x1,y1,stops) {
  const z=g.createLinearGradient(x0,y0,x1,y1);
  stops.forEach(([n,f])=>z.addColorStop(n,col(f))); return z;
}
function fillStroke(fill,edge,lw=2) {
  if (fill) {g.fillStyle=col(fill);g.fill()}
  if (edge) {g.strokeStyle=col(edge);g.lineWidth=lw;g.stroke()}
}
function rect(x,y,dx,dy,r,f,k,lw) {
  g.beginPath();g.roundRect(x,y,dx,dy,r);fillStroke(f,k,lw);
}
function ellipse(x,y,dx,dy,f,k,lw) {
  g.beginPath();g.ellipse(x,y,dx,dy,0,0,tau);fillStroke(f,k,lw);
}
function disk(x,y,r,f,k,lw) {ellipse(x,y,r,r,f,k,lw)}
function poly(P,f,k,lw=2) {
  g.beginPath(); g.moveTo(P[0],P[1]);
  for(let i=2;i<P.length;i+=2)g.lineTo(P[i],P[i+1]);
  g.closePath();fillStroke(f,k,lw);
}
function line(P,k,lw=2) {
  g.beginPath();g.moveTo(P[0],P[1]);
  for(let i=2;i<P.length;i+=2)g.lineTo(P[i],P[i+1]);
  fillStroke(null,k,lw);
}
function arc(x,y,r,t,de,k,lw=2) {
  g.beginPath();g.arc(x,y,r,t,t+de);fillStroke(null,k,lw);
}
function blade(x,y,rx,ry,cut,f,k,lw) {
  poly([x-rx+cut,y-ry,x+rx-cut,y-ry,x+rx,y-ry+cut,x+rx,y+ry-cut,x+rx-cut,y+ry,x-rx+cut,y+ry,x-rx,y+ry-cut,x-rx,y-ry+cut],f,k,lw);
}
const directions=[[0,-1],[1,0],[0,1],[-1,0]];
function chevrons(n,bright) {
  const color=['#f5c253','#fa6457','#53bcff'][n];
  g.save();
  if(!bright)g.globalAlpha=[.23,.32,.25][n];
  for(let i=0;i<=n;i++) {
    const x=(i-n/2)*15;
    poly([x-10,-14,x-2,-14,x+9,0,x-2,14,x-10,14,x+1,0],color);
  }
  g.restore();
}
// Static construction icons. Runtime motion lives in the transit shaders.
function track(out,turn,tier,phase,icon=false) {
  const [x,y]=directions[out], [a,b]=directions[(out+turn+4)%4];
  function path(u) {
    if(!turn)return [x*(u-.5)*112,y*(u-.5)*112];
    if(u<0)return [a*(u-.5)*112,b*(u-.5)*112];
    if(u>1)return [x*(u-.5)*112,y*(u-.5)*112];
    return [56*(x*(1-cos(u*half))+a*(sin(u*half)-1)),56*(y*(1-cos(u*half))+b*(sin(u*half)-1))];
  }
  const steps=turn?32:1;
  const p=[];
  for(let j=-1;j<=steps+1;j++)p.push(...path(j/steps));
  g.save();g.lineCap='butt';
  g.save();g.translate(0,8);line(p,ink,95);line(p,'#45494b',87);g.restore();
  for(const [c,w] of [[ink,96],['#b3b4a9',88],['#747879',82],['#171b1f',76],['#292e32',68]])line(p,c,w);
  for(let i=-4;i<=5;i++){
    const u=i/3+phase;
    if(u<-.28||u>1.28)continue;
    const [cx,cy]=path(u);
    g.save();g.translate(cx,cy);
    g.rotate(out*half-half+turn*half*(1-Math.max(0,Math.min(1,u))));
    if(i%3===0)chevrons(tier,icon);
    else line(tier===2?[-8,-30,6,0,-8,30]:[0,-31,0,31],'#3b4145',9);
    g.restore();
  }
  g.restore();
}
for(let i=0;i<3;i++)sprite('Belt'+(i+1),()=>track(0,0,i,.5,true));
function slot() {
  rect(-54,-18,108,38,5,'#3a3e3c',ink,3);
  rect(-51,-13,102,25,2,'#181e20');
  line([-48,-7,48,-7],'#41494c',4);
  line([-48,15,48,15],'#a09e90',4);
}
sprite('Slit',slot);
function stone(){
  rect(-53,-50,106,103,4,'#666965',ink,5);
  rect(-53,-54,106,94,4,'#909087',ink,4);
  line([-47,36,-47,-48,46,-48],'#bcbbae',5);
}
sprite('Wall',()=>{stone();g.rotate(-half);slot();chevrons(0,true)});
sprite('Tunnel',()=>{
  rect(-56,-56,112,112,4,'#2b464f','#91dbe5',6);
  track(0,0,2,.5,true);
  line([-47,-48,-47,48,47,48,47,-48],'#88d4db',6);
});
sprite('Overlay',()=>{
  for(const d of [-1,1]){rect(d*52-3,-56,6,112,0,'#90d4df')}
});
function ramp(out,front) {
  g.save();g.rotate(-half);
  if(out)g.scale(-1,1);
  if(!front) {
    blade(0,4,53,50,9,'#363b3c',ink,5);
    blade(0,0,53,50,8,'#777e7b',ink,4.7);
    rect(-56,-35,97,70,0,'#22272a');
    for(const d of [-1,1]){g.save();g.scale(1,d);
      poly([-56,39,-7,29,12,46,-50,46],'#949c94',ink,3.5);
      g.restore();
    }
  }else{
    rect(-55,-35,44,70,0,gradient(-55,0,-11,0,[[0,'#11171b00'],[1,'#0b0d12d8']]));
    blade(18,4,36,50,8,'#4f5758',ink,4);
    blade(18,-5,36,48,8,'#bcbcb0',ink,4);
    line([-13,27,-13,-43,44,-43],'#dedbcb',3);
    blade(18,-9,27,28,5,'#343c3d',ink,3.3);
    rect(6,27,24,9,2,'#232c2d');
    g.translate(18,-9);if(out)g.scale(-1,-1);
    poly([-23,-20,-9,-20,10,0,20,-10,20,19,-9,19,1,10,-18,-9,-23,-9],'#d5b46f');
  }
  g.restore();
}
for(const out of [false,true]) {
  const key=out?'Exit':'Entrance';
  sprite(key+'Base',()=>ramp(out,false));
  sprite(key+'Lid',()=>ramp(out,true));
  sprite(key,()=>{ramp(out,false);ramp(out,true)});
}
function table() {
  blade(0,4,54,51,20,'#525e60',ink,5);
  blade(0,-2,53,51,20,'#737e7c',ink,5);
  disk(0,0,50,'#565f5f',ink,4);
  disk(0,0,44,'#181e21',ink,3);
}
function rotor(){
  disk(0,0,42,'#22292c',black,4);
  for(let x=-30;x<=30;x+=15){
    rect(x-5,-25,10,50,3,'#545e60','#191d1e',3);
    line([x-3,-22,x-3,22],'#89928c',3);
  }
  for(const d of [-1,1]){
    g.save();g.scale(1,d);
    poly([-36,24,36,24,29,36,15,42,-15,42,-29,36],'#916327',black,4);
    poly([-32,26,32,26,21,36,-21,36],'#dda954');
    line([-27,26,27,26],'#f2d493',3);g.restore();
  }
}
function socket(output){
  rect(-30,-56,60,19,1,'#292e32');
  for(const d of [-1,1]){
    g.save();g.scale(d,1);
    rect(29,-56,16,25,2,ink);
    if(output)poly([31,-35,37,-54,43,-35],'#e1b05d');
    else rect(32,-52,10,15,1,'#89b8a6');
    g.restore();
  }
}
sprite('TableBase',table);
sprite('Rotor',rotor);
sprite('Input',()=>socket(false));
sprite('Output',()=>socket(true));
for(const key of ['Table','TunnelTable','WallTable'])sprite(key,()=>{
  if(key==='WallTable')stone();
  if(key==='TunnelTable')rect(-55,-55,110,110,6,'#294545','#91dbe5',6);
  if(key!=='Table')g.scale(.78,.78);
  table();
  for(let i=0;i<4;i++){g.rotate(half);socket(i<2)}
  g.rotate(-half);rotor();
});
const amber=['#d5a352','#f5cd82'],jade=['#70b6a4','#a2d9c5'];
function base(C,tier){
  blade(0,4,52,51,15,'#484e4f',ink,5);
  blade(0,-3,52,50,15,'#90938b',ink,5);
  blade(0,-4,44,43,11,'#495458',ink,4);
  disk(0,-4,36,'#212b30',ink,4);
  disk(0,-4,30,'#515b5a','#8d9186',4);
  for(const s of [-1,1]){
    g.save();g.scale(s,1);
    poly([26,45,48,23,48,36,37,46],C[0],ink,3);
    if(tier===2)line([42,-21,42,-33,30,-43],'#d9d7c9',5);
    g.restore();
  }
}
function hub(C){
  disk(0,0,26,'#495353',ink,4);
  for(let i of [-1,1])arc(0,0,21,i*half-0.56,1.12,C[0],6);
  disk(0,0,16,'#20292e',ink,3);
  poly([-12,7,0,-10,12,7],C[1]);
}
function boom(C){
  line([-49,1,49,1],ink,28);line([-49,1,49,1],'#afb6ad',18);
  blade(-21,0,33,16,5,'#707978',ink,4);
  line([-42,-9,3,-9],'#b6bbb0',4);
  rect(1,-13,10,26,2,C[0],ink,3);
}
function fingers(C){
  rect(-39,-8,78,16,4,'#414b4e',ink,4);
  rect(-34,-4,68,6,2,'#abafa4');
  disk(0,0,12,'#5b6664',ink,3.5);
  for(const sign of [-1,1]){
    g.save();g.scale(sign,1);
    poly([27,-26,41,-26,46,-16,46,16,41,26,27,26,27,17,33,13,33,-13,27,-17],C[0],ink,3.4);
    line([38,-20,38,20],C[1],3);g.restore();
  }
}
for(const [key,C] of [['Feed',amber],['Take',jade]]) {
  for(const tier of [1,2])sprite(key+'Base'+tier,()=>base(C,tier));
  sprite(key+'Hub',()=>hub(C));
  sprite(key+'Boom',()=>boom(C));
  sprite(key+'Grip',()=>fingers(C));
}
require('../../../../Pullers/Graphics/Art/Scripts/Arms.cjs')({
  sprite, arc, rect, disk, line, poly, context: () => g,
});
