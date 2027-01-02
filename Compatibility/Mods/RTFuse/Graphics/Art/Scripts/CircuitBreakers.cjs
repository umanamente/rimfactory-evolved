// Circuit breaker sprites for RT Fuse. Run with Node and @napi-rs/canvas.
// The motion atlas has 15 opening frames, two warning states and 23 reset frames.
const { createCanvas, Path2D } = require('@napi-rs/canvas');
const fs = require('node:fs');
const path = require('node:path');
const output = path.resolve(__dirname, '../../Textures');
const {sin,cos,PI,min,max,pow,exp,round} = Math;
const K=1.5;
const canvas=createCanvas(1440*K,760*K);
const g=canvas.getContext('2d');
g.scale(K,K);g.lineJoin="round";g.lineCap="round";
const clamp = x=>max(0,min(x,1)), smooth = t=>(t=clamp(t),t*t*(3-2*t)), mix=(a,b,x)=>a+(b-a)*x;
const blend = (a,b,f)=>'#'+a.match(/../g).map((c,i)=>round(mix(parseInt(c,16),parseInt(b.slice(i*2,i*2+2),16),clamp(f))).toString(16).padStart(2,'0')).join('');
const ink='#12151a', shade='#25282c';
const gradient=(x1,y1,x2,y2,...colors)=>{const gr=g.createLinearGradient(x1,y1,x2,y2);colors.forEach((a,i)=>gr.addColorStop(i/(colors.length-1),a));return gr};
const vertical=(y,h,...colors)=>gradient(0,y,0,y+h,...colors);
function draw(p,c,s=null,w=1){
  if(typeof p==='string')p=new Path2D(p);
  if(c){g.fillStyle=c;g.fill(p)}
  if(s){g.strokeStyle=s;g.lineWidth=w;g.stroke(p)}
  return p
}
function poly(ps,c,s,w){
  let p=new Path2D();ps.forEach(([x,y],i)=>i?p.lineTo(x,y):p.moveTo(x,y));p.closePath();
  return draw(p,c,s,w)
}
function ellipse(x,y,rx,ry,c,s,w){
  const p=new Path2D();p.ellipse(x,y,rx,ry,0,0,PI*2);return draw(p,c,s,w)
}
function rect(x,y,w,h,r,c,s,b){
  const p = new Path2D();p.roundRect(x,y,w,h,r);return draw(p,c,s,b)
}
function line(ps,c,w){
  const p=new Path2D();ps.forEach(([x,y],i)=>i?p.lineTo(x,y):p.moveTo(x,y));draw(p,null,c,w)
}
function glow(x,y,r,hex,amount=1,sy=1) {
  if(amount<=0)return;
  g.save();g.translate(x,y);g.scale(1,sy);g.globalAlpha*=clamp(amount);
  const grad=g.createRadialGradient(0,0,0,0,0,r);
  grad.addColorStop(0,hex+'ff');grad.addColorStop(.32,hex+'92');grad.addColorStop(.7,hex+'29');grad.addColorStop(1,hex+'00');
  g.fillStyle=grad;g.fillRect(-r,-r,2*r,2*r);g.restore();
}
const A={
 x:206,end:554, ys:[310], r:44,h:35,d:24, led:[128,489],
 body:'M74 263 C74 227 106 195 141 195 H223 C253 195 272 210 295 233 Q304 243 318 243 H444 Q460 243 469 233 C489 212 513 195 537 195 H620 C655 195 686 226 686 263 V510 Q686 537 658 537 H102 Q74 537 74 510 Z',
 bed:'M105 345 C105 289 151 248 207 248 C252 248 270 270 296 286 Q301 290 313 290 H447 Q459 290 465 286 C494 263 511 248 554 248 C607 248 655 287 655 345 C655 402 608 446 554 446 C508 446 486 423 470 413 Q464 407 454 407 H306 Q296 407 290 413 C265 434 243 446 207 446 C148 446 105 403 105 345 Z',
 face:[74,686,470],name:'Breaker30k',cx:380
};
const B={
 x:912,end:1238,ys:[252,380], r:34,h:28,d:21,led:[824,491],
 body:'M769 232 C769 197 796 172 830 172 Q853 172 872 186 H1278 Q1298 172 1321 172 C1351 172 1380 199 1380 231 Q1380 256 1363 274 V411 Q1380 430 1380 450 V510 Q1380 537 1353 537 H797 Q769 537 769 510 V450 Q769 425 787 411 V274 Q769 256 769 232 Z',
 bed:'M802 287 C802 245 841 208 901 208 Q944 208 962 230 Q968 236 978 236 H1172 Q1183 236 1188 230 Q1213 208 1249 208 C1307 208 1348 241 1348 287 Q1348 320 1329 338 Q1321 346 1328 355 C1341 370 1348 385 1348 400 C1348 443 1309 466 1247 466 Q1206 466 1181 443 Q1175 437 1164 437 H986 Q975 437 969 443 Q947 466 903 466 C844 466 802 443 802 400 C802 385 809 370 822 355 Q829 346 821 338 Q802 320 802 287 Z',
 face:[769,1380,476],name:'Breaker300k',cx:1075
};
// The same breakers with their long side towards the camera. The front face stays below.
const VA={xs:[204.5],top:200,bottom:482,r:44,h:33,d:24,led:[88,672],
 body:'M50 150 C50 108 84 82 122 82 H287 C325 82 359 108 359 150 V232 C359 262 333 278 333 302 V398 C333 422 359 438 359 468 V684 Q359 714 331 714 H78 Q50 714 50 684 V468 C50 438 76 422 76 398 V302 C76 278 50 262 50 232 Z',
 name:'Breaker30k',
 bed:'M204 112 C264 112 312 156 312 214 C312 258 290 276 274 296 Q270 302 270 312 V396 Q270 406 274 412 C296 432 312 456 312 502 C312 566 264 612 204 612 C145 612 97 566 97 502 C97 456 113 432 135 412 Q139 406 139 396 V312 Q139 302 135 296 C119 276 97 258 97 214 C97 156 145 112 204 112 Z'};
