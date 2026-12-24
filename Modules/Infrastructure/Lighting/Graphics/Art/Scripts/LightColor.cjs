// Run with Node and Playwright Chromium. Pass --check to verify the PNG files.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright-core');

const source = fs.readFileSync(path.join(__dirname, '../Sources/LightColor.svg'), 'utf8');
const output = path.join(__dirname, '../../Textures');
const variants = {
  Lamp: source.replaceAll('#ff64f0', '#fff2cc'),
  LampMagenta: source.replaceAll('#fff2cc', '#ff64f0'),
  LampMixed: source
};

async function main() {
  const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
  try {
    const page = await browser.newPage();
    for (const [name, svg] of Object.entries(variants)) {
      const png = await page.evaluate(async svg => {
        const image = new Image();
        image.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(svg);
        await image.decode();
        const canvas = document.createElement('canvas');
        canvas.width = canvas.height = 128;
        canvas.getContext('2d').drawImage(image, 0, 0, 128, 128);
        return canvas.toDataURL('image/png').split(',')[1];
      }, svg);
      const file = path.join(output, name + '.png');
      const bytes = Buffer.from(png, 'base64');
      if (process.argv.includes('--check')) {
        assert.deepEqual(fs.readFileSync(file), bytes, `Outdated texture: ${file}`);
      } else {
        fs.writeFileSync(file, bytes);
      }
    }
  } finally {
    await browser.close();
  }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
