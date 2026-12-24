// Check the four approved PNG exports without depending on a particular SVG rasterizer.
const {createHash} = require('node:crypto');
const {readFileSync} = require('node:fs');
const {join} = require('node:path');

const expected = {
  ExtractionCommand: '5c88ffea3d5ebc0ab40fb58e2c89b0381eaff496be52191f72272b077562169e',
  ExtractionForbidden: 'a3337f42c6d2d3b732a9258f1dd5644a61b78de3b98d2b0853d87b0afc95192f',
  ExtractionPortion: 'a0aba47687456d4dae4d9f64671f60d46c236c7cfbd373d19d38d2b78da9c9a9',
  ExtractionWork: '621c1ca9a5d7764399dd26eee46ac7c3d704becb2b7187e6e76756ba2fc043ac',
};

if (Object.keys(expected).length !== 4) throw new Error('Expected four extraction icons');
for (const [name, hash] of Object.entries(expected)) {
  const file = join(__dirname, '../../Textures', name + '.png');
  const actual = createHash('sha256').update(readFileSync(file)).digest('hex');
  if (actual !== hash) throw new Error('Unexpected extraction icon: ' + file);
}