const VB={xs:[139,270],top:186,bottom:486,r:34,h:27,d:21,led:[88,672],
 body:'M50 128 C50 98 74 78 102 78 Q122 78 138 90 H271 Q287 78 307 78 C335 78 359 98 359 128 Q359 150 345 166 V560 Q359 576 359 596 V684 Q359 714 331 714 H78 Q50 714 50 684 V596 Q50 576 64 560 V166 Q50 150 50 128 Z',
 name:'Breaker300k',
 bed:'M139 112 Q172 112 190 128 Q204 140 219 128 Q237 112 270 112 C312 112 332 144 332 196 C332 246 318 262 306 282 Q300 292 300 304 V400 Q300 412 306 422 C318 440 332 462 332 510 C332 566 312 600 270 600 Q237 600 219 584 Q204 572 190 584 Q172 600 139 600 C97 600 77 566 77 510 C77 462 91 440 103 422 Q109 412 109 400 V304 Q109 292 103 282 C91 262 77 246 77 196 C77 144 97 112 139 112 Z'};
function housing(m){
  const [x,x2,front]=m.face;
  const shell=new Path2D(m.body), bed=new Path2D(m.bed);
  g.save();g.clip(shell);
  draw(shell,vertical(409,128,'#94969a','#838488','#797a7d'));
  const top=new Path2D('M'+x+' 135 H'+x2+' V'+(front-34)+' Q'+x2+' '+front+' '+(x2-34)+' '+front+' H'+(x+34)+' Q'+x+' '+front+' '+x+' '+(front-34)+' Z');
  draw(top,gradient(x,180,x2,front,'#c8c9ce','#d2d3d8','#c5c6cc'));
  g.save();g.translate(0,6);draw(shell,null,'#ffffff6b',5);g.restore();
  g.save();g.translate(0,3);draw(bed,'#e9eaef');g.restore();
  draw(bed,vertical(205,247,'#85878c','#797b80','#9d9ea3'));
  g.save();g.clip(bed);g.translate(0,23);draw(bed,vertical(240,210,'#97999e','#86888e','#a4a6ab'));g.restore();
  g.restore();draw(shell,null,'#090c11',6.3);
}
function uprightHousing(m){
  const shell=new Path2D(m.body),bed=new Path2D(m.bed);
  g.save();g.clip(shell);
  draw(shell,vertical(600,114,'#94969a','#838488','#797a7d'));
  draw('M40 60 H369 V621 Q369 651 329 651 H80 Q40 651 40 621 Z',gradient(50,82,359,651,'#c8c9ce','#d2d3d8','#c5c6cc'));
  g.save();g.translate(0,6);draw(shell,null,'#ffffff6b',5);g.restore();
  g.save();g.translate(0,3);draw(bed,'#e9eaef');g.restore();
  draw(bed,vertical(112,500,'#85878c','#797b80','#9d9ea3'));
  g.save();g.clip(bed);g.translate(0,23);draw(bed,vertical(140,480,'#97999e','#86888e','#a4a6ab'));g.restore();
  g.restore();draw(shell,null,'#090c11',6.3);
}
function stand(x,y,r,double) {
  g.save();g.translate(x,y);g.scale(r/44,r/44);
  const h=double? .91 : 1;
  g.scale(1,h);
  ellipse(3,61,90,66,'#21242c4a');
  ellipse(0,48,81,64,gradient(-81,0,81,0,'#51545b','#63666e','#51545c'),shade,5.6);
  ellipse(0,34,75,61,'#c8cbd2',shade,4.8);
  ellipse(0,28,64,53,'#61656d');
  ellipse(0,15,58,51,'#bcbec5','#22252a',4.5);
  ellipse(0,12,49,43,'#787b82');
  g.restore();
}
function cap(x,y,r,on,pulse) {
  const h=r*.285;
  const rim=blend('42454b','829398',on),rim2=blend('24272d','a5b9be',on);
  const side=new Path2D();
  side.moveTo(x-r,y-h);side.lineTo(x+r,y-h);side.lineTo(x+r,y);side.ellipse(x,y,r,r*.89,0,0,PI);side.closePath();
  draw(side,gradient(x-r,y,x+r,y,rim,rim2,rim),ink,4.6);
  const top=blend('676a71','b6fcff',on),bottom=blend('73767c','94f5fd',on);
  ellipse(x,y-h,r,r*.89,vertical(y-r-h,2*r,top,bottom),blend('202329','303c40',on),4.6);
  if(on>0) {
    glow(x,y-h,r*1.46,'#5cefff',.28*on);
    glow(x,y-h,r*1.0,'#c7ffff',on*.47);
    g.save();g.globalAlpha*=on;
    const p=new Path2D();p.ellipse(x,y-h,r-2,r*.89-2,0,.49,PI-.49);draw(p,null,'#8eeaf2',2.4);g.restore();
  }
  if(pulse>0){glow(x,y-h,r*1.5,'#80faff',pulse*.55);glow(x,y-h,r*1.13,'#f4ffff',pulse*.94)}
}

