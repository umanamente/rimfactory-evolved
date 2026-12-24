const { test } = require('node:test');
const assert = require('node:assert/strict');
const { verifyRoutes } = require('./ArtManifest.cjs');
const targets = require('./ArtExports.json');

function fixture() {
    return targets.map(t => ({ Path: t.package, Source: t.source, Owner: t.owner, SHA256: 'hash:' + t.source }));
}

function verify(rows) {
    verifyRoutes(rows, targets, source => 'hash:' + source,
        name => 'hash:' + targets.find(t => t.package === name).source);
}

test('The approved routes and unrelated images with the same filename coexist', () => {
    const rows = fixture();
    rows.push({ Path: 'Textures/AuditOther/IoIcon.png', Source: 'Modules/Other/IoIcon.png', Owner: 'Other', SHA256: 'other' });
    verify(rows);
});

for (const [name, change, message] of [
    ['missing', rows => rows.shift(), /Missing or duplicate/],
    ['duplicate path', rows => rows.push({ ...rows[0] }), /Duplicate runtime path/],
    ['path case', rows => { rows[0].Path = rows[0].Path.toLowerCase(); }, /Package path/],
    ['source case', rows => { rows[0].Source = rows[0].Source.toLowerCase(); }, /Source path/],
    ['source repeated', rows => rows.push({ ...rows[0], Path: 'Textures/Other.png' }), /Duplicate source route/],
    ['swapped source', rows => { rows[0].Source = rows[1].Source; }, /Source path/],
    ['wrong owner', rows => { rows[0].Owner = 'Other'; }, /Owner/],
    ['wrong hash', rows => { rows[0].SHA256 = 'other'; }, /Manifest hash/],
    ['obsolete storage path', rows => rows.push({ ...rows[0], Source: 'Other', Path: 'Textures/StorageCommand.png' }), /Obsolete runtime path/],
    ['obsolete part path', rows => rows.push({ ...rows[0], Source: 'Other', Path: 'Textures/TablePart_PRF_DataDisk.png' }), /Obsolete runtime path/]
]) {
    test('Reject ' + name, () => {
        const rows = fixture();
        change(rows);
        assert.throws(() => verify(rows), message);
    });
}

test('Reject corrupted packaged bytes', () => {
    assert.throws(() => verifyRoutes(fixture(), targets, source => 'hash:' + source, () => 'bad'), /Package hash/);
});

test('Noncanonical image routes fail before reading files', () => {
    for (const field of ['Path', 'Source']) {
        for (const alter of [
            value => value.replaceAll('/', '\\'),
            value => './' + value,
            value => '/' + value,
            value => 'C:/' + value,
            value => value.replace('/', '//'),
            value => value.replace('/', '/./'),
            value => value.replace('/', '/../'),
            value => value + '/'
        ]) {
            for (const duplicate of [false, true]) {
                const rows = fixture();
                const target = rows.find(row => row.Path.endsWith('/IoIcon.png'));
                const invalid = { ...target };
                invalid[field] = alter(invalid[field]);
                if (duplicate) {
                    if (field === 'Source') invalid.Path = 'Textures/Other/IoIcon.png';
                    else invalid.Source = 'Modules/Other/IoIcon.png';
                    rows.push(invalid);
                } else Object.assign(target, invalid);
                let reads = 0;
                assert.throws(() => verifyRoutes(rows, targets, () => { reads++; }, () => { reads++; }),
                    /Noncanonical.*IoIcon\.png/);
                assert.equal(reads, 0);
            }
        }
    }
    const rows = fixture();
    rows.push({ Path: 'Defs/Generated.xml', Source: 'Generated XML', Owner: 'Build' });
    rows.push({ Path: 'Assemblies/Main.dll', Source: '../../other/bin/Main.dll', Owner: 'Build' });
    rows.push({ Path: 'Textures/Other.v2/IoIcon.png', Source: 'Modules/Other/IoIcon.png', Owner: 'Other' });
    verify(rows);
});

