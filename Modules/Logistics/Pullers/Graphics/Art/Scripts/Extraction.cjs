// Check the four approved PNG exports without depending on a particular SVG rasterizer.
// Pass --render to redraw ExtractionCommand.png from its SVG with Node and @napi-rs/canvas, then record its new hash.
const {createHash} = require('node:crypto');
const {readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');

const textures = join(__dirname, '../../Textures');
const expected = {
  ExtractionCommand: 'a60c601a1e25772a652318c741ba8861bec8dc155cec01f61c782fd399aa493a',
  ExtractionForbidden: 'a3337f42c6d2d3b732a9258f1dd5644a61b78de3b98d2b0853d87b0afc95192f',
  ExtractionPortion: 'a0aba47687456d4dae4d9f64671f60d46c236c7cfbd373d19d38d2b78da9c9a9',
  ExtractionWork: '621c1ca9a5d7764399dd26eee46ac7c3d704becb2b7187e6e76756ba2fc043ac',
};

async function render() {
  const {createCanvas, loadImage} = require('@napi-rs/canvas');
  const canvas = createCanvas(128, 128);
  const image = await loadImage(readFileSync(join(__dirname, '../Sources/ExtractionCommand.svg')));
  canvas.getContext('2d').drawImage(image, 0, 0, 128, 128);
  writeFileSync(join(textures, 'ExtractionCommand.png'), canvas.toBuffer('image/png'));
}

function check() {
  if (Object.keys(expected).length !== 4) throw new Error('Expected four extraction icons');
  for (const [name, hash] of Object.entries(expected)) {
    const file = join(textures, name + '.png');
    const actual = createHash('sha256').update(readFileSync(file)).digest('hex');
    if (actual !== hash) throw new Error('Unexpected extraction icon: ' + file + ' ' + actual);
  }
}

(process.argv.includes('--render') ? render() : Promise.resolve())
  .then(check)
  .catch(error => { console.error(error); process.exitCode = 1; });