function lights(m, on, alarm){
  const [x,y]=m.led;
  for(let i=0;i<2;i++){
    const cy=y+23*i;
    const lit=on||(!i&&alarm);
    const tone=on?(i?'#ffef33':'#76ff5d'):lit?'#ff2723':'#46474c';
    g.save();
    if(lit){g.shadowBlur=(on?13:25)*K;g.shadowColor=tone}
    rect(x,cy-9,95,18,9,tone,lit?tone:'#38393e',2);
    g.restore();
    if(!on&&lit) {
      glow(x+47,cy,84,'#ff261a',.65,.42);
      rect(x+2,cy-7,91,14,7,'#ff6960','#ff140c',2);
    }
  }
}
const zProjection=.411;
function projectedBar(m,s){
  const a=s.angle,c=cos(a),si=sin(a),len=m.end-m.x-m.r*.19;
  // A rigid blade rotates around the pin at its left end. The camera looks down along a fixed oblique axis.
  const pt=(u,y,z)=>[m.x+u*c-z*si,y-(u*si+z*c)*zProjection];
  const v=m.h/2,h=m.d/2;
  const arms=m.ys.map(y=>[0,len,y-v,y+v]);
  const center=(m.end-m.x)*.5;
  if(m===B)arms.splice(1,0,[center-18,center+18,m.ys[0],m.ys[1]]);
  const corners = ([l,r,b,f],height)=>[pt(l,b,height),pt(r,b,height),pt(r,f,height),pt(l,f,height)];
  const shadow=([l,r,b,f])=>{
    const p=(u,y)=>[m.x+u*c+u*si*.165+5, y+39+u*si*.108];
    return [p(l,b),p(r,b),p(r,f),p(l,f)];
  };
  g.save();g.clip(new Path2D(m.bed));
  g.fillStyle='#171c28';
  g.filter='blur('+((3.1+si*9)*K)+'px)';
  g.globalAlpha=.35-.085*si;
  for(const span of arms)poly(shadow(span),'#141825');
  g.restore();
  // The metal carries one shared outside edge. The inset crossbar is welded to both moving arms.
  let outline='#371f12';
  let items=arms.map((a,i)=>{
    const top=corners(a,h),bot=corners(a,-h);
    return {top, near:[top[3],top[2],bot[2],bot[3]],end:[top[1],top[2],bot[2],bot[1]],brace:i===1};
  });
  g.save();g.lineJoin='round';
  for(const b of items) for(const face of [b.top,b.near,b.end])poly(face,outline,outline,6);
  for(const b of items){
    const [p,q,r,t]=b.top;
    const color=gradient(p[0],p[1],t[0],t[1],blend('ffcb93','ffcc97',si),blend('ffb879','ffba76',si),blend('f6a768','faa866',si));
    poly(b.near,gradient(t[0],t[1],r[0],r[1],'#89522e','#a56438','#874725'));
    poly(b.end,'#c37843');
    poly(b.top,color);
    if(!b.brace) {
      line([[p[0]+.3,p[1]+1.2],[q[0]-.8,q[1]+1.2]],'#ffdcacb5',1.8);
      line([t,r],'#87421e99',1.35);
    }
  }
  g.restore();
  return m.ys.map(y=>pt(len,y,0));
}
// The pin is at the north end, so the free end rises towards the camera in the south.
// At the full angle only a stub would be visible.
function uprightBar(m,s){
  const a=s.angle*.62,c=cos(a),si=sin(a),len=m.bottom-m.top-m.r*.19,v=m.h/2,h=m.d/2;
  const pt=(x,u,z)=>[x,m.top+(u*c-z*si)-(u*si+z*c)*zProjection];
  const arms=m.xs.map(x=>[x-v,x+v,0,len]),center=(m.bottom-m.top)*.5;
  if(m===VB)arms.unshift([m.xs[0],m.xs[1],center-18,center+18]);
  g.save();g.clip(new Path2D(m.bed));
  g.filter='blur('+((3.1+si*7)*K)+'px)';
  g.globalAlpha=.42-.1*si;
  for(const [l,r,b,f] of arms){
    const p=(x,u)=>[x+10+u*si*.1,m.top+u*c+30];
    poly([p(l,b),p(r,b),p(r,f),p(l,f)],'#141825');
  }
  g.restore();
  const outline='#371f12';
  const items=arms.map(([l,r,b,f],i)=>({brace:m===VB&&i===0,
    top:[pt(l,b,h),pt(r,b,h),pt(r,f,h),pt(l,f,h)],end:[pt(l,f,h),pt(r,f,h),pt(r,f,-h),pt(l,f,-h)]}));
  g.save();g.lineJoin='round';
  for(const b of items)for(const face of [b.top,b.end])poly(face,outline,outline,6);
  for(const b of items){
    const [p,q,r,t]=b.top;
    poly(b.end,vertical(t[1],max(8,b.end[2][1]-t[1]),blend('a56438','c98049',si),blend('874725','a05a30',si)));
    poly(b.top,b.brace?gradient(0,p[1],0,t[1],'#ffcb93','#f6a768'):gradient(p[0],0,q[0],0,'#ffcb93','#ffbb7b','#f0a064'));
    if(!b.brace){
      line([[p[0]+1.4,p[1]],[t[0]+1.4,t[1]-1]],'#ffdcacb5',1.8);
      line([t,r],'#ffe0b8b0',1.6);
    }
  }
  g.restore();
  return m.xs.map(x=>pt(x,len,0));
}
function rand(k){let t=sin(14.92*k+31.345)*11438.96;return t-Math.floor(t)}
function trip(x,cy,tip,s,seed) {
  let d=s.d;if(d<0||d>.55)return;
  const peak=exp(-pow((d-.075)/.066,2)),strength=(1-smooth((d-.12)/.13))*smooth(d/.04);
  g.save();
  g.globalCompositeOperation='screen';
  glow(x,cy,132,'#6cdeff',peak*.92);
  glow(x,cy,82,'#cefcff',peak*.85);
  glow(x,cy,46,'#ffffff',peak);
  const [tx,ty]=tip;
  let path=[[x,cy]];
  for(let i=1;i<9;i++) {
    const f=i/9,n=seed*200+i+Math.floor(d*34)*31;
    let j=4+10*sin(f*PI);
    path.push([mix(x,tx,f)+j*(2*rand(n)-1),mix(cy,ty,f)+j*(2*rand(n+9)-1)]);
  }
  path.push(tip);
  if(strength>.005){
    glow(tx,ty,53,'#59d6ff',strength);
    glow(tx,ty,24,'#ddffff',strength);
    g.save();
    g.globalAlpha=.32*strength;
    line(path,'#1dbbff',15);
    g.globalAlpha=.94*strength;
    line(path,'#48dfff',7.5);line(path,'#ffffff',3.6);
    g.restore();
  }
  // Short-lived sparks have independent trajectories after the contacts separate.
  for(let j=1;j<=10;j++){
    const id=j+seed*70,life=.16+rand(id*3)*.245,t=d-.035-.085*rand(id*11);
    if(t<0||t>life)continue;
    const direction=rand(id*5)*PI*2,speed=205+rand(id*7)*254;
    const vx=cos(direction)*speed,vy=sin(direction)*speed*.76-90;
    const pos=u=>[x+vx*u,cy+vy*u+370*u*u];
    const end=pos(t);const start=pos(max(t-.03,0));
    g.save();g.globalAlpha=pow(1-t/life,.72);
    line([start,end],'#19b6ff',5);
    line([start,end],'#ffffff',2.3);
    glow(...end,9,'#90efff',.68);g.restore();
  }
  g.restore();
}

