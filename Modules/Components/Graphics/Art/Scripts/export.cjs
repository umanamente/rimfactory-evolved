const assert = require('node:assert/strict')
const fs = require('node:fs/promises')
const path = require('node:path')
const sharp = require('sharp')

const destinations = {
  "Resources/PRF_FishFood": "../../../../Agriculture/Aquaculture/Graphics/Textures/PRF_FishFood.png",
  "Common/RoboticArm": "../../Textures/RoboticArm.png",
  "Common/WeakAICore": "../../Textures/WeakAICore.png",
  "Common/MachineFrameSmall": "../../Textures/MachineFrameSmall.png",
  "Common/RFE_PackedDrone": "../../../../Drones/Graphics/Textures/RFE_PackedDrone.png",
  "SAL3/datadisk": "../../../../Production/RecipeDatabase/Graphics/Textures/datadisk.png",
  "Common/MachineFrame": "../../Textures/MachineFrame.png",
  "Common/MachineFrameLarge": "../../Textures/MachineFrameLarge.png",
  "Common/AdvancedAICore": "../../Textures/AdvancedAICore.png",
  "Common/UltraAiCore": "../../Textures/UltraAiCore.png",
  "SAL3/datadisk_m": "../../../../Production/RecipeDatabase/Graphics/Textures/datadisk_m.png"
}
const check = process.argv.includes('--check')

// Keep the packaging stable when a trader or another mod changes the price.
const grey = '#888E94'
const blue = '#407CCD'
const orange = '#E98935'
const boxes = [
  ['fish-food',        'Resources/PRF_FishFood',   grey],
  ['robotic-arm',      'Common/RoboticArm',        grey],
  ['basic-ai-chip',    'Common/WeakAICore',        grey],
  ['small-frame',      'Common/MachineFrameSmall', grey],
  ['drone-module',     'Common/RFE_PackedDrone',   blue],
  ['data-reel',        'SAL3/datadisk',            blue],
  ['medium-frame',     'Common/MachineFrame',      blue],
  ['large-frame',      'Common/MachineFrameLarge', orange],
  ['advanced-ai-core', 'Common/AdvancedAICore',    orange],
  ['qubit-processor',  'Common/UltraAiCore',       orange],
]

async function write(name, svg) {
  const file = path.resolve(__dirname, destinations[name])
  const { data, info } = await sharp(Buffer.from(svg)).ensureAlpha().raw()
    .toBuffer({ resolveWithObject: true })
  assert.deepEqual([info.width, info.height, info.channels], [256, 256, 4])
  if (check) {
    const saved = await sharp(file).ensureAlpha().raw().toBuffer({ resolveWithObject: true })
    assert.equal(saved.info.width, info.width)
    assert.equal(saved.info.height, info.height)
    assert(data.equals(saved.data), 'Outdated texture: ' + name)
  } else {
    await fs.mkdir(path.dirname(file), { recursive: true })
    await sharp(data, { raw: info }).png({ compressionLevel: 9 }).toFile(file)
  }
}

async function main() {
  const template = await fs.readFile(path.join(__dirname, '../Sources/ComponentBox.svg'), 'utf8')
  assert(template.includes('color="#888E94"') && template.includes('inserts/basic-ai-chip.png'),
    'Missing box color or insert in the SVG template')
  for (const [insert, name, color] of boxes) {
    const png = await fs.readFile(path.join(__dirname, '../Sources/inserts', insert + '.png'))
    const svg = template
      .replace('color="#888E94"', 'color="' + color + '"')
      .replace('inserts/basic-ai-chip.png', 'data:image/png;base64,' + png.toString('base64'))
    await write(name, svg)
  }
  // CutoutComplex uses the red channel for the reel's random color.
  await write('SAL3/datadisk_m', `<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256">
    <rect width="256" height="256" fill="black"/>
    <rect x="117" y="186" width="22" height="25" rx="3" fill="red"/>
  </svg>`)
}

main().catch(error => { console.error(error); process.exitCode = 1 })
