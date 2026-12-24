// Run with Node.js and sharp. Use --check to verify the generated command textures.
const assert = require('node:assert/strict');
const path = require('node:path');
const sharp = require('sharp');

const size = 256;
const names = ['HarvesterModeBoth', 'HarvesterModeShearing', 'HarvesterModeMilking'];

async function exportArt() {
    for (const name of names) {
        const source = path.join(__dirname, '../Sources', name + '.svg');
        const output = path.join(__dirname, '../../Textures', name + '.png');
        const pixels = await sharp(source, { density: 288 }).resize(size, size).ensureAlpha().raw().toBuffer();
        if (process.argv.includes('--check')) {
            const { data, info } = await sharp(output).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
            assert.equal(info.width, size, name);
            assert.equal(info.height, size, name);
            assert(pixels.equals(data), 'Outdated texture: ' + name);
        } else {
            await sharp(pixels, { raw: { width: size, height: size, channels: 4 } }).png().toFile(output);
        }
    }
}

exportArt().catch(error => { console.error(error); process.exitCode = 1; });
