const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { createHash } = require('node:crypto');
const { spawnSync } = require('node:child_process');
const sharp = require('sharp');
const { createCanvas, loadImage } = require('@napi-rs/canvas');
const targets = require('./ArtExports.json');
const { verifyRoutes } = require('./ArtManifest.cjs');

const root = fs.realpathSync(path.resolve(__dirname, '../..'));
const temp = fs.realpathSync(os.tmpdir());
assert.equal(path.dirname(root), temp, 'Run this regression in a disposable workflow checkout');
assert.match(path.basename(root), /^rfe-workflow-[a-f0-9]+$/, 'Expected a disposable workflow checkout');
const { snapshot: snapshotTree, requireSame } = require('./ArtSnapshot.cjs');
const relative = file => path.relative(root, file).split(path.sep).join('/');
const hash = file => createHash('sha256').update(fs.readFileSync(file)).digest('hex');
const snapshot = () => snapshotTree(root);

function run(executable, args) {
    const result = spawnSync(executable, args, { cwd: root, stdio: 'inherit' });
    if (result.error) throw result.error;
    assert.equal(result.status, 0, executable + ' failed: ' + args.join(' '));
}

async function pixels(file, canvasCodec) {
    if (canvasCodec) {
        const image = await loadImage(fs.readFileSync(file));
        const canvas = createCanvas(image.width, image.height);
        const context = canvas.getContext('2d');
        context.drawImage(image, 0, 0);
        return { width: image.width, height: image.height,
            data: Buffer.from(context.getImageData(0, 0, image.width, image.height).data) };
    }
    const { info, data } = await sharp(file).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
    assert.equal(info.channels, 4, file);
    return { width: info.width, height: info.height, data };
}

async function main() {
    assert.equal(targets.length, 16);
    for (const field of ['source', 'package'])
        assert.equal(new Set(targets.map(t => t[field].toLowerCase())).size, targets.length, 'Duplicate ' + field);
    const groups = Map.groupBy(targets, t => t.script);
    assert.deepEqual([...groups.values()].map(g => g.length).sort((a, b) => a - b), [2, 14]);

    const baseline = snapshot();
    const reserved = fs.mkdtempSync(path.join(temp, 'rfe-art-originals-'));
    console.log('Original images: ' + reserved);
    for (const t of targets) {
        assert(baseline.has(t.source), 'Missing expected source: ' + t.source);
        assert.equal(relative(path.resolve(root, t.source)), t.source, 'Invalid target path: ' + t.source);
        assert.equal(relative(path.resolve(root, t.script)), t.script, 'Invalid exporter path: ' + t.script);
        assert(baseline.has(t.script), 'Missing exporter: ' + t.script);
        for (const input of [t.source, t.script]) {
            const file = path.join(root, input);
            assert.equal(relative(fs.realpathSync(file)), input, 'Linked or mis-cased input: ' + input);
            assert(fs.lstatSync(file).isFile(), 'Expected a regular input: ' + input);
        }
    }

    for (const script of groups.keys()) {
        run(process.execPath, [script, '--check']);
        requireSame(baseline, snapshot());
    }

    const original = new Map(targets.map((t, i) => [t.source, path.join(reserved, i + '.png')]));
    for (let round = 1; round <= 2; round++) {
        const hold = round === 1 ? reserved : fs.mkdtempSync(path.join(temp, 'rfe-art-repeat-'));
        for (const [i, t] of targets.entries()) {
            fs.renameSync(path.join(root, t.source), path.join(hold, i + '.png'));
        }
        let before = snapshot();
        for (const t of targets)
            assert(!before.has(t.source), 'Target was not removed from the checkout: ' + t.source);

        for (const [script, group] of groups) {
            run(process.execPath, [script]);
            const after = snapshot();
            const generated = new Set(group.map(t => t.source));
            for (const t of group) {
                assert(after.has(t.source), 'Exporter omitted expected target: ' + t.source);
                const expected = await pixels(original.get(t.source), t.codec === 'canvas');
                const actual = await pixels(path.join(root, t.source), t.codec === 'canvas');
                assert.equal(actual.width, expected.width, t.source + ' width');
                assert.equal(actual.height, expected.height, t.source + ' height');
                assert(actual.data.equals(expected.data), 'RGBA differs: ' + t.source);
            }
            requireSame(before, new Map([...after].filter(([file]) => !generated.has(file))));
            run(process.execPath, [script, '--check']);
            requireSame(after, snapshot());
            before = after;
        }
        assert.deepEqual([...before.keys()].sort(), [...baseline.keys()].sort(), 'Project asset paths changed');
        console.log('Art export round ' + round + ' verified all 16 targets');
    }

    run('dotnet', ['build', 'Build/ProjectRimFactory.csproj', '-c', 'Release', '-t:Package']);
    const packageRoot = path.join(root, 'artifacts/package/RimFactoryEvolved');
    const manifest = JSON.parse(fs.readFileSync(path.join(root, 'artifacts/package/manifest.json'), 'utf8'));
    verifyRoutes(manifest, targets,
        source => hash(path.join(root, source)), name => hash(path.join(packageRoot, name)));
    console.log('Art exports and package routes PASS');
}

main().catch(error => { console.error(error); process.exitCode = 1; });
