// Compile each view and its CutoutComplex material channel from the same paths.
const fs = require('node:fs/promises')
const path = require('node:path')
const assert = require('node:assert/strict')
const sharp = require('sharp')

const output = path.resolve(__dirname, '../../Textures')
const check = process.argv.includes('--check')
const masks = process.argv.find(arg => arg.startsWith('--svg-masks='))?.slice(12)

// Replace each layer's RGB with a constant, keeping its original alpha coverage.
// Painting the frame second removes any stone behind the timber or the lamps.
function materialMask(svg) {
  const filter = (id, red) => `
    <filter id="${id}" color-interpolation-filters="sRGB">
      <feColorMatrix type="matrix" values="0 0 0 0 ${red}  0 0 0 0 0  0 0 0 0 0  0 0 0 1 0"/>
    </filter>`
  return svg
    .replace('</title>', ' · material mask</title>')
    .replace('</defs>', filter('tint', 1) + filter('keep', 0) +
      '</defs>\n  <rect width="100%" height="100%" fill="black"/>')
    .replace('<g id="stone"', '<g id="stone" filter="url(#tint)"')
    .replace('<g id="fixed"', '<g id="fixed" filter="url(#keep)"')
}

async function render(svg, width, height) {
  const {data, info} = await sharp(Buffer.from(svg)).ensureAlpha().raw()
    .toBuffer({ resolveWithObject: true })
  assert.deepEqual([info.width, info.height, info.channels], [width, height, 4])
  return data
}

async function write(name, data, width, height) {
  const file = path.join(output, name + '.png')
  if (check) {
    const existing = await sharp(file).ensureAlpha().raw().toBuffer({resolveWithObject: true})
    assert.equal(existing.info.width, width)
    assert.equal(existing.info.height, height)
    assert(existing.data.equals(data), 'Outdated asset: ' + file)
  } else {
    await sharp(data, {raw: {width, height, channels: 4}}).png().toFile(file)
  }
}

async function exportView(direction) {
  const name = 'MiningShaft_' + direction
  const svg = await fs.readFile(path.join(__dirname, '../Sources', name + '.svg'), 'utf8')
  const side = direction === 'east' || direction === 'west'
  const [width, height] = side ? [192, 448] : [448, 192]
  const base = await render(svg, width, height)
  const maskSource = materialMask(svg)
  const mask = await render(maskSource, width, height)
  let tinted = 0
  for (let i = 0; i < mask.length; i += 4) {
    assert(mask[i+1] === 0 && mask[i+2] === 0 && mask[i+3] === 255, name)
    if (!mask[i]) continue
    const along = side ? Math.floor(i / 4 / width) : (i / 4) % width
    assert(along < 80 || along >= 368, 'Tint outside stone ends: ' + name)
    if (mask[i] > 127) tinted++
  }
  assert(tinted > 3000, 'Missing stone mask: ' + name)
  await write(name, base, width, height)
  await write(name + 'm', mask, width, height)
  if (masks && !check) await fs.writeFile(path.join(masks, name + 'm.svg'), maskSource)
  console.log(name, width, height, tinted, 'stone pixels')
}

async function main() {
  if (!check) {
    await fs.mkdir(output, {recursive: true})
    if (masks) await fs.mkdir(masks, {recursive: true})
  }
  for (const direction of ['north', 'south', 'east', 'west']) await exportView(direction)
}

main().catch(error => { console.error(error); process.exitCode = 1 })
