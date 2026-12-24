const assert = require('node:assert/strict');
const path = require('node:path');

function isCanonical(value) {
    return typeof value === 'string' && !value.includes('\\') && !value.includes(':') &&
        value.split('/').every(part => part && part !== '.' && part !== '..');
}

function isAssemblySource(source, destination) {
    if (typeof source !== 'string') return false;
    // SDK output can be outside the checkout. Only the leading root or parent segments are special.
    let relative;
    if (source.startsWith('//')) {
        relative = source.slice(2);
        if (relative.split('/').length < 3) return false; // UNC server, share and filename
    } else if (/^[A-Za-z]:\//.test(source)) {
        relative = source.slice(3);
    } else if (source.startsWith('/')) {
        relative = source.slice(1);
    } else {
        relative = source.replace(/^(?:\.\.\/)+/, '');
    }
    return isCanonical(relative) &&
        path.posix.basename(relative).toLowerCase() === path.posix.basename(destination).toLowerCase();
}

function verifyRoutes(manifest, targets, sourceHash, packageHash) {
    for (const entry of manifest) {
        assert(isCanonical(entry.Path), 'Noncanonical Path: ' + entry.Path);
        const assembly = /^(?:Conflict\/)?Assemblies\/[^/]+\.dll$/i.test(entry.Path);
        assert(assembly ? isAssemblySource(entry.Source, entry.Path) : isCanonical(entry.Source),
            'Noncanonical Source: ' + entry.Source);
    }
    const paths = Map.groupBy(manifest, entry => entry.Path.toLowerCase());
    const sources = Map.groupBy(manifest, entry => entry.Source.toLowerCase());
    for (const [name, entries] of paths)
        assert.equal(entries.length, 1, 'Duplicate runtime path: ' + name);
    for (const target of targets) {
        const matches = paths.get(target.package.toLowerCase()) ?? [];
        assert.equal(matches.length, 1, 'Missing or duplicate runtime image: ' + target.package);
        const entry = matches[0];
        assert.equal(entry.Path, target.package, 'Package path: ' + target.source);
        assert.equal(entry.Source, target.source, 'Source path: ' + target.package);
        assert.equal(entry.Owner, target.owner, 'Owner: ' + target.package);
        assert.equal(sources.get(target.source.toLowerCase()).length, 1, 'Duplicate source route: ' + target.source);
        assert.equal(entry.SHA256, sourceHash(target.source), 'Manifest hash: ' + target.package);
        assert.equal(entry.SHA256, packageHash(target.package), 'Package hash: ' + target.package);

        const basename = path.posix.basename(target.package);
        if (basename === 'StorageCommand.png' || basename.startsWith('TablePart_'))
            assert(!paths.has(('Textures/' + basename).toLowerCase()), 'Obsolete runtime path: Textures/' + basename);
    }
}

module.exports = { verifyRoutes };
