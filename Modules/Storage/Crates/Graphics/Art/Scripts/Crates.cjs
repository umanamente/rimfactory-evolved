// Run node Art/Storage/Crates.cjs [--check] with @napi-rs/canvas 0.1.100.
// Wood and chalk use 112 drawing units per tile.
const {createCanvas: canvas, Path2D, loadImage} = require('@napi-rs/canvas');
const {readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');
const {min,max,abs,sin,sqrt,floor,round}=Math;
const S=2, W=256*S, H=64*S;
function save(image,name) {
  const path=join(__dirname,'../../Textures',name+'.png');
  const png=image.toBuffer('image/png');
  if(process.argv.includes('--check')){
    if(!readFileSync(path).equals(png)) throw new Error('Stale texture: '+path);
  }else writeFileSync(path,png);
}

// Paths for individual hand-drawn numerals. Coordinates follow the boards.
const digits=[
  'M6.8 .3 C3.1 -.9 .3 5 .4 10.1 Q.4 16.7 4.6 16 C8.7 15.4 10.4 9.5 9.5 3.8 Q8.8 .1 5.6 .4',
  'M.3 5.3 Q3.5 3.1 6.9 -.1 Q6.5 7.2 5.9 15.9',
  'M.2 3.5 Q2.6 -.9 6 .3 C11.5 1.6 9.2 6.2 5.6 10 Q2.1 13.5 .2 16.2 Q5.2 15 10.5 15.7',
  'M.2 2.6 Q5.1 -1.6 9 .9 Q10.7 3.8 3.7 7.4 C14.5 6.7 8.9 19.6 -.3 14.8',
  'M6 .2 Q3.3 5.5 -.8 10.5 Q4.3 10.7 10.8 10 M8.4 4.6 Q7.9 8.6 7.9 16.5',
  'M9.2 .5 Q5.4 1 1.2 .7 L.6 7.6 C9 3.6 12 9.3 8.2 13.6 Q4.8 17.4 .1 15.2',
  'M8.4 .1 Q.3 3 .2 11.6 C.7 18.1 10.5 16.8 9.9 10.2 Q8.6 4.9 .6 9.3',
  'M0 1.1 Q5.3 .1 10 .4 Q6.1 6.4 3.2 16.4 M2 8.6 L8.7 7.9',
  'M4.9 7.7 C-3.5 4.2 2.8 -.5 6.7 .1 C11.7 1.2 9.1 5 5 7.7 C-8.5 15.7 9 19.2 10 12.9 Q10.1 10.2 4.9 7.7',
  'M9.3 4.6 Q8.5 -1.6 3.3 .8 C-3.8 5.1 1.6 11.9 8.9 6.6 Q8.9 11.6 3.6 16',
  'M8.5 -1.4 Q4.7 6.3 -.8 17.8'
].map(d=>new Path2D(d));
function randomSource(seed){
  return ()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296);
}

