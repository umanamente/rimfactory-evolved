// Run with Node and @napi-rs/canvas. The map sprite and flow mesh share a 112-unit cell.
const {createCanvas,Path2D} = require('@napi-rs/canvas');
const {readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');
const folder = join(__dirname, '../../Textures');
const {PI, sin, cos} = Math, half=PI/2, tau=PI*2, T=112;
const ink='#15191c',black='#0f1519';
const clamp=x=>Math.max(0,Math.min(1,x));
let g,dir;
function save(path,bytes){
  if(process.argv.includes('--check')){
    if(!bytes.equals(readFileSync(path)))throw Error('Out of date: '+path);
  }else writeFileSync(path,bytes);
}
function gradient(x0,y0,x1,y1,stops) {
  const z=g.createLinearGradient(x0,y0,x1,y1);
  stops.forEach(([n,f])=>z.addColorStop(n,f)); return z;
}
function fillStroke(fill,edge,lw=2) {
  if (fill) {g.fillStyle=fill;g.fill()}
  if (edge) {g.strokeStyle=edge;g.lineWidth=lw;g.stroke()}
}
function rect(x,y,dx,dy,r,f,k,lw) {
  g.beginPath();g.roundRect(x,y,dx,dy,r);fillStroke(f,k,lw);
}
function ellipse(x,y,dx,dy,f,k,lw) {
  g.beginPath();g.ellipse(x,y,dx,dy,0,0,tau);fillStroke(f,k,lw);
}
function disk(x,y,r,f,k,lw) {ellipse(x,y,r,r,f,k,lw)}
const satin=(y,r)=>gradient(0,y-r,0,y+r,[[0,'#777f7d'],[.22,'#c9cec0'],[.53,'#9fa7a0'],[.8,'#778181'],[1,'#404b50']]);
function drop(x,y,r,color) {
  g.beginPath();g.moveTo(x,y-r*1.38);
  g.bezierCurveTo(x+.22*r,y-.91*r,x+.85*r,y-.29*r,x+.85*r,y+.22*r);
  g.bezierCurveTo(x+.85*r,y+1.25*r,x-.85*r,y+1.25*r,x-.85*r,y+.22*r);
  g.bezierCurveTo(x-.85*r,y-.29*r,x-.23*r,y-.91*r,x,y-r*1.38);
  g.closePath();fillStroke(color);
}
function drum(){
  ellipse(3,20,51,41,'#14171c84');
  const shell=gradient(-49,0,49,0,[[0,'#6d3026'],[.18,'#be6042'],[.48,'#a14a33'],[.82,'#883527'],[1,'#5c2825']]);
  const rim=gradient(-48,0,48,0,[[0,'#495351'],[.25,'#a3a79c'],[.55,'#8d968e'],[1,'#475152']]);
  // The front face stays visible while the hose is aimed at a neighbour.
  rect(-48,-11,96,33,9,shell,ink,4.5);
  ellipse(0,17,48,36,rim,ink,4.5);
  ellipse(0,10,48,36,shell,ink,4);
  rect(-45.7,-12,91.4,24,3,shell);
  ellipse(0,-5,48,38,'#6d3027',ink,3.6);
  ellipse(0,-14,50,40,rim,ink,4.5);
  ellipse(0,-14,44,35,'#9e4432',ink,3.5);
  ellipse(0,-14,28,22,'#b6593d','#682f27',3.5);
  drop(0,-12,16,'#5c2c25');
  drop(0,-12,13.45,'#f5cd82');
}
function route(){
  const p=new Path2D();
  p.arc(0,0,38,-.74,-4.85,true);
  p.bezierCurveTo(30,34,28,0,58,0);
  return p;
}
const common=route(),extended=route();
extended.lineTo(90,0);
function tube(){return dir===1?extended:common}
function oriented(f){
  g.save();
  g.translate(0,-14);g.scale(1,.78);
  g.rotate(dir*half);
  f();g.restore();
}
function trace(p,breadth,co){
  g.lineWidth=breadth;g.strokeStyle=co;g.stroke(p);
}
function fixedHose(){
  const p=tube(),d=24;
  g.save();g.translate(2,6);oriented(()=>trace(p,d+1,'#10161b7c'));g.restore();
  oriented(()=>{
    disk(28.1,-25.6,14.5,'#778381',ink,3);
    trace(p,d,black);
    trace(p,d-7,'#455154');
  });
  const {length,at}=lines[dir],glassPath=new Path2D();
  glassPath.moveTo(...at(0));
  for(let n=1;n<length;n++)glassPath.lineTo(...at(n));
  glassPath.lineTo(...at(length));
  trace(glassPath,.222*T*.62+2.6,'#506065');
  trace(glassPath,.222*T*.62,'#1c252a');
}
function mouth(){
  oriented(()=>{
    if(dir===1)g.translate(32,0);
    const dy=14;
    rect(58,-dy+4,11,dy*2-8,3,'#697674',ink,4);
    rect(51,-dy,12,dy*2,3,satin(0,dy),ink,3.6);
  });
}
// Sample after projection to keep spacing uniform around the bends.
function measure(turn){
  const a=turn*half,c=Math.round(cos(a)),s=Math.round(sin(a));
  const xs=[],ys=[],ds=[];
  let length=0;
  const add=(x,y)=>{
    const u=x*c-y*s,v=-14+.78*(x*s+y*c),n=xs.length;
    if(n)length+=Math.hypot(u-xs[n-1],v-ys[n-1]);
    xs.push(u);ys.push(v);ds.push(length);
  };
  for(let j=0;j<=198;j++){
    const angle=-.74-4.11*j/198;
    add(38*cos(angle),38*sin(angle));
  }
  for(let j=1;j<=94;j++){
    const u=j/94,v=1-u;
    add(v**3*38*cos(-4.85)+3*v*v*u*30+3*v*u*u*28+u**3*58,
        v**3*38*sin(-4.85)+3*v*v*u*34);
  }
  if(turn===1)add(90,0);
  function at(d){
    let lo=0,hi=ds.length-1;
    while(hi-lo>1){
      const i=(lo+hi)>>1;
      if(ds[i]>d)hi=i;else lo=i;
    }
    const f=clamp((d-ds[lo])/(ds[hi]-ds[lo]));
    return [xs[lo]+(xs[hi]-xs[lo])*f,ys[lo]+(ys[hi]-ys[lo])*f];
  }
  return {length,at};
}
const lines=[0,1,2,3].map(measure);

// Store opposing vertices in cell coordinates and the distance along the full hose.
// The last sliver disappears under the metal coupling, including on the long south outlet.
function strip(turn){
  const {at,length}=lines[turn],end=length-(turn%2===0?9:7);
  const coords=[];
  for(let i=0;i<=64;i++){
    const d=end*i/64,[x,y]=at(d),[a,b]=at(d-1),[c,k]=at(d+1);
    const r=.111/Math.hypot(c-a,k-b);
    for(const side of [-1,1])
      coords.push(x/T-side*(k-b)*r,-y/T-side*(c-a)*r,d/length);
  }
  return coords;
}
function exportView(name,turn,icon=false){
  dir=turn;
  const canvas=createCanvas(256,256);
  g=canvas.getContext('2d');
  g.lineJoin=g.lineCap='round';
  g.translate(128,128);
  const scale=256/(icon?132:1.4*T);
  g.scale(scale,scale);
  if(icon)g.translate(-8,0);
  drum();
  fixedHose();
  if(icon){
    const {length,at}=lines[dir];
    for(const [start,end] of [[.10,.40],[.72,.93]]){
      const pulse=new Path2D();
      pulse.moveTo(...at(length*start));
      for(let i=start*length+1;i<=end*length;i++)pulse.lineTo(...at(i));
      trace(pulse,.222*T*.62,'#f6bf62');
    }
  }
  mouth();
  save(join(folder,'FuelingMachine'+name+'.png'),canvas.toBuffer('image/png'));
}

// Rot4 runs clockwise from north. The barrel stays upright in every view.
const mesh=[];
['north','east','south','west'].forEach((facing,i)=>{
  const turn=(i+3)%4;
  exportView('_'+facing,turn);
  mesh.push(...strip(turn));
});
const bytes=Buffer.alloc(mesh.length*4);
mesh.forEach((x,i)=>bytes.writeFloatLE(x,4*i));
save(join(__dirname,'../../Models/FuelHose.mesh'),bytes);
exportView('Icon',0,true);
