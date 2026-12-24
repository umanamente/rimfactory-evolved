// Check the PNG exports of the Arm settings window without depending on a particular SVG rasterizer.
// Pass --render to redraw them from their SVG with Node and @napi-rs/canvas, then record the new hashes.
const {createHash} = require('node:crypto');
const {readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');

const textures = join(__dirname, '../../Textures');
const drawn = ['ExtractionCommand', 'JobEverything', 'JobKeep', 'JobBatches'];
const expected = {
  ExtractionCommand: 'a60c601a1e25772a652318c741ba8861bec8dc155cec01f61c782fd399aa493a',
  ExtractionWork: '621c1ca9a5d7764399dd26eee46ac7c3d704becb2b7187e6e76756ba2fc043ac',
  JobBatches: '9d328e0d4cb01e7a2d8b371ff864f7abd4f19ce2fc7b6aeaf6e419d7ca91b61a',
  JobEverything: 'edee53900db0781005e78cc46b59ed9870cacaabb698e95ff0a32c38cc59a98e',
  JobKeep: 'd0d882efa4fc66abd7f7b943f57606f083370c25f4e5a24cac13df5aefa36ae5',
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
