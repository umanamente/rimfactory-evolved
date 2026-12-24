// Run with Node.js 24 and sharp 0.35.5. Use --check to compare decoded pixels.
const assert = require('node:assert/strict')
const fs = require('node:fs/promises')
const path = require('node:path')
const sharp = require('sharp')

const assets = {
  Cultivator: 300, CultivatorII: 300, CultivatorWithSunLamp: 350, CultivatorIII: 300,
  Cultivator2: 300, CultivatorB18: 300, CultivatorXL: 300,
  CultivatorTools_Sprinkler: 320, CultivatorTools_SprinklerSpacer: 320
}

async function exportArt() {
  for (const [name, size] of Object.entries(assets)) {
    const file = path.join(__dirname, '../../Textures', name + '.png')
    const svg = await fs.readFile(path.join(__dirname, '../Sources', name + '.svg'))
    // Keep the shader's artwork grid, including the sun lamp's offset.
    const source = await sharp(svg).metadata()
    assert.equal(source.width, size, name)
    assert.equal(source.height, size, name)
    const pixels = await sharp(svg, { density: 288 }).resize(size, size).ensureAlpha().raw().toBuffer()
    if (process.argv.includes('--check')) {
      const { data, info } = await sharp(file).ensureAlpha().raw().toBuffer({ resolveWithObject: true })
      assert.equal(info.width, size, name)
      assert.equal(info.height, size, name)
      assert(pixels.equals(data), 'Outdated texture: ' + name)
    } else {
      await sharp(pixels, { raw: { width: size, height: size, channels: 4 } })
        .png({ compressionLevel: 9 }).toFile(file)
    }
    console.log(name, size)
  }
}

exportArt().catch(error => { console.error(error); process.exitCode = 1 })
