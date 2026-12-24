// Check the PNG exports of the Batch window without depending on a particular SVG rasterizer.
// Pass --render to redraw them from their SVG with Node and @napi-rs/canvas, then record the new hashes.
const {createHash} = require('node:crypto');
const {readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');

const textures = join(__dirname, '../../Textures');
const drawn = ['BatchCommand', 'BatchPass', 'BatchCollect', 'BatchFill'];
const expected = {
  BatchCollect: 'e1608faaa783046065c2785d70dc05481914c5906630ad7d70771763ac7de20d',
  BatchCommand: '1b5b58f58670e117c595ffc9c11423863477ed2d6261c274383a3bf81c8d3435',
  BatchFill: 'b6b3a83cac9cb278309d597a0a8cc51f798b964f2c64a000c2c506ce10683081',
  BatchPass: 'b128477521b8bf3f4e1dce0df85f31fbd3508ec201cd2cf896ded27e5f1a5cd6',
};

async function render() {
  const {createCanvas, loadImage} = require('@napi-rs/canvas');
  for (const name of drawn) {
    const image = await loadImage(readFileSync(join(__dirname, '../Sources', name + '.svg')));
    const canvas = createCanvas(image.width, image.height);
    canvas.getContext('2d').drawImage(image, 0, 0, image.width, image.height);
    writeFileSync(join(textures, name + '.png'), canvas.toBuffer('image/png'));
  }
}

function check() {
  for (const [name, hash] of Object.entries(expected)) {
    const file = join(textures, name + '.png');
    const actual = createHash('sha256').update(readFileSync(file)).digest('hex');
    if (actual !== hash) throw new Error('Unexpected icon: ' + file + ' ' + actual);
  }
}

(process.argv.includes('--render') ? render() : Promise.resolve())
  .then(check)
  .catch(error => { console.error(error); process.exitCode = 1; });