// u is time since the change of switch state. Springs open quickly and
// settle against their stops. Closing takes longer and has no discharge.
function pose(frame){
  if(frame<0)return {angle:0,on:true,power:1,pulse:0,d:-1};
  if(frame<15){
    const d=(frame+.5)/30,k=max(0,d-.033);
    const theta=k<.285 ? 1.044*(1-pow(1-k/.285,2.65))*smooth(.75+k/.215)
        : 1+.044*cos((k-.285)*31)*exp(-13*(k-.285));
    return {angle:.935*theta,power:1-smooth((d-.03)/.15),pulse:exp(-pow((d-.054)/.064,2)),d,alarm:frame%5<3};
  }
  if(frame<17)return {angle:.935,power:0,pulse:0,d:-1,alarm:frame===15};
  const t=(frame-17+.5)/30,u=clamp(t/.685);
  return {angle:.935*(1-u*u*(2.15-1.15*u)),power:smooth((t-.68)/.09),
      pulse:.57*exp(-pow((t-.77)/.07,2)),d:-1,on:t>.685};
}
function tile(m,frame){
  const s=pose(frame);
  g.clearRect(0,0,1440,760);
  housing(m);
  for(const y of m.ys)for(const x of [m.x,m.end])stand(x,y,m.r,m===B);
  const tips=projectedBar(m,s);
  for(const y of m.ys)for(const x of [m.x,m.end])cap(x,y,m.r,s.power,s.pulse);
  lights(m,s.on,s.alarm);
  m.ys.forEach((y,i)=>trip(m.end-9,y-m.r*.23,tips[i],s,m===A?1:i+2));
  const sprite=createCanvas(234,130);
  const ctx=sprite.getContext('2d');
  ctx.imageSmoothingQuality='high';
  ctx.translate(sprite.width/2,sprite.height/2);
  ctx.drawImage(canvas,(m.cx-368)*K,112*K,736*K,434*K,-117,-65,234,130);
  return sprite;
}
function uprightTile(m,frame){
  const s=pose(frame),closed=s.angle<.02;
  const caps=y=>{for(const x of m.xs)cap(x,y,m.r,s.power,s.pulse)};
  g.clearRect(0,0,1440,760);
  uprightHousing(m);
  for(const y of [m.top,m.bottom])for(const x of m.xs)stand(x,y,m.r,m===VB);
  // The raised blade is in front of the contacts.
  if(!closed)caps(m.bottom);
  const tips=uprightBar(m,s);
  caps(m.top);
  if(closed)caps(m.bottom);
  lights(m,s.on,s.alarm);
  m.xs.forEach((x,i)=>trip(x,m.bottom-m.r*.23,tips[i],s,m===VA?1:i+2));
  const sprite=createCanvas(130,234),ctx=sprite.getContext('2d');
  ctx.imageSmoothingQuality='high';
  ctx.drawImage(canvas,0,0,409*K,736*K,0,0,130,234);
  return sprite;
}
function corona(pts,e){
  g.save();
  g.globalAlpha*=e;
  g.shadowColor='#009ffd';g.shadowBlur=15*K;
  line(pts,'#007ddc77',8);
  g.shadowBlur=0;
  line(pts,'#51dbff',6.2);
  line(pts,'#f6ffff',3.4);
  g.restore();
}
function arc(x,y,X,Y,seed,amplitude,steps){
  let p=[[x,y]],a=Math.atan2(Y-y,X-x);
  for(let i=1;i<steps;i++){
    let f=(i-.23+.46*rand(i*37+seed))/steps;
    let jitter=(rand(seed+13*i)*2-1)*(i%2===0?1.14:.72)*amplitude*sin(PI*f)**.52;
    p.push([mix(x,X,f)-sin(a)*jitter,mix(y,Y,f)+cos(a)*jitter]);
  }
  p.push([X,Y]); return p;
}
function discharge(c,age,seed,energy,jump){
  const [tx,ty,x,y]=c;
  const i=Math.floor(age);
  const seconds=age/30;
  const pulse=energy*exp(-age*.42);
  const discharging=jump||rand(seed+.5)>.56;
  const [u,v]=discharging?[tx,ty]:[x,y];
  const [U,V]=discharging?[x,y]:[tx,ty];
  const a=Math.atan2(V-v,U-u);
  const shape=seed*10+Math.floor(age*.78)*1241;
  g.save();
  g.globalCompositeOperation='screen';
  for(const [hx,hy,scale] of [[u,v,1],[U,V,jump ? .85 : .23]]){
    glow(hx,hy,104,'#1384f8',pulse*scale*.65);
    glow(hx,hy,52,'#3cdaff',pulse*scale*.94);
    glow(hx,hy,23,'#e3ffff',pulse*scale);
  }
  g.restore();

  if(age<4.4){
    const part=jump?[.57,1,1,.75,.31][i]:[.22,.42,.33,.24,.14][i]*energy;
    const full=arc(u,v,mix(u,U,part),mix(v,V,part),shape,energy*(jump?22:14),jump?13:7);
    const light=(.64+.36*energy)*(1-smooth((age-2)/2.55));
    corona(full,light);
    const branch=full[jump?5:3];
    const theta=a+(rand(shape+11)<.5?-.9:.96);
    corona(arc(...branch,branch[0]+cos(theta)*31*energy,branch[1]+sin(theta)*31*energy,shape+144,8,4),light*.7);
    if(jump && i===0)corona(arc(U,V,mix(U,u,.29),mix(V,v,.29),shape+81,8,5),light*.88);
    glow(u,v,24,'#a1f6ff',light);
    ellipse(u,v,4*light,4*light,'#ffffff');
    if(jump && i<=3)glow(U,V,29,'#edffff',light*.93);
  }
  // Sparks leave either terminal at different speeds. Drag shortens each trail.
  for(let j=0;j<(jump?18:12);j++){
    let k=seed*78+j*32;
    const life=.14+rand(k+3)*.217,time=seconds-rand(k+2)*.067;
    if(time<=0||time>=life)continue;
    const opposite=jump&&j%3===0;
    const start=opposite?[U,V]:[u,v];
    const dir=a+(opposite?PI:0)+(rand(k+4)-.5)*(j%4===0?5.12:3.37);
    const speed=(234+rand(k+5)*382)*(.53+.47*energy);
    const Xspeed=cos(dir)*speed,Yspeed=sin(dir)*speed-105;
    const point=t=>{
      let dist=(1-exp(-3.65*t))/3.65;
      return [start[0]+dist*Xspeed,start[1]+dist*Yspeed+461*t*t];
    };
    const end=point(time),tail=point(max(0,time-(.022+.024*rand(k+6))));
    const power=(1-smooth((time/life-.32)/.68))*(.76+.24*energy);
    const rad=1.7+1.16*rand(k+7);
    g.save();g.globalAlpha=power;
    const warm=j%5===1;
    const edge=warm?'#ff9d33':'#05baff',core=warm?'#fff4b1':'#f8ffff';
    glow(...end,rad*6,edge,.61);
    line([tail,end],edge+'bb',rad*2.35);
    line([tail,end],core,rad*1.18);
    ellipse(...end,rad,rad,core);
    g.restore();
  }
}

