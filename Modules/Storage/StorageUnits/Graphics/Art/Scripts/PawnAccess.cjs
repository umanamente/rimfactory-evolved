// Export the storage access toggle with Node and Playwright Chromium.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright-core');

async function main() {
  const hand = fs.readFileSync(path.join(__dirname, '../Sources/PawnAccess.png')).toString('base64');
  const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
  try {
    const page = await browser.newPage();
    for (const blocked of [false, true]) {
      const png = await page.evaluate(async ({ hand, blocked }) => {
        const image = new Image();
        image.src = 'data:image/png;base64,' + hand;
        await image.decode();
        const canvas = document.createElement('canvas');
        const size = canvas.width = canvas.height = 128;
        const ctx = canvas.getContext('2d');
        ctx.imageSmoothingQuality = 'high';
        // Command_Toggle draws the green check or red cross in the top right.
        if (blocked) ctx.filter = 'grayscale(83%) brightness(88%)';
        ctx.drawImage(image, 0, 0, size, size);
        return canvas.toDataURL('image/png').split(',')[1];
      }, { hand, blocked });
      const file = path.join(__dirname, '../../Textures', blocked ? 'dsuBlocked.png' : 'dsu.png');
      const bytes = Buffer.from(png, 'base64');
      if (process.argv.includes('--check')) {
        assert.deepEqual(fs.readFileSync(file), bytes, 'Outdated texture: ' + file);
      } else {
        fs.writeFileSync(file, bytes);
      }
    }
  } finally {
    await browser.close();
  }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