const clamp=x=>min(1,max(0,x));
const smooth=x=>{x=clamp(x);return x*x*(3-2*x)};
const field=new Float32Array(65536);
const seed=randomSource(51477);
for(let i=0;i<field.length;i++)field[i]=seed();
function noise(x,y){
  const i=floor(x),j=floor(y),a=x-i,b=y-j;
  const l=i&255,r=(i+1)&255,t=(j&255)<<8,m=((j+1)&255)<<8;
  return (1-b)*(field[l+t]*(1-a)+a*field[r+t])+b*(field[l+m]*(1-a)+a*field[r+m]);
}
// Generate albedo and an aligned surface map. The grain follows each individual plank.
function makeWood(h){
  const w=240*S,height=140*h*S,board=canvas(w,height);
  const c=board.getContext('2d'),pixels=c.createImageData(w,height),rgb=pixels.data;
  const data=new Uint8Array(W*H*4);
  const rnd=randomSource(54037*h);
  for(let j=0;j<height;j++)for(let i=0;i<w;i++){
    const x=(i+.5-w/2)/S,y=(j+.5-height/2)/S,Y=y/h;
    const ax=abs(x),p=(i+w*j)*4;
    let across=x,along=y,id=0,edge=0,shade=0,bevel=0,raised=0,cut=0;
    const rim=31.9,fx=abs(ax-77);
    const topDist=min(110.5-ax,(Y+65.8)*h,(rim-Y)*h,112-ax+min(Y+64,rim-Y)*.9);
    const onLid=topDist>0;
    if(!onLid){
      const faceD=min(109.8-ax,(Y-30)*h,(50.6-Y)*h);
      const foot=min(22-fx,(Y-48)*h,(55.7-Y)*h);
      if(max(faceD,foot)<=0)continue;
      if(faceD>=0){
        id=13;along=x;across=y;edge=faceD;
        shade=-15-20*clamp((37-Y)/5)-9*clamp((Y-46)/3);
        if(ax>85){id=14+(x>0);along=y;across=x;edge=min(edge,ax-85);shade+=8}
        else edge=min(edge,85-ax);
        if(Y<33.5||faceD<2.45)cut=1;
      }else{
        id=16;along=x;across=y;edge=foot;shade=-41;
        if(foot<2.15)cut=1;
      }
    }else{
      const inner=min(80-ax,(Y+51.7)*h,(18.4-Y)*h);
      if(inner>0){
        const diag=(Y+16.65-x*.435)*h;
        const inv=1/sqrt(1+.435*.435*h*h);
        const signed=(11.5*h-abs(diag))*inv;
        if(signed>0){
          id=8;across=diag*inv;along=(x+y*.435*h)*inv;
          shade=6-5*clamp(1-inner/4);raised=smooth((signed+.5)/4);
          edge=min(inner,signed);
          bevel=diag<0?1:-1;
        }else{
          const tx=x+1.1*(noise(x*.05,y*.04)-.5);
          let a=-80,b=-49;
          id=1;
          if(tx>=-49){a=-49;b=-18;id=2}
          if(tx>=-18){a=-18;b=12;id=3}
          if(tx>=12){a=12;b=49;id=4}
          if(tx>=49){a=49;b=80;id=5}
          edge=min(inner,min(tx-a,b-tx));
          bevel=tx-a<=b-tx?1:-1;
          shade=-8+(id===2?4:id===4?-3:0);
          shade-=17*clamp(1-inner/7);
          shade-=(diag>0?23:10)*clamp(1+signed/6);
          raised=(id===2?.13:id===3?-.22:id===4?.06:-.09);
        }
      }else{
        if(ax>80){
          id=x>0?9:10;edge=min(topDist-1.45,ax-80);shade=2;
          bevel=x<0?-1:1;
          if(topDist<6)bevel=x<0?1:-1;
        }else{
          id=Y<0?11:12;
          across=y;along=x;shade=Y<0?7:4;
          edge=min(80-ax,min(topDist-1.4,-inner));bevel=Y<0?-1:1;
          if(topDist<6)bevel=-bevel;
        }
        raised=.64;
      }
      if(topDist<2.65)cut=1;
    }
    const hash=id*23.7+13;
    let u=across+hash,v=along+hash*1.6;
    const knotX=id===1?-60:id===3?-6:id===5?66:id===10?-96:id===8?1:500;
    const knotY=id===3?-39*h:id===8?-46:id===10?6*h:9*h;
    const dx=across-knotX,dy=along-knotY;
    const knot=clamp(1-(dx*dx*.005+dy*dy*.00115));
    const bend=(noise(u*.085,v*.024)-.5)*4.2+(noise(u*.035,v*.017)-.5)*5.1;
    u+=bend+(dx>0?1:-1)*knot*knot*3.2;
    const fine=noise(u*1.42,v*.071);
    const fiber=noise(u*.39,v*.031);
    const paper=noise(u*2.7,v*.63);
    const dust=rnd();
    const streak=sin(u*1.42+fiber*4.7+.33*sin(v*.1));
    const pore=clamp(.57+(fine-.5)*.79+(paper-.5)*.35+streak*.18+(fiber-.5)*.32);
    let light=shade+(fiber-.5)*21+(fine-.5)*11+(paper-.5)*5+(dust-.5)*6;
    light+=7*streak+9*(noise(u*.104,v*.055)-.5);
    if(knot>0){
      const rad=sqrt(dx*dx+dy*dy*.26);
      light+=knot*(10*sin(rad*2.6+fiber*4)-27*clamp(1-rad/4));
    }
    const bevelWidth=id<6?2.4:3.1;
    light+=max(0,bevel)*22*clamp(1-abs(edge-1.58)/1.36);
    light-=max(0,-bevel)*12*clamp(1-abs(edge-1.6)/1.7);
    light-=(id<6?32:53)*clamp(1-edge/bevelWidth);
    light-=(id<6?16:22)*clamp(1-edge/.68);
    if(cut){rgb[p]=31;rgb[p+1]=24;rgb[p+2]=20}
    else{
      rgb[p]=(141+light);rgb[p+1]=(100+.842*light);rgb[p+2]=(67+.657*light);
    }
    rgb[p+3]=255;
    const sx=i-(w-W)/2,sy=j-(height-H)/2;
    if(sx>=0&&sx<W&&sy>=0&&sy<H){
      const cell=sy*W+sx,k=4*cell;
      const coverage=smooth((edge+.04)/(id===8?2.2:1.8));
      data[k]=round(255*pore);
      data[k+1]=round(255*coverage);
      data[k+2]=round(clamp(.32+.58*raised+.15*(fiber-.5)+.1*streak)*255);
      data[k+3]=round(255*clamp(.58*dust+.42*noise(x*1.38,y*1.38)));
    }
  }
  c.putImageData(pixels,0,0);
  c.setTransform(S,0,0,S,w/2,height/2);
  c.lineCap='round';c.lineJoin='round';
  function nail(x,y,r){
    c.beginPath();c.arc(x,y+.5,r*1.1,0,Math.PI*2);
    c.fillStyle='#dca86978';c.fill();
    c.beginPath();c.arc(x,y,r,0,Math.PI*2);c.fillStyle='#392b20e8';c.fill();
    c.beginPath();c.arc(x-.15,y-.4,r*.49,0,Math.PI*2);c.fillStyle='#a7967bb8';c.fill();
  }
  for(const sign of [-1,1]){
    for(const t of [-58.1,24.6]){nail(94*sign,t*h,1.88);nail(70*sign,t*h,1.29)}
    nail(70*sign,(sign*30.45-16.65)*h,1.6);
    nail(96*sign,41.2*h,1.48);
  }
  return {board,data};
}