// A single contact pair in the open position. Both models have the same
// projected gap to within one pixel. Only this small overlay is animated.
function sparkSheet(){
  const bursts=[
    [173,1,true], [179,.88,false], [185,.53,false], [215,.81,false],
    [197,1.02,true], [227,1,true], [209,.78,false], [251,.82,false]
  ];
  const sheet=createCanvas(12*128,bursts.length*112);
  const ctx=sheet.getContext('2d');
  ctx.imageSmoothingQuality='high';
  for(const [row,[seed,energy,jump]] of bursts.entries()){
    for(let frame=0;frame<12;frame++){
      g.clearRect(0,0,1440,660);
      discharge([122,121,230,199],frame+.46,seed,energy,jump);
      // Eight pixels of gutter on every side keep adjacent cells separated.
      ctx.drawImage(canvas,0,0,352*K,320*K,frame*128+8,row*112+8,112,96);
    }
  }
  return sheet;
}
function save(name,image){
  fs.writeFileSync(path.join(output,name+'.png'),image.toBuffer('image/png'));
}
fs.mkdirSync(output,{recursive:true});
save('ContactSparks',sparkSheet());
// The transparent gutters isolate mip levels from adjacent frames.
function motion(m,draw){
  const cols=8,rows=5,{width,height}=draw(m,0),w=width+22,h=height+22;
  const sheet=createCanvas(w*cols,h*rows),ctx=sheet.getContext('2d');
  for(let i=0;i<40;i++)ctx.drawImage(draw(m,i),(i%cols)*w+11,Math.floor(i/cols)*h+11);
  return sheet;
}
for(const m of [A,B]){
  const sprite=tile(m,-1),icon=createCanvas(216,216);
  save(m.name+'_east',sprite);
  // ThingIconWorker refits the square icon to the north-facing 1.25:2.25
  // proportions. Compensate here and leave room for two lines of text.
  icon.getContext('2d').drawImage(sprite,-9,50,234,72);
  save(m.name+'Icon',icon);
  save(m.name+'Motion',motion(m,tile));
}
for(const m of [VA,VB]){
  save(m.name+'_north',uprightTile(m,-1));
  save(m.name+'MotionVertical',motion(m,uprightTile));
}
