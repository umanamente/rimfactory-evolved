// Render the four independent views, build and packed icons and the monochrome atlas.
// Run with Node and Playwright (Chromium), optionally setting CHROME_PATH.
const { chromium } = require('playwright');
const { mkdirSync, writeFileSync } = require('node:fs');
const path = require('node:path');

function render() {
  const models = [
    ['CrafterI','#8196aa',1,'plate'], ['CrafterII','#d9d3bf',2,'chip'],
    ['Prime','#a78bc0',0,'crystal'], ['ArtistI','#bb8862',1,'bust'],
    ['ArtistII','#bc6559',2,'statue'], ['Cooker','#99af73',0,'soup'],
    ['OverclockedI','#58a296',1,'brick'], ['OverclockedII','#5985bb',2,'rod'],
    ['Miner','#dfa939',0,'drill']
  ];

  function tint(hex,factor) {
    const rgb=[1,3,5].map(i=>parseInt(hex.slice(i,i+2),16));
    return 'rgb('+rgb.map(v=>Math.round(factor<0?v*(1+factor):v+(255-v)*factor)).join(',')+')';
  }
  function toolsFor(c) {
    function gradient(x1,y1,x2,y2,...colors) {
      const g=c.createLinearGradient(x1,y1,x2,y2);
      colors.forEach((k,i)=>g.addColorStop(i/(colors.length-1),k));
      return g;
    }
    function paint(p,fill,stroke,width=3) {
      if(fill){c.fillStyle=fill;c.fill(p)}
      if(stroke){c.strokeStyle=stroke;c.lineWidth=width;c.stroke(p)}
    }
    function path(d,...args){paint(new Path2D(d),...args)}
    function rect(x,y,w,h,r,...args) {
      if(w<=0||h<=0)return;
      const p=new Path2D();p.roundRect(x,y,w,h,r);paint(p,...args)
    }
    function cut(x,y,w,h,k,...args) {
      const r=x+w,b=y+h;
      path('M'+[x+k,y,r-k,y,r,y+k,r,b-k,r-k,b,x+k,b,x,b-k,x,y+k].join(' ')+'Z',...args);
    }
    function circle(x,y,r,...args) {const p=new Path2D();p.arc(x,y,r,0,Math.PI*2);paint(p,...args)}
    function line(d,stroke,width=3){path(d,null,stroke,width)}
    function bolt(x,y,size=1){
      c.save();c.translate(x,y);c.scale(size,size);
      circle(0,1,6,'#0006');circle(0,0,5.2,'#343b3e','#191c1e',1.5);
      circle(0,-.5,3.9,gradient(0,-5,0,4,'#e9e5d9','#878987'));
      line('M-1.8 1.8L1.8 -1.8','#40443f',1.8);c.restore()
    }
    function pair(draw){draw();c.save();c.translate(240,0);c.scale(-1,1);draw();c.restore()}
    return {gradient,rect,path,cut,circle,line,bolt,pair}
  }
  function casework(c,color,tier) {
    const {gradient:g,rect:r,path:p,cut,circle,line,bolt,pair}=toolsFor(c);
    const ink='#101419',edge='#22292e';
    const enamel=g(0,15,0,224,tint(color,.2),color,tint(color,-.08));
    const gold='#ffdb6d';
    const top=g(0,9,0,65,tint(gold,.45),gold,tint(gold,-.05));
    cut(5,6,230,228,22,tint(color,-.52),ink,8);
    cut(6,5,228,220,20,enamel,ink,5);
    line('M10 79V27L28 9H212L230 27V79','#ffffff80',5);
    line('M9 186V204L27 222H213L231 204V186','#25292b4a',6);
    p('M51 4H189L172 59Q170 67 161 67H79Q70 67 68 59Z',ink);
    p('M59 9H181L165 58H75Z',g(0,10,0,58,'#282f33','#15191d'));
    p('M120 9L166 42H139V62H101V42H74Z',top,'#090e11',5);
    line('M81 40L120 12L159 40','#fff5cb',3);
    line('M102 60H138',tint(gold,-.32),3);
    pair(()=>{
      bolt(28,32,.93);
      line('M8 58H35L48 70',tint(color,-.35),2.5);
      line('M10 61H34L44 71','#fff6',2);
      line('M39 205L29 216H21',tint(color,-.45),2.5);
    });
    const [x,y,w,h]=[30,78,180,118];
    r(x-9,y-8,w+18,h+19,11,'#f5f3df69');
    r(x-9,y-9,w+18,h+18,11,g(0,y,0,y+h,'#14191d','#555f63'),ink,4);
    r(x-3,y-3,w+6,h+6,6,'#060b10');
    const cy=213;
    if(tier===0)r(107,cy-3,26,6,3,tint(color,-.32));
    for(let j=0;j<tier;j++){
      const l=120-15+(j-(tier-1)/2)*39;
      r(l,cy-4,30,9,3,edge);
      r(l,cy-4,30,2,1,ink)
    }
  }
  function drawGlyph(c,name,x,y,size,color) {
    const {rect:r,path:p,circle:o,line:l}=toolsFor(c);
    c.save();c.translate(x,y);c.scale(size/100,size/100);c.translate(-50,-50);
    c.lineCap='round';c.lineJoin='round';
    const mark=(d,w=10)=>l(d,color,w);
    switch(name) {
      case 'chip':
        for(let j of [21,45,69]){
          r(j,1,10,97,1,color);r(1,j,97,10,1,color)
        }
        r(15,15,70,70,7,color);
        r(27,27,46,46,3,'#000000');
        r(35,35,30,30,2,color);
        break;
      case 'plate':p('M8 16L29 3Q47 22 71 3L92 16Q69 47 95 80L69 97Q52 80 29 97L5 80Q27 47 8 16Z',color);l('M26 50H74M31 43V57M49 43V57M67 43V57','#000000',5);break;
      case 'crystal':p('M4 36L25 10H75L96 36L50 95Z',color);l('M4 36H96M25 10L50 95L75 10','#000000',5);break;
      case 'bust':
        p('M40 4H63L73 15V32L64 46V55L87 68V78H13V68L36 55V46L27 33V15Z',color);
        r(9,85,82,12,2,color);break;
      case 'statue':
        o(50,14,13,color);p('M35 32H65L75 52L65 61L70 81H30L35 61L25 52Z',color);
        l('M33 48L65 63','#000000',5);r(18,86,64,11,2,color);break;
      case 'soup':
        p('M3 45H97Q90 84 50 84Q10 84 3 45ZM28 96V89H72V96Z',color);
        for(let a of [24,50,76]){c.save();c.translate(a,0);mark('M-2 32C10 18 -10 17 1 4',8);c.restore()}break;
      case 'brick':r(3,52,43,34,2,color);r(54,52,43,34,2,color);r(28,11,44,34,2,color);break;
      case 'rod':p('M4 37L41 13H96L61 37ZM4 44H62V84H4ZM69 43L96 23V61L69 82Z',color);break;
      case 'drill':p('M13 4H87V20H13ZM22 26H78L22 49ZM24 57L78 34V53L31 74ZM38 80L70 66L50 98Z',color);break;
      case 'lab':mark('M27 7H73M37 9V39L8 89H92L63 39V9',9);p('M32 59H68L84 86H16Z',color);break;
      case 'idle':for(const a of [14,50,86])o(a,50,11,color);break;
      case 'material':
        r(3,54,43,33,3,color);r(54,54,43,33,3,color);
        r(28,13,44,30,2,null,color,7);break;
      case 'skill':p('M50 1L65 32L99 36L75 61L80 96L50 80L19 96L25 61L1 36L36 32Z',color);r(28,45,44,13,2,'#000000');break;
      case 'bench':r(17,9,24,82,4,color);r(59,9,24,82,4,color);break;
      case 'lost':
        mark('M34 54L15 54C-1 54 -1 32 16 32H30M66 46H84C101 46 101 68 84 68H70M41 12L61 88',11);break;
      case 'output':
        mark('M12 33V84H88V33M7 15H93',12);
        r(33,37,34,26,2,color);break;
      case 'fault':
        p('M52 43C42 18 59 2 82 5L65 23L75 35L95 16Q102 55 63 53L24 94Q16 101 8 92Q0 84 7 76Z',color);
        o(17,84,5,'#000000');break;
    }
    c.restore();
  }

  function canvas(side) {
    const sheet = document.createElement('canvas');
    sheet.width = sheet.height = side;
    const context = sheet.getContext('2d');
    context.lineJoin = context.lineCap = 'round';
    return context;
  }

  const output = {};
  function save(name, context, width = context.canvas.width) {
    const reduced = canvas(width);
    reduced.imageSmoothingQuality = 'high';
    reduced.drawImage(context.canvas, 0, 0, width, width);
    output[name] = reduced.canvas.toDataURL().split(',')[1];
  }

  for (const [name, color, tier, glyph] of models) {
    const prefix = name === 'CrafterII' ? 'SAL' : 'Series/' + name;
    for (const [d, facing] of ['north','east','south','west'].entries()) {
      const c = canvas(768);
      c.scale(768 / 240, 768 / 240);
      c.translate(120,120);
      c.rotate(d * Math.PI / 2);
      c.translate(-120,-120);
      casework(c,color,tier);
      const {rect,gradient,path} = toolsFor(c);
      rect(30,78,180,118,3,gradient(30,78,30,196,'#171e24','#11161b'));
      path('M31 79H209V100L31 123Z','#ffffff08');
      save(prefix + '_' + facing,c,256);
      if (facing === 'south' && ['plate','chip','brick','rod','crystal'].includes(glyph)) {
        // RimWorld covers the lower part of the south view with the crate front.
        // Keep the build symbol upright and entirely above the centre line.
        c.setTransform(768/240,0,0,768/240,0,0);
        drawGlyph(c,glyph,120,82,76,'#82ecff');
        save('Series/' + name + 'Packed',c,256);
      }
      if (d !== 0) continue;
      rect(30,78,180,118,3,gradient(30,78,30,196,'#10384c','#081417'));
      drawGlyph(c,glyph,120,123,76,'#82ecff');
      for (let i=0;i<8;i++) {
        c.save();
        c.translate(42+i*19.25,168);
        path('M0 0H15.25L21.25 9.5 15.25 19H0L6 9.5Z',i<6?'#68e5ff':'#344e59');
        c.restore();
      }
      save('Series/' + name + 'Icon',c,128);
    }
  }

  // Slot order matches SalGlyph. A black gutter keeps neighbouring symbols out of the mip levels.
  const symbols = [...models.map(m => m[3]),'lab','idle','material','skill','bench','lost','output','fault'];
  const atlas = canvas(1024);
  atlas.canvas.height = 512;
  atlas.fillStyle = '#000000';
  atlas.fillRect(0,0,1024,512);
  symbols.forEach((name,i) => drawGlyph(atlas,name,64+(i%8)*128,64+Math.floor(i/8)*128,112,'#ffffff'));
  output['Series/Symbols'] = atlas.canvas.toDataURL().split(',')[1];
  return output;
}

(async () => {
  const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
  try {
    const pngs = await (await browser.newPage()).evaluate(render);
    const root = path.join(__dirname,'../../Textures');
    mkdirSync(root,{recursive:true});
    for (const [name,png] of Object.entries(pngs))
      writeFileSync(path.join(root,path.basename(name)+'.png'),Buffer.from(png,'base64'));
  } finally {
    await browser.close();
  }
})();
