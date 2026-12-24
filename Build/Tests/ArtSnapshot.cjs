const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { createHash } = require('node:crypto');

const ignored = new Set(['.git', '.local', 'artifacts']);
const hash = file => createHash('sha256').update(fs.readFileSync(file)).digest('hex');

function snapshot(root) {
    const result = new Map();
    const relative = file => path.relative(root, file).split(path.sep).join("/");
    function visit(directory) {
        for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
            const file = path.join(directory, entry.name);
            assert(!entry.isSymbolicLink(), 'Linked path: ' + file);
            if (directory === root && entry.isDirectory() && ignored.has(entry.name.toLowerCase())) continue;
            if (entry.isDirectory()) visit(file);
            else {
                assert(entry.isFile(), 'Expected a regular file: ' + file);
                const info = fs.statSync(file, { bigint: true });
                assert.equal(info.nlink, 1n, 'Hard-linked source: ' + file);
                result.set(relative(file), { hash: hash(file), mtime: info.mtimeNs });
            }
        }
    }
    visit(root);
    return result;
}

function requireSame(before, after) {
    for (const [file, info] of before)
        assert.deepEqual(after.get(file), info, 'Unexpected change: ' + file);
    for (const file of after.keys())
        assert(before.has(file), 'Unexpected file: ' + file);
}

module.exports = { snapshot, requireSame };
