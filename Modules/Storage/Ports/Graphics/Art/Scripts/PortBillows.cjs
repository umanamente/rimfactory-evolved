// Bake the cold vapor loop with Node and @napi-rs/canvas. Frames run left to right, top to bottom.
const { createCanvas } = require('@napi-rs/canvas');
const { join } = require('node:path');
const { writeFileSync } = require('node:fs');
const { abs, cos, exp, floor, imul, PI, sin } = Math;
const size = 96, columns = 16, rows = 10;
const canvas = createCanvas(size * columns, size * rows);
const context = canvas.getContext('2d');
const sheet = context.createImageData(canvas.width, canvas.height);

function smooth(t) {
  t = Math.max(0, Math.min(1, t));
  return t * t * (3 - 2 * t);
}

function hash(x, y, period) {
  y = (y % period + period) % period;
  let k = 7919 * x + 671481 * y + 3113;
  k = imul(k ^ (k >>> 16), 0x7feb352d);
  k = imul(k ^ (k >>> 15), 0x846ca68b);
  return ((k ^ (k >>> 16)) & 65535) / 65535;
}

// Every octave repeats after two units of downward travel.
function noise(x, y, frequency) {
  x *= frequency;
  y *= frequency;
  const i = floor(x), j = floor(y), period = 2 * frequency;
  const u = smooth(x - i), v = smooth(y - j);
  const row = n => hash(i, n, period) * (1 - u) + hash(i + 1, n, period) * u;
  return row(j) * (1 - v) + row(j + 1) * v;
}

function billow(k, t) {
  const u = (2 * t + k / 9) % 1, tilt = k * 2.402;
  return {
    x: .189 * sin(tilt) + .064 * sin(u * 8 + tilt) + .021 * sin(2 * PI * t + k),
    y: -.565 + 1.13 * u,
    rx: .118 + .109 * u, ry: .087 + .072 * u,
    spin: k % 2 ? -2.6 : 2.6,
    life: smooth(u * 6) * smooth((1 - u) * 5)
  };
}

const bell = a => exp(-a * a);

function draw(frame) {
  const t = frame / (columns * rows), phase = t * 2 * PI;
  const puffs = Array.from({ length: 9 }, (_, k) => billow(k, t));
  const left = size * (frame % columns), top = size * floor(frame / columns);
  for (let j = 0; j < size; ++j) {
    const y = ((j + .5) / size - .5) * 1.18, z = y - 2 * t;
    const flow = smooth((y + .452) * 6.5) * smooth((.465 - y) * 5.3);
    if (!flow) continue;
    for (let i = 0; i < size; ++i) {
      const x = ((i + .5) / size - .5) * 1.18;
      const warp = noise(x + .05 * sin(phase), z - 1.4, 4) - .5;
      const edge = smooth((.498 - abs(x) + warp * .068) * 8);
      if (!edge) continue;
      const a = x + .071 * sin(8 * y - 2 * phase + 1.3) + warp * .15;
      const b = z + .04 * sin(11 * x + phase) + .12 * warp;
      const field = .60 * noise(a + 2.65, b, 6) + .27 * noise(a + 4.15, b + .1, 12)
        + .13 * noise(a, b - .2, 25);
      let clouds = 0;
      for (const puff of puffs) {
        const dx = x - puff.x, dy = y - puff.y;
        if (abs(dy) > .38) continue;
        const spin = puff.spin * exp(-.56 * (dx * dx + dy * dy) / (puff.rx * puff.rx));
        const xx = dx * cos(spin) - dy * sin(spin), yy = dx * sin(spin) + dy * cos(spin);
        const cap = bell((xx + .037 + .045 * warp) / puff.rx) * bell((yy + .104 * (field - .5)) / puff.ry);
        const curl = bell((xx - .110) / (.72 * puff.rx)) * bell((yy + .028) / (.52 * puff.ry));
        clouds = 1 - (1 - clouds) * (1 - puff.life * (.82 * cap + .35 * curl));
      }
      const density = (.024 + clouds * (.275 + .342 * field) + .065 * field) * edge * flow;
      const light = smooth(field * .88 + .18 + noise(a + 8.2, b + .1, 22) * .14);
      const p = 4 * ((top + j) * canvas.width + left + i);
      sheet.data[p] = 255 * (.43 + .53 * light);
      sheet.data[p + 1] = 255 * (.77 + .23 * light);
      sheet.data[p + 2] = 255 * (.97 + .03 * light);
      sheet.data[p + 3] = 255 * Math.min(.54, density);
    }
  }
}

for (let frame = 0; frame < rows * columns; ++frame) draw(frame);
context.putImageData(sheet, 0, 0);
writeFileSync(join(__dirname, '../../Textures/PortBillows.png'), canvas.toBuffer('image/png'));
