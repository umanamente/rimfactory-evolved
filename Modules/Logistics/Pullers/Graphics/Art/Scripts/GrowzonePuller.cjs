// Export the map facings and construction icon with Node and @napi-rs/canvas.
// The 112-unit cell includes an extra 5% margin on each side for the 1.1 draw size.
const {createCanvas}=require('@napi-rs/canvas');
const {readFileSync,writeFileSync}=require('node:fs');
const {join}=require('node:path');
const {PI,cos,sin}=Math,TAU=2*PI;
const ink='#151918',deep='#222c2c',gold='#dfad57';
let g,dir,active;

function grad(x,y,x1,y1,...list){
  const h=g.createLinearGradient(x,y,x1,y1);
  list.forEach((v,i)=>h.addColorStop(i/(list.length-1),v));return h;
}
function local(x,y,a,fn){g.save();g.translate(x,y);g.rotate(a);fn();g.restore()}

function paint(f,s,w=3){if(f){g.fillStyle=f;g.fill()}if(s){g.strokeStyle=s;g.lineWidth=w;g.stroke()}}
function path(a,f,s,w){
  g.beginPath();g.moveTo(a[0],a[1]);for(let i=2;i<a.length;i+=2)g.lineTo(a[i],a[i+1]);
  if(f)g.closePath();paint(f,s,w);
}
function line(a,s,w){path(a,null,s,w)}
function arc(x,y,r,a,b,s,w){g.beginPath();g.arc(x,y,r,a,b);paint(null,s,w)}
function sprout(x,y,s,col){
  local(x,y,0,()=>{
    g.scale(s,s);
    line([0,17,0,4,7,-5],col,4.8);
    g.beginPath();g.moveTo(0,4);g.quadraticCurveTo(-4,-14,21,-19);g.quadraticCurveTo(21,2,0,4);paint(col);
    g.beginPath();g.moveTo(0,8);g.quadraticCurveTo(-20,8,-21,-10);g.quadraticCurveTo(-2,-11,0,8);paint(col);
  });
}
// The flat intake rotates with the field. Project the front lip in screen space.
function facade(x,y,fn){
  local(x,y,0,()=>{g.scale(1,.90);g.rotate(dir*PI/2);fn()});
}
function casing(r,f,s,w){
  const left=-r-3,k=5;
  g.beginPath();
  g.moveTo(left,-r+k);g.quadraticCurveTo(left,-r,left+k,-r);
  g.lineTo(3,-r);g.arc(3,0,r,-PI/2,PI/2);
  g.lineTo(left+k,r);g.quadraticCurveTo(left,r,left,r-k);
  g.closePath();paint(f,s,w);
}
function sproutPad(icon){
  const a=dir*PI/2;
  const light=icon?'#c3ff9d':active?'#96ba72':'#536858';
  if(!icon)facade(3,11,()=>casing(48,'#14161559'));
  const edge=grad(-50,0,50,0,'#323b3d','#6c7975','#394142');
  facade(0,8,()=>casing(48,edge,ink,4.9));
  facade(0,2,()=>casing(48,edge,ink,4.9));
  facade(0,-5,()=>{
    const sx=sin(a),sy=cos(a);
    const metal=(...colors)=>grad(-48*sx,-48*sy,48*sx,48*sy,...colors);
    casing(48,metal('#b4bdad','#74817b','#4c5956'),ink,4.8);
    casing(39,deep,ink,3.3);
    casing(31,metal('#789c54','#486b3f','#324e37'),ink,3.2);
    // A continuous bar faces the growing zone, with two short arcs around the outlet.
    line([-42,-35,-42,35],ink,12);
    line([-42,-34,-42,34],light,7.3);
    for(const side of [-1,1]){
      const mid=side*1.01;
      arc(3,0,39,mid-.54,mid+.54,ink,10);
      arc(3,0,39,mid-.52,mid+.52,light,5.6);
    }
    path([28,-15,36,-15,49,0,36,15,28,15,38,0],active?gold:'#9aaba2',ink,2.9);
  });
  sprout(-3*cos(a),-5-2.7*sin(a),1.08,active?'#eef3d1':'#9ba88d');
}

function exportPad(name,rotation,enabled,icon=false){
  const canvas=createCanvas(256,256);
  g=canvas.getContext('2d');
  const scale=256/(icon?112:123.2);
  g.translate(128,128);
  g.scale(scale,scale);
  g.lineJoin=g.lineCap='round';
  dir=rotation;
  active=enabled;
  sproutPad(icon);
  const file=join(__dirname,'../../Textures',name+'.png');
  const bytes=canvas.toBuffer('image/png');
  if(process.argv.includes('--check')){
    if(!bytes.equals(readFileSync(file)))throw Error('Out of date: '+file);
  }else writeFileSync(file,bytes);
}
['east','south','west','north'].forEach((side,i)=>{
  exportPad('Growzone_'+side,i,false);
  exportPad('GrowzoneWorking_'+side,i,true);
});
exportPad('SproutPullerIcon',0,true,true);
