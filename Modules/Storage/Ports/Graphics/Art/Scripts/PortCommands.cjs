// Port and storage command icons. Run with Node.js and @napi-rs/canvas.
const { createCanvas, loadImage } = require('@napi-rs/canvas');
const { mkdirSync, readFileSync, writeFileSync } = require('node:fs');
const { join } = require('node:path');

const portOutput = join(__dirname, '../../Textures');
const storageOutput = join(__dirname, '../../../../StorageUnits/Graphics/Textures');
const check = process.argv.includes('--check');
const ink = '#080e13', ivory = '#f5f5ea', blue = '#65d3fc';
let g;

async function save(output, name, draw) {
  const canvas = createCanvas(512, 512);
  g = canvas.getContext('2d');
  g.scale(5.12, 5.12);
  g.lineCap = g.lineJoin = 'round';
  draw();

  const png = createCanvas(256, 256);
  const ctx = png.getContext('2d');
  ctx.imageSmoothingQuality = 'high';
  ctx.drawImage(canvas, 0, 0, 256, 256);
  const target = join(output, name + '.png');
  const bytes = png.toBuffer('image/png');
  if (check) {
    // Decode both PNGs through the same canvas pipeline, including alpha rounding.
    const decoded = async (source) => {
      const image = await loadImage(source);
      if (image.width !== 256 || image.height !== 256) throw new Error('Unexpected dimensions: ' + target);
      const canvas = createCanvas(256, 256);
      const context = canvas.getContext('2d');
      context.drawImage(image, 0, 0);
      return Buffer.from(context.getImageData(0, 0, 256, 256).data);
    };
    let previous;
    try {
      previous = await decoded(readFileSync(target));
    } catch (error) {
      throw new Error('Cannot read PNG: ' + target, { cause: error });
    }
    if (!previous.equals(await decoded(bytes)))
      throw new Error('Outdated PNG: ' + target);
  } else {
    mkdirSync(output, { recursive: true });
    writeFileSync(target, bytes);
  }
  console.log(target);
}

function paint(fill, stroke, width = 4) {
  if (fill) {
    g.fillStyle = fill;
    g.fill();
  }
  if (stroke) {
    g.lineWidth = width;
    g.strokeStyle = stroke;
    g.stroke();
  }
}

function rect(x, y, w, h, radius, fill, stroke, width) {
  g.beginPath();
  g.roundRect(x, y, w, h, radius);
  paint(fill, stroke, width);
}

function oval(x, y, rx, ry, fill, stroke, width) {
  g.beginPath();
  g.ellipse(x, y, rx, ry, 0, 0, Math.PI * 2);
  paint(fill, stroke, width);
}

function shape(points, fill, stroke, width) {
  g.beginPath();
  g.moveTo(...points[0]);
  for (const point of points.slice(1)) g.lineTo(...point);
  if (fill) g.closePath();
  paint(fill, stroke, width);
}

function line(points, stroke, width) {
  shape(points, null, stroke, width);
}

function gradient(top, bottom, from, to) {
  const result = g.createLinearGradient(0, top, 0, bottom);
  result.addColorStop(0, from);
  result.addColorStop(1, to);
  return result;
}

function arrow(x, y, angle, color) {
  g.save();
  g.translate(x, y);
  g.rotate(angle);
  shape([[0, -25], [21, -3], [10, -3], [10, 23], [-10, 23], [-10, -3], [-21, -3]], color, ink, 6);
  line([[-12, -6], [0, -18], [8, -10]], '#ffffff60', 3.5);
  line([[-7.5, 18], [7.5, 18]], '#10151835', 4);
  g.restore();
}

function port() {
  arrow(27, 29, 0, '#ffc14b');
  arrow(73, 32, Math.PI, blue);
  shape([[6, 60], [25, 60], [34, 70], [66, 70], [75, 60], [94, 60], [94, 88], [6, 88]],
    gradient(60, 88, '#fffdf0', '#c9d8dd'), ink, 6);
  line([[11, 81], [89, 81]], '#97aebb', 6);
  rect(36, 74, 28, 7, 3, ink);
  rect(39, 75, 22, 4, 2, blue);
}

function receiver() {
  line([[64, 36], [69, 15], [83, 8]], ink, 8);
  oval(82, 8, 4, 4, ivory, ink, 3);
  g.save();
  g.translate(65, 17);
  g.rotate(-0.75);
  g.beginPath();
  g.arc(0, 0, 18, 0, Math.PI);
  g.closePath();
  paint('#b0bfae', ink, 4.7);
  oval(0, 0, 18, 5.3, '#eef1de', ink, 4);
  line([[0, 0], [0, -10]], ink, 3.6);
  oval(0, -11, 4, 4, ivory, ink, 2.6);
  g.restore();
}

function storage() {
  receiver();
  rect(7, 30, 86, 62, 6, gradient(30, 92, '#adc3b3', '#425955'), ink, 6);
  rect(14, 37, 45, 50, 3, ink);
  const h = 50 / 3;
  ['#f7bd70', '#64d7c8', '#d2a1f4'].forEach((color, i) => {
    const y = 37 + i * h;
    rect(17, y + 2.4, 39, h - 4, 2, color);
    rect(30, y + 2, 14, 5, 1, ink);
  });
  rect(62, 38, 24, 50, 3, gradient(30, 86, '#bcf3d7', '#548b7e'), ink, 3);
  shape([[74, 43], [82, 48], [82, 58], [74, 63], [66, 58], [66, 48]], '#1d403b');
  rect(66, 66, 16, 11, 2, ink);
  rect(69, 69, 10, 5, 1, '#89eccf');
}

async function main() {
  await save(portOutput, 'IoIcon', port);
  await save(storageOutput, 'StorageCommand', storage);
}
main().catch(error => { console.error(error); process.exitCode = 1; });
