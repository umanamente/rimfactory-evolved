// Generate the drone-control and direction glyphs with Node and @napi-rs/canvas.
const {readFileSync, writeFileSync} = require('node:fs');
const {join} = require('node:path');
const {createCanvas, loadImage} = require('@napi-rs/canvas');
const destination = join(__dirname, '../../Textures');
const check = process.argv.includes('--check');
const ring = 'M7.1 5.2a9 9 0 1 0 9.8 0';
const recall = 'M12 2v13m-3.6-3.6L12 15l3.6-3.6';
const permit = 'M12 15V2m-3.6 3.6L12 2l3.6 3.6';

function signal(color, arrow) {
  return '<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="-1 -1 26 26">' +
    '<g fill="none" stroke-linecap="round" stroke-linejoin="round">' +
    '<path stroke="#10191d" stroke-width="5" d="' + ring + arrow + '"/>' +
    '<path stroke="' + color + '" stroke-width="2.9" d="' + ring + arrow + '"/></g></svg>';
}

async function render() {
  const icons = {
    Control: readFileSync(join(__dirname, '../Sources/DroneControl.svg'), 'utf8'),
    RecallControl: signal('#f5786e', recall),
    LaunchControl: signal('#78e18e', permit)
  };
  for (const [name, svg] of Object.entries(icons)) {
    const canvas = createCanvas(128, 128);
    const image = await loadImage(Buffer.from(svg));
    canvas.getContext('2d').drawImage(image, 0, 0, 128, 128);
    const png = canvas.toBuffer('image/png');
    const file = join(destination, name + '.png');
    if (check) {
      if (!png.equals(readFileSync(file))) throw new Error('Out of date: ' + file);
    } else {
      writeFileSync(file, png);
    }
  }
}
render().catch(error => { console.error(error); process.exitCode = 1; });
