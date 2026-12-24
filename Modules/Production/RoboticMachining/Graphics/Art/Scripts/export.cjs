// Run with Node.js 24 and sharp 0.35.5. Use --check to compare RGBA without writing.
const assert = require('node:assert/strict')
const fs = require('node:fs/promises')
const path = require('node:path')
const sharp = require('sharp')

const tableOutput = path.resolve(__dirname, '../../Textures')
const partsOutput = path.resolve(__dirname, '../../../../../Components/Graphics/Textures')
const check = process.argv.includes('--check')

// Source sheet rectangles at 128 units per tile, including drawSize padding.
const views = [
  ['north',   0,   0, 448, 192],
  ['south',   0, 256, 448, 192],
  ['east',  480,   0, 192, 448],
  ['west',  704,   0, 192, 448]
]

async function exportPng(output, name, source, width, height) {
  const target = path.join(output, name + '.png')
  const { data, info } = await source.resize(width, height).ensureAlpha().raw()
    .toBuffer({ resolveWithObject: true })
  assert.deepEqual([info.width, info.height, info.channels], [width, height, 4], name)
  if (check) {
    let existing
    try {
      existing = await sharp(target).ensureAlpha().raw().toBuffer({ resolveWithObject: true })
    } catch (error) {
      throw new Error('Cannot read PNG: ' + target, { cause: error })
    }
    assert.equal(existing.info.width, width, target)
    assert.equal(existing.info.height, height, target)
    assert(existing.data.equals(data), 'Outdated PNG: ' + target)
  } else {
    await fs.mkdir(output, { recursive: true })
    await sharp(data, { raw: { width, height, channels: 4 } })
      .png({ compressionLevel: 9 }).toFile(target)
  }
  console.log(name, width, height)
}

// The inserts are the same source illustrations used by the component boxes.
// Only the display texture loses the packing foam. No extraction runs in game.
const parts = {
  PRF_RoboticArm: 'robotic-arm',
  PRF_DroneModule: 'drone-module',
  PRF_ElectronicChip_I: 'basic-ai-chip',
  PRF_ElectronicChip_II: 'advanced-ai-core',
  PRF_ElectronicChip_III: 'qubit-processor',
  PRF_MachineFrame_I: 'small-frame',
  PRF_MachineFrame_II: 'medium-frame',
  PRF_MachineFrame_III: 'large-frame',
  PRF_DataDisk: 'data-reel'
}

async function displayPart(insert) {
  const source = path.resolve(__dirname, '../../../../../Components/Graphics/Art/Sources/inserts', insert + '.png')
  const { data, info } = await sharp(source).ensureAlpha().raw().toBuffer({ resolveWithObject: true })
  // Flood from the warm white liner through its contact shadow. The ink
  // contour stops the flood before it reaches silver highlights on the part.
  const queue = []
  const clear = i => {
    if (!data[i + 3] || Math.min(data[i], data[i + 1], data[i + 2]) < 100) return
    data[i + 3] = 0
    queue.push(i)
  }
  for (let i = 0; i < data.length; i += 4) {
    const r = data[i], g = data[i + 1], b = data[i + 2]
    if (i === 0 || (insert !== 'data-reel' && r >= 240 && g >= 232 && b >= 218 && r - b >= 7)) clear(i)
  }
  const row = info.width * 4
  while (queue.length) {
    const i = queue.pop()
    if (i % row) clear(i - 4)
    if ((i + 4) % row) clear(i + 4)
    if (i >= row) clear(i - row)
    if (i + row < data.length) clear(i + row)
  }
  const part = await sharp(data, { raw: info }).resize(240, 240, {
    fit: 'contain', background: '#00000000'
  }).extend({ top: 8, left: 8, right: 8, bottom: 8, background: '#00000000' }).png().toBuffer()
  // Bake the luminous rim once. The fragment shader then needs one texture lookup.
  const mask = await sharp(part).extractChannel('alpha').erode(4).blur(1).raw().toBuffer()
  const rim = await sharp({ create: { width: 256, height: 256, channels: 3, background: '#98e5e0' } })
    .joinChannel(mask, { raw: { width: 256, height: 256, channels: 1 } }).png().toBuffer()
  return sharp(rim).composite([{ input: part }])
}

async function main() {
  for (const [def, insert] of Object.entries(parts)) {
    await exportPng(partsOutput, 'TablePart_' + def, await displayPart(insert), 256, 256)
  }
  const scale = 3
  const svg = name => sharp(path.join(__dirname, '../Sources', name + '.svg'), { density: 72 * scale })
  const sheet = svg('TableRobotics')
  for (const [direction, x, y, width, height] of views) {
    const view = sheet.clone().extract({
      left: x * scale, top: y * scale, width: width * scale, height: height * scale
    })
    await exportPng(tableOutput, 'TableRobotics_' + direction, view, width, height)
  }
  await exportPng(tableOutput, 'TableRoboticsIcon', svg('TableRoboticsIcon'), 224, 96)
}

main().catch(error => { console.error(error); process.exitCode = 1 })
