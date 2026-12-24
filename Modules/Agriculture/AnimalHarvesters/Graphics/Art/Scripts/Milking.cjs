// Run with Node and @napi-rs/canvas. The platform uses 139 units per cell.
const farmCanvas = require('./Shearing.cjs');

function milker(icon) {
  const size = icon ? 256 : 600;
  const {view,c,woodFloor,ink,rect,grad,paint,bolt,curve,save} = farmCanvas(size,icon);
  const scale = size/(139*2.1);
  c.scale(scale,scale);
  c.drawImage(woodFloor,-180,-180,360,360);
  rect(-92,-49,190,162,25,'#28170783');
  rect(-94,-56,188,158,26,grad(0,-55,0,98,'#c8eff5','#73b9d3','#458bac','#315871'),ink,4);
  rect(-87,-51,174,145,21,null,'#e3ffffa0',2.8);

  for(const s of [-1,1]){
    for(const y of [-13,56]){
      c.save();c.translate(s*84,y);c.scale(s,1);
      rect(-23,-22,47,46,11,'#282616a6');
      rect(-21,-23,44,43,9,grad(0,-21,0,20,'#f9f2d9','#afbdbf','#747877'),ink,3.7);
      rect(-14,-16,37,30,7,'#2f4249',ink,2.4);
      rect(-8,-15,20,30,5,grad(0,-15,0,15,'#a7d8ec','#5c8da2','#27404e'),ink,2.3);
      rect(6,-16,7,32,2.5,grad(0,-15,0,15,'#f6edc7','#91a097','#746e59'),ink,2);
      rect(-5,-11,6,22,2.8,'#1e2929',ink,1);
      c.restore();
    }
    for(const y of [-40,85])bolt(s*64,y,4.7);
  }
  rect(-51,-37,102,114,23,grad(0,-37,0,77,'#364657','#2a4153','#202f3c'),ink,3.2);
  rect(-47,-34,94,105,21,grad(-18,-34,32,71,'#a1d9ed','#5697be','#386783'),'#c3e3ed',2);
  c.save();
  if(icon){c.translate(0,-4);c.scale(1.23,1.23)}
  const silver=grad(-30,0,30,0,'#6c787a','#f2f3e4','#c2d3d3','#80918d','#536864');
  rect(-35,-8,70,67,11,silver,ink,3.2);
  rect(-25,-19,50,20,6,silver,ink,3);
  rect(-29,-21,58,8,4,grad(0,-21,0,-13,'#f5f2de','#7e8880'),ink,2.7);
  rect(-12,-27,24,6,3,'#87998e',ink,2.7);
  rect(-36,49,72,10,5,grad(0,49,0,60,'#bbc4b0','#65736a'),ink,2.3);
  rect(-35,1,70,45,6,grad(0,1,0,46,'#538aac','#255074'),'#213844',2.2);
  c.beginPath();c.moveTo(0,4);c.bezierCurveTo(-4,11,-16,21,-15,29);
  c.bezierCurveTo(-14,48,14,48,15,29);c.bezierCurveTo(16,21,4,11,0,4);
  paint(grad(-12,8,12,41,'#ffffef','#fffae5','#c8d6d7'),'#253948',2.4);
  curve(-9,29,-10,25,-5,20,'#ffffff',3.6);
  c.restore();
  rect(-32,83,64,11,5,'#273541',ink,2);
  rect(-26,86,52,5,2,'#a2f4ea');
  save(view,icon?'MilkerIcon':'Milker');
}

function cup() {
  const {view,c,ink,rect,grad,paint,path,save}=farmCanvas(256);
  c.scale(5,5);
  const metal=grad(0,-14,0,14,'#525d5d','#778789','#dee6dd','#faf6d7','#7e8882');
  rect(-20,-12,18,24,3,metal,ink,2.6);
  rect(-14,-11,6,22,1.4,'#385e6f',ink,1.8);
  c.beginPath();c.moveTo(-6,-8);c.lineTo(4,-9);c.quadraticCurveTo(10,-9,13,-18);
  c.lineTo(19,-17);c.lineTo(19,17);c.lineTo(13,18);c.quadraticCurveTo(10,9,4,9);
  c.lineTo(-6,8);c.closePath();
  paint(grad(0,-18,0,18,'#21303c','#5387a2','#add9e8','#42697c'),ink,2.6);
  rect(0,-6,6,12,2,'#273638',ink,1.6);
  rect(13,-19,8.7,38,4.2,grad(0,-19,0,19,'#272b29','#47534c','#69776a','#262923'),ink,2.6);
  path([18,3,18,13],null,'#d9ebd8ac',2.1);
  rect(-5,-12,4.3,24,2,metal,ink,1.45);
  save(view,'MilkingCup');
}

milker(false);
milker(true);
cup();
