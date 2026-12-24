// Run with Node and @napi-rs/canvas. Coordinates match the 292-unit slaughterhouse sprite.
const farmCanvas = require('../../../../AnimalHarvesters/Graphics/Art/Scripts/Shearing.cjs');
const {Path2D,createCanvas} = require('@napi-rs/canvas');
const {PI,sin,cos,pow,min,max} = Math, TAU=2*PI;
const clamp=x=>max(0,min(1,x));
const smooth=(a,b,t)=>{const x=clamp((t-a)/(b-a));return x*x*(3-2*x)};

function render(size,film){
  const {view,c,plainFloor,ink,rect,ellipse,grad,path,paint,bolt,curve,save,rng}=farmCanvas(size);
  function form(d,f,s,w){
    const p=new Path2D(d);
    c.fillStyle=f;c.fill(p);
    c.strokeStyle=s;c.lineWidth=w;c.stroke(p);
  }
  function slab(x,y,w,h,r,tones,edge=3.8){
    rect(x,y,w,h,r,grad(x,y,x,y+h,...tones),ink,edge);
    rect(x+4,y+4,w-8,h-8,max(1,r-3),null,'#ffffdc63',1.9);
    if(w>27)path([x+max(r,9),y+5,x+w-max(r,9),y+5],null,'#ffffd958',1.8);
  }
  const slot=(x,y,a,f)=>{
    c.save();c.translate(x,y);c.rotate(a);f();c.restore();
  };
  function knife(){
    slot(-5,-5,-.81,()=>{
      const cream='#fff0bf',shadow='#682420';
      form('M-51 -13 Q-55 -10 -52 -3 Q-50 -1 -46 -2 L-9 -3 L-7 -16 L-47 -16 Q-50 -16 -51 -13Z',cream,shadow,2.4);
      form('M-10 -21 H44 Q48 -21 48 -17 L48 15 Q47 19 44 19 Q25 24 -10 19 Q-14 18 -14 14 L-14 -17 Q-14 -21 -10 -21Z',cream,shadow,2.6);
      ellipse(38,-12,4.3,4.3,'#a1392c');
      ellipse(-42,-9,2.1,2.1,'#9f372c');
      curve(-8,13,15,17,42,12,'#d9916e',2.6);
    });
  }
  const iron=['#b1c1be','#738585','#445355','#283435'],rim=['#f4ead0','#b4b4a3','#757976','#404241'];
  const bronze=['#ffeeb4','#e7b565','#a66b36','#694026'],scarlet=['#f68a6b','#d44d39','#973529','#662820'];
  const slate=['#839b9d','#596d73','#38464b','#263237'],black='#19181a';
  function radial(x,y,r,...colors){
    const g=c.createRadialGradient(x,y,0,x,y,r);
    colors.forEach((s,i)=>g.addColorStop(i/(colors.length-1),s));return g;
  }
  function labelBlade(x,y,z){
    slot(x,y,0,()=>{c.scale(z,z);knife()});
  }
  function hazard(x,y,w,h){
    c.save();rect(x,y,w,h,2,grad(0,y,0,y+h,'#ffe697','#e7a137'),ink,1.9);c.clip();
    for(let a=x-14;a<x+w+14;a+=16)path([a,y,a+8,y,a+2,y+h,a-6,y+h],'#35302a');
    c.restore();
  }
  function deck(){
    c.drawImage(plainFloor,-180,-180,360,360);
    for(let a=0;a<4;a++){
      slot(0,0,a*PI/2,()=>{
        path([89,-137,137,-137,137,-90,121,-90,121,-117,89,-117,89,-137],
          grad(90,-138,122,-91,...iron),ink,3);
        path([92,-134,134,-134,134,-94],null,'#fffedb91',1.7);
        bolt(128,-127,4.5);
      });
    }
    rect(-119,-98,244,211,24,'#160e0ba3');
    slab(-115,-99,230,205,20,iron);
    slab(-111,-101,222,198,17,scarlet);
    slab(-98,-83,196,164,13,rim);
    for(let y of [-92,88])for(let x of [-88,88])bolt(x,y,4.8);
    c.save();rect(-94,-79,188,155,10,null,ink,4);c.clip();
    rect(-110,-110,220,220,0,radial(0,-17,114,'#100e10','#241e1d','#524038','#120e0f'));
    for(let y of [-1,1])for(let i=-3;i<=3;i++)slab(i*22-8,y*74-9,16,19,4,slate,2);
    c.restore();
    slab(-134,33,26,24,6,rim,3.3);
    ellipse(-124,45,7,7,'#322825',ink,2);
  }
  // The two windows are drawn together on one atlas frame. Keep the explosion
  // entirely behind the panes and stagger its second flash by four frames.
  const heat=(u)=>smooth(-.11,.11,u)*(1-smooth(.34,1.35,u));
  function flare(u){
    if(u<=-.21||u>=1.47)return;
    const expand=smooth(-.045,.245,u);
    const bright=smooth(-.06,.05,u)*(1-smooth(.09,.31,u));
    c.save();
    c.globalAlpha=smooth(-.21,-.005,u)*(1-smooth(.6,1.43,u));
    c.fillStyle=radial(0,0,20+expand*110,'#fff6b0','#ff952b','#f64c0d','#7b160acc','#35161700');c.fillRect(-115,-110,230,220);
    if(u>-.05){
      const r=rng(775);
      for(let j=0;j<18;j++){
        let theta=j*2.39996+u*.5;
        const dt=clamp((u+.05-r()*.10)/.31),radius=(j%3===0?67:47)*pow(dt,.68);
        let x=radius*cos(theta), y=.84*radius*sin(theta)-max(0,u-.28)*(11+r()*45);
        const size=(8+r()*25)*Math.sqrt(dt)*(1-.55*smooth(.49,1.16,u));
        if(size<.3)continue;
        const tint=j%3===0?'#ffaf20':'#ffda51';
        ellipse(x,y,size,size,radial(x,y,size,'#fff8bc',tint,'#fe6924','#ff400600'));
      }
      const mag=37*expand;
      const hot=pow(clamp(1-u/.56),.85);
      c.save();c.globalAlpha*=hot;
      const rad=mag+18;
      ellipse(0,0,rad,rad,radial(0,0,rad,'#fffdeb','#ffffc8','#ffcd47','#ff531000'));
      c.restore();
      if(bright>0){
        c.save();c.globalAlpha*=bright;
        c.beginPath();
        for(let i=0;i<26;i++){
          let a=i*PI/13+.35;
          let length=(i%2?25:49+r()*46)*(.3+.7*expand);
          if(i)c.lineTo(length*cos(a),length*sin(a));else c.moveTo(length*cos(a),length*sin(a));
        }
        c.closePath();paint('#fffde4');
        c.restore();
      }
      let front=clamp(u/.46);
      if(front>0&&front<1){
        c.save();c.globalAlpha*=1-front;
        ellipse(0,0,front*91,front*60,null,'#fff8ae',5-front*3);c.restore();
      }
      for(let i=0;i<38;i++){
        const a=i*2.39996,age=(r()*.32+max(0,u))%1.06;
        const d=age*(64+r()*93),x=d*cos(a),y=d*sin(a)-age*age*39;
        path([x*.86,y*.86,x,y],null,'#ffea8c',.9+r()*1.9);
      }
      if(u>.29){
        c.save();c.globalAlpha*=.83*smooth(.29,.8,u);
        for(let j=0;j<14;j++){
          const x=sin(j*5)*48,y=62-r()*60-58*(u-.29),s=16+r()*20;
          ellipse(x,y,s,s,radial(x,y,s,'#352629','#483636cb','#47352a00'));
        }c.restore();
      }
    }
    c.restore();
  }
  // Flat ink spots, a few satellites and short runs under the glass reflection.
  function bead(x,y,r,k=1,tilt=0){
    ellipse(x,y,r,r*k,'#d63332','#731627',min(r*.32,.55),tilt);
  }
  function blot(seed,x,y,size,age,dir){
    if(age<=0)return;
    const r=rng(seed),wet=smooth(0,.095,age),spread=(1-pow(1-clamp(age/.15),3));
    const fall=pow(clamp((age-.16)/2.8),1.44);
    c.save();c.translate(x,y);c.scale(size*dir,size);
    const red=grad(0,-12,0,12,'#e33534','#b61b29');
    for(let j=0;j<16;j++){
      const a=j*2.4-.3,rad=12+r()*24,start=.015+r()*.068;
      const p=clamp((age-start)/(.07+r()*.087)),dist=rad*(1-pow(1-p,2.8));
      const px=dist*cos(a)+dist*.21,py=dist*sin(a)*.81-dist*.22;
      const size=.49+pow(r(),2.4)*1.8;
      if(!p)continue;
      const drag=fall*(2+size*3);
      if(size>1.4&&drag>1.9)curve(px,py,px+.5,py+drag*.4,px,py+drag,'#a91321cc',size*.8);
      bead(px,py+drag,size*min(1,p*5),1.25+(1-p)*1.3,a-PI*.5);
    }
    c.save();c.scale(wet,wet);
    const tilt=(seed%19)*.17-.84;
    for(let j=0;j<9;j++){
      const a=TAU*j/9+tilt+(r()-.5)*.61;
      const len=(9+15*r()**2+max(0,-sin(a))*5)*spread;
      const bend=7*r()-3.5,w=1.3+2.2*r(),tip=.5+1.46*r();
      slot(0,0,a,()=>{
        c.beginPath();c.moveTo(3,-w*1.6);
        c.bezierCurveTo(len*.66,-w*.75,len*.52,bend-tip*.3,len,bend-tip*.77);
        c.quadraticCurveTo(len+2*tip,bend,len,bend+tip*.93);
        c.bezierCurveTo(len*.52,bend+tip*.18,len*.6,w*.62,3,w*1.8);
        c.closePath();paint(red,'#620e1ca3',.45);
        if(tip>1.35)bead(len,bend,tip);
      });
    }
    const lobes=[];
    for(let j=0;j<17;j++){
      const a=j*TAU/17,rr=6+7*r();
      lobes.push([cos(a)*rr,sin(a)*rr*.89]);
    }
    c.beginPath();
    for(let j=0;j<=17;j++){
      const a=lobes[j%17],b=lobes[(j+1)%17],x=(a[0]+b[0])*.5,y=(a[1]+b[1])*.5;
      if(!j)c.moveTo(x,y);else c.quadraticCurveTo(a[0],a[1],x,y);
    }
    c.closePath();paint(red);
    curve(-6,-5,-2,-9,4,-7,'#ff877469',1.22);
    curve(1,4,6,4,7,1,'#67091c7a',1.3);
    c.restore();
    for(let [dx,offset,amount,width] of [[-5,.17,14+8*r(),1.12],[1,.06,23+6*r(),1.67],[6,.34,8+10*r(),.98]]){
      if(age<offset)continue;
      let p=clamp((age-offset)/1.98),len=amount*pow(p,.84);
      let tail=dx+sin(p*5+dx)*.83;
      c.beginPath();c.moveTo(dx-1.88*width,3);
      c.bezierCurveTo(dx-width,6,tail-width,7+len*.74,tail-width,7+len);
      c.lineTo(tail+width,7+len);
      c.bezierCurveTo(tail+width,7+len*.68,dx+width,7,dx+2*width,3);
      c.closePath();paint(grad(0,3,0,9+len,'#b80f1d','#c21823','#911324'));
      bead(tail,7+len,width*1.22,1.34);
    }
    c.restore();
  }
  function inside(side,u){
    if(u<0)return;
    c.save();
    c.globalAlpha*=1-smooth(1.26,1.60,u);
    if(side<0){
      blot(981,3,-7,1.08,u,-1);
      blot(439,-13,11,.41,u-.055,-1);
      blot(391,16,5,.54,u-.801,-1);
    }else{
      blot(62,-16,9,.60,u-.047,1);
      blot(15,9,-14,.38,u-.075,1);
      blot(941,2,-6,1.02,u-.76,1);
    }
    c.restore();
  }
  function fumes(side,u){
    if(u<-.15)return;
    c.save();
    c.globalAlpha=.95*smooth(-.15,.33,u)*(1-smooth(.91,1.55,u));
    const r=rng(side<0?709:212);
    for(let j=0;j<22;j++){
      const age=(u*.67+r()+1)%1;
      const x=(r()-.5)*54+sin(7*age+j)*8,y=42-age*90;
      const size=15+age*14+r()*8;
      ellipse(x,y,size,size,radial(x,y,size,'#e3fb7dcc','#9ac740ab','#86aa3b00'));
    }
    c.restore();
  }
  function pane(x,u){
    const y=-31,w=46,h=62,r=6;
    const explosive=film==='Blast';
    if(!film)slab(x-6,y-6,w+12,h+12,r+6,iron,3.2);
    rect(x,y,w,h,r,grad(x,y,x+w*.4,y+h,'#131c20','#273a40','#39545a','#193137'),black,3.5);
    c.save();c.clip();
    c.save();c.translate(x+w/2,y+h/2);
    if(explosive){c.scale(.72,.68);flare(u-(x>0?.19:0))}
    else if(film==='Gas')fumes(x>0?1:-1,u);
    else inside(x>0?1:-1,u);
    c.restore();
    if(explosive)c.globalAlpha*=1-.78*heat(u);
    path([x+w*.05,y+h,x+w*.38,y,x+w*.54,y,x+w*.21,y+h],'#d9f7e734');
    path([x+w*.26,y+h,x+w*.59,y,x+w*.635,y,x+w*.305,y+h],'#d9f7e725');
    curve(x+4,y+8,x+w*.45,y+2,x+w-4,y+6,'#daf7ec59',2);
    c.restore();
    rect(x+1,y+1,w-2,h-2,r-1,null,'#0d141884',2.2);
    const light=explosive?heat(u-(x>0?.19:0)):0;
    if(light>0){
      c.save();c.globalAlpha*=light;
      rect(x-1,y-1,w+2,h+2,r+1,null,'#ff9b29',3);
      rect(x-5,y-5,w+10,h+10,r+5,null,'#ff702069',6);c.restore();
    }
  }
  function gate(){
    for(const side of [-1,1]){
      c.save();
      rect(side<0?-95:0,-81,95,161,5);c.clip();
      slab(-94,-78,188,154,9,scarlet,3.3);
      for(let sign of [-1,1]){
        slab(67*sign-11,-74,22,146,4,rim,2.6);
        for(let y of [-57,57])bolt(sign*67,y,4.6);
      }
      pane(side*30-23,-2);
      labelBlade(0,-56,.44);
      hazard(-37,51,74,12);
      path([0,-78,0,77],null,black,4);
      path([2,-75,2,74],null,'#ede5b74a',1.5);
      c.restore();
    }
  }
  // 8 columns x 5 rows, 20 frames per second over two seconds of processing.
  if(film){
    const sheet=createCanvas(2048,800);
    const atlas=sheet.getContext('2d');
    for(let i=0;i<40;i++){
      c.setTransform(2,0,0,2,128,80);
      c.clearRect(-64,-40,128,80);
      for(const side of [-1,1])pane(side*30-23,i/20-.35);
      atlas.drawImage(view,0,0,256,160,(i%8)*256,Math.floor(i/8)*160,256,160);
    }
    save(sheet,'Bolt'+film);
    return;
  }
  function crop(name,x,y,w,h){
    const image=createCanvas(w*3,h*3);
    image.getContext('2d').drawImage(view,(x+146)*3,(y+146)*3,w*3,h*3,0,0,w*3,h*3);
    save(image,'Bolt'+name);
  }
  c.scale(size/292,size/292);
  deck();
  if(size===876)crop('Open',-95,-81,190,162);
  gate();
  if(size===876){
    crop('Left',-95,-81,95,162);
    crop('Right',0,-81,95,162);
  }
  for(let y of [-39,39])for(const sign of [-1,1])slot(sign*101,y,0,()=>{
    c.scale(sign,1);
    slab(-12,-8,30,16,4,bronze,2.8);
    slab(-6,-13,23,26,5,iron,3);
    bolt(6,0,4.4);
  });
  save(view,size===876?'Bolt':'BoltIcon');
  if(size===876){
    c.clearRect(-146,-146,292,292);
    slab(-15,-8,30,16,4,bronze,2.8);
    crop('Bar',-17,-10,34,20);
  }
}
render(876);
render(256);
render(256,'Blast');
render(256,'Gas');
render(256,'Spots');
