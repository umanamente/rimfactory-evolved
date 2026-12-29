# Packaging

The game expects one directory with fixed names. The source tree is organized by feature. [Build/Packager](../../../Build/Packager/Program.cs) connects the two.

## What happens during Package

1. MSBuild compiles both assemblies and embeds the declared models.
2. The packager reads every `Module.xml` under Core, Modules and Compatibility. It rejects an unknown attribute, missing dependency, cycle or duplicate owner.
3. Files receive their destination from the default rules or a `Map` entry.
4. [Compositions.xml](../../../Build/Package/Compositions.xml) combines the few XML documents that several modules share.
5. `LoadFolders.xml` is assembled from the template and the module load rules.
6. The result is validated in a temporary directory.
7. The new directory and its manifest replace the previous pair under a lock.

The manifest beside the package records the source path and SHA-256 hash of each file. Use it to answer where a packaged file came from.

## Common failures

| Message about | Look at |
|---|---|
| Duplicate destination | Two modules own the same runtime path |
| Composition count | The number or order of elements in a shared XML file changed |
| Unowned runtime asset | A load scope has files but no matching rule |
| Embedded model mismatch | The assembly was built before the mesh changed |
| Unsupported LoadFolders version | The template names a game version that `About.xml` does not support. RimWorld refuses to upload such a mod |
| Exact spelling | A path differs only by letter case. Windows hides this, Linux does not |

## Contents that must be present

`LICENSE`, `LICENSES/`, `CREDITS.md` and `THIRD_PARTY_NOTICES.md` ship with the mod, and so do the list and the pictures of `RetexturePacks/`. The package holds two assemblies: the mod and the conflict dialog. Keep both paths, the conflict translations and `LoadFolders.xml` intact. Source artwork, export scripts, tests and documentation do not. The [module guide](../Modules/README.md) describes the manifest format in full.

## Workshop preview

`Build/Package/About/Preview.png` is optional. When it exists, the packager copies it to `About/Preview.png`. The file must be a PNG smaller than 1,000,000 bytes, otherwise packaging stops. Keep its editable source outside the package.
