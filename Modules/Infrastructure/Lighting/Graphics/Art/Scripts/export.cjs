// Run with Node.js and sharp 0.35.6. Pass --check to verify without writing.
const assert = require('node:assert/strict')
const fs = require('node:fs/promises')
const path = require('node:path')
const sharp = require('sharp')

const output = path.resolve(__dirname, '../../Textures')
const check = process.argv.includes('--check')
const source = name => fs.readFile(path.join(__dirname, '../Sources', name + '.svg'), 'utf8')

async function render(name, svg, size) {
  const pixels = await sharp(Buffer.from(svg), { density: 288 })
    .resize(size, size).ensureAlpha().raw().toBuffer()
  const file = path.join(output, name + '.png')
  if (check) {
    const { data, info } = await sharp(file).ensureAlpha().raw().toBuffer({ resolveWithObject: true })
    assert.equal(info.width, size, name)
    assert.equal(info.height, size, name)
    assert(pixels.equals(data), 'Outdated texture: ' + name)
  } else {
    await sharp(pixels, { raw: { width: size, height: size, channels: 4 } })
      .png({ compressionLevel: 9 }).toFile(file)
  }
}

async function wall(name) {
  const bar = await source(name)
  assert(bar.includes('viewBox="0 0 96 24"'), name)
  const sheet = (size, body) => `<svg xmlns="http://www.w3.org/2000/svg"
    xmlns:xlink="http://www.w3.org/1999/xlink" width="${size}" height="${size}" viewBox="0 0 256 256">
    <defs><symbol id="bar" viewBox="0 0 96 24">${bar.slice(bar.indexOf('>') + 1, bar.lastIndexOf('</svg>'))}</symbol></defs>
    ${body}</svg>`

  // Graphic_Linked2 numbers tiles from the lower left, with one bit per exposed face.
  const faces = [[32, 5], [58.5, 32], [32, 52], [5.5, 32]]
  let atlas = ''
  for (let tile = 0; tile < 16; tile++) {
    const x = tile % 4 * 64
    const y = (3 - Math.floor(tile / 4)) * 64
    const mask = tile || 4 // The unlinked preview uses the south face.
    faces.forEach(([dx, dy], side) => {
      if (mask & (1 << side)) {
        atlas += `<use xlink:href="#bar" x="-12" y="-3" width="24" height="6"
          transform="translate(${x + dx} ${y + dy}) rotate(${side * 90})"/>`
      }
    })
  }
  await render(name, sheet(512, atlas), 512)
  const icon = '<use xlink:href="#bar" x="20" y="91" width="216" height="54"/>'
  await render(name + 'Icon', sheet(128, icon), 128)
}

async function main() {
  await render('IndustrialLamp', await source('IndustrialLamp'), 128)
  await render('FloorSpotlight', await source('FloorSpotlight'), 64)
  await wall('WallLight')
  await wall('SunWallLight')
  console.log(check ? 'Verified six lighting textures.' : 'Exported six lighting textures.')
}

main().catch(error => { console.error(error); process.exitCode = 1 })