test('Combined source aliases fail even with a non-image destination', () => {
    const source = fixture().find(row => row.Path.endsWith('/IoIcon.png')).Source;
    for (const alias of [source + '/', source + '/.', source + '/../IoIcon.png/',
        source.replaceAll('/', '\\\\') + '/']) {
        for (const extra of [false, true]) {
            const rows = fixture();
            const row = { Path: 'Defs/Other.xml', Source: 'Modules/Other/Data/Defs/Other.xml', Owner: 'Other' };
            rows.push(row);
            if (extra) rows.push({ ...row, Path: 'Defs/Added.xml', Source: alias });
            else row.Source = alias;
            let reads = 0;
            assert.throws(() => verifyRoutes(rows, targets, () => { reads++; }, () => { reads++; }),
                /Noncanonical Source.*IoIcon\.png/);
            assert.equal(reads, 0);
        }
    }
});

test('Combined source aliases preserve valid non-image and SDK routes', () => {
    const rows = fixture();
    rows.push({ Path: 'Defs/Generated.xml', Source: 'Generated XML', Owner: 'Build' },
        { Path: 'Defs/Other.xml', Source: 'Modules/Other.v2/Data/Defs/Other.xml', Owner: 'Other' },
        { Path: 'Textures/Other.v2/IoIcon.png', Source: 'Modules/Other.v2/Graphics/Textures/IoIcon.png', Owner: 'Other' },
        { Path: 'Assemblies/Main.dll', Source: '../../SDK alternate/bin/Main.dll', Owner: 'Build' },
        { Path: 'Conflict/Assemblies/Conflict.dll', Source: 'D:/SDK alternate/bin/Conflict.dll', Owner: 'Build' });
    verify(rows);
});

test('Combined source aliases cannot use the assembly exception for PNG sources', () => {
    for (const suffix of ['', '/', '/.']) {
        const rows = fixture();
        const source = rows.find(row => row.Path.endsWith('/IoIcon.png')).Source;
        rows.push({ Path: 'Assemblies/Main.dll', Source: '../' + source + suffix, Owner: 'Build' });
        let reads = 0;
        assert.throws(() => verifyRoutes(rows, targets, () => { reads++; }, () => { reads++; }),
            /Noncanonical Source.*IoIcon\.png/);
        assert.equal(reads, 0);
    }
});

test('Assembly routes reject malformed SDK paths and non-matching sources before reading images', () => {
    for (const destination of ['Assemblies/Main.dll', 'Conflict/Assemblies/Conflict.dll']) {
        const name = destination.split('/').at(-1);
        for (const source of [
            'artifacts/build/' + name + '/', '../SDK//' + name, 'D:/SDK/./' + name,
            'SDK/../' + name, 'D:/../' + name, 'SDK\\bin/' + name, 'D:SDK/' + name,
            'Modules/Power/Batteries/Graphics/Textures/Battery16k_Broken_east.png',
            'Generated XML', 'artifacts/build/Other.dll', null
        ]) {
            const rows = fixture();
            rows.push({ Path: destination, Source: source, Owner: 'Build' });
            let reads = 0;
            const sourceHash = file => { reads++; return 'hash:' + file; };
            const packageHash = file => { reads++; return rows.find(row => row.Path === file).SHA256; };
            assert.throws(() => verifyRoutes(rows, targets, sourceHash, packageHash),
                error => error.message.includes('Noncanonical Source: ' + source), String(source));
            assert.equal(reads, 0);
        }
    }
});

test('Assembly routes allow local, parent-relative and absolute SDK paths', () => {
    for (const prefix of ['artifacts/build/', '../../SDK output/', 'D:/SDK output/', '/tmp/sdk/', '//server/share/sdk/']) {
        const rows = fixture();
        rows.push({ Path: 'Assemblies/Main.dll', Source: prefix + 'Main.dll', Owner: 'Build' },
            { Path: 'Conflict/Assemblies/Conflict.dll', Source: prefix + 'Conflict.dll', Owner: 'Build' });
        verify(rows);
    }
});