const atlas=canvas(1024,512);
const ink=atlas.getContext('2d');
// Each digit occupies a 16 x 32 unit cell. Leave generous gutters for mipmaps.
// The second row uses thicker strokes for distant camera positions.
for(let row=0;row<2;row++){
  for(let n=0;n<digits.length;n++){
    const r=randomSource(34036+n*121);
    ink.save();
    ink.translate(n*64+32,row*128+64);
    ink.scale(4,4);
    ink.rotate((r()-.5)*.095);
    ink.transform(1,0,-.04-r()*.095,1,0,0);
    ink.translate(n===10?-4:-5,-8);
    ink.lineCap=ink.lineJoin='round';
    ink.strokeStyle='#fff2d5';
    ink.lineWidth=(row?2.74:2.18)+(r()-.5)*.2;
    ink.stroke(digits[n]);
    for(let j=0;j<6;j++){
      ink.save();
      ink.translate((r()-.5)*2,(r()-.5)*2);
      ink.lineWidth=.25+.65*r();
      ink.globalAlpha=.22+.24*r();
      ink.stroke(digits[n]);
      ink.restore();
    }
    ink.restore();
  }
}
for (const h of [1,2]) {
  const {board,data}=makeWood(h);
  const image=canvas(628,292*h);
  image.getContext('2d').drawImage(board,(image.width-board.width)/2,(image.height-board.height)/2);
  save(image,h===1?'WoodCrateSmall':'Wood_Crate6');
  // The dropdown puts every entry in a square. Keep the short lids distinct there.
  if(h===1){
    const icon=canvas(128,128);
    icon.getContext('2d').drawImage(board,12,28,104,72);
    save(icon,'WoodCrateSmallIcon');
  }
  // Alpha stays linear on both sRGB and linear material samplers.
  const mask=ink.createImageData(W*2,H);
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){
    const k=(y*W+x)*4,p=(y*2*W+x)*4;
    mask.data[p+3]=data[k+2];
    const grain=(data[k]/255-.5)*.36+(data[k+3]/255-.5)*.37;
    mask.data[p+4*W+3]=round(255*clamp((.88+grain)*(.06+.94*data[k+1]/255)));
  }
  ink.putImageData(mask,0,256+(h-1)*128);
}
save(atlas,'CrateChalk');

// Render the entire sheet before cropping so every panel shares the same scale.
async function sheet(name){
  const svg=await loadImage(join(__dirname,'../Sources', name+'.svg'));
  const image=canvas(svg.width,svg.height);
  image.getContext('2d').drawImage(svg,0,0);
  return image;
}

async function exportSteel(){
  // 50 SVG units per tile at 4 pixels per unit, including drawSize padding.
  // Graphic_Multi reuses north for south and mirrors east for west.
  const plates=await sheet('SteelCrate');
  function plate(name,x,y,w,h){
    const image=canvas(w*4,h*4);
    image.getContext('2d').drawImage(plates,-4*x,-4*y);
    save(image,name);
  }
  plate('Steel_Crate',0,0,140,130);
  plate('SteelCrateSmall_north',140,37.5,140,65);
  plate('SteelCrateSmall_east',280,0,65,140);

  // Both dropdown slots are square. Downsample each complete panel uniformly.
  const buttons=await sheet('SteelCrateIcon');
  function icon(name,x){
    const image=canvas(128,128);
    const c=image.getContext('2d');
    c.imageSmoothingQuality='high';
    c.drawImage(buttons,x,0,512,512,0,0,128,128);
    save(image,name);
  }
  icon('SteelCrateSmallIcon',0);
  icon('SteelCrateIcon',512);
}
exportSteel();
