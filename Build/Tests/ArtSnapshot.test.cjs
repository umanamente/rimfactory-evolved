const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { snapshot, requireSame } = require('./ArtSnapshot.cjs');

function fixture(action) {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), 'rfe-snapshot-'));
    const write = (relative, content = 'original') => {
        const file = path.join(root, relative);
        fs.mkdirSync(path.dirname(file), { recursive: true });
        fs.writeFileSync(file, content);
        return file;
    };
    try { action(root, write); }
    finally { fs.rmSync(root, { recursive: true, force: true }); }
}

test('Snapshot boundaries cover ordinary art folders', () => {
    for (const folder of ['Artifacts', 'artifacts', 'bin', 'obj', 'node_modules']) {
        fixture((root, write) => {
            const source = 'Modules/A/Graphics/Art/Sources/' + folder + '/Sketch.svg';
            write(source);
            write('artifacts/build/Output.dll');
            write('solution.binlog');
            write('Modules/A/Module.xml');
            assert.deepEqual([...snapshot(root).keys()].sort(), [source, 'solution.binlog', 'Modules/A/Module.xml'].sort());
        });
    }
});

test('Snapshot mutations detect creation, deletion, timestamps and other outputs', () => {
    fixture((root, write) => {
        const relative = 'Modules/A/Graphics/Art/Sources/bin/Sketch.svg';
        const source = write(relative);
        const previousOutput = write('Modules/B/Graphics/Textures/One.png');
        const baseline = snapshot(root);
        const extra = write('Modules/A/Graphics/Art/Sources/extra');
        assert.throws(() => requireSame(baseline, snapshot(root)), /Unexpected file.*extra/);
        fs.unlinkSync(extra);
        fs.unlinkSync(source);
        assert.throws(() => requireSame(baseline, snapshot(root)), /Unexpected change.*Sketch.svg/);
        write(relative);
        fs.utimesSync(source, new Date(0), new Date(0));
        assert.throws(() => requireSame(baseline, snapshot(root)), /Unexpected change.*Sketch.svg/);
        const after = snapshot(root);
        fs.writeFileSync(previousOutput, 'foreign write');
        assert.throws(() => requireSame(after, snapshot(root)), /Unexpected change.*One.png/);
    });
});

test('Snapshot links refuse shared files and linked directories before export', () => {
    fixture((root, write) => {
        const source = write('Modules/A/Graphics/Art/Sources/Sketch.svg');
        const hardlink = path.join(root, 'hardlink.svg');
        fs.linkSync(source, hardlink);
        assert.throws(() => snapshot(root), /Hard-linked source/);
        fs.unlinkSync(hardlink);
        const linked = path.join(root, 'artifacts');
        fs.symlinkSync(path.dirname(source), linked, process.platform === 'win32' ? 'junction' : 'dir');
        assert.throws(() => snapshot(root), /Linked path/);
        fs.unlinkSync(linked);
        assert.equal(fs.readFileSync(source, 'utf8'), 'original');
    });
});
