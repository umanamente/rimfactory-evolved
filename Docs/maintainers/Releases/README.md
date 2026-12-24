# Releases

GitHub Actions builds every commit. A commit in `main` that changes the mod also becomes a version and goes to the Steam Workshop. The Workshop item is public, so subscribers receive every version.

## Versions

[release.py](../../../Build/Release/release.py) reads the commit titles since the last tag and raises one number. The largest change decides.

| Commit title | Example | Version 1.4.2 becomes |
|---|---|---|
| `feat: …` | `feat(belts): add a bridge` | 1.5.0 |
| `fix: …`, `perf: …`, `revert: …` | `fix(storage): keep a refused stack` | 1.4.3 |
| `feat!: …`, or `BREAKING CHANGE: ` in the text | `feat!: drop old saves` | 2.0.0 |
| Anything else, or the scopes `ci`, `test`, `promo`, `docs`, `release` | `docs: explain ports` | No release |

To choose the number yourself, use Actions → **Build and release** → Run workflow. A run without new features or fixes gets the note "Maintenance update.", so edit the note in the GitHub release and on Steam afterwards.

The source keeps version 0.0.0. The number is written into `About.xml`, `Manifest.xml` and the assembly during the release build, so no commit is needed for it.

## What happens to a commit

| Workflow | Does |
|---|---|
| [build.yml](../../../.github/workflows/build.yml) | Builds the package, runs the offline tests and keeps the package for 7 days. In `main` a new version gets a tag and a GitHub release with the same package |
| [steam.yml](../../../.github/workflows/steam.yml) | Takes the package from that release and updates the Workshop item with the change note. Page texts, pictures and visibility are not touched |

A failed test stops the release. GitHub cannot run the tests inside the game, so run them before pushing a risky change.

## Steam sign-in

The upload needs two repository secrets: `STEAM_USERNAME` and `STEAM_CONFIG_VDF`, the base64 text of `config/config.vdf` from a steamcmd that has signed in. This file gives access to the Steam account. Keep it out of the repository, chats and logs. Without the secrets the release is made and the upload is skipped with a warning.

When Steam refuses the login, sign in with steamcmd again and replace `STEAM_CONFIG_VDF`. Then run **Send a release to Steam** with the tag that was not sent.

## Prepare a major release

1. Choose the commit and confirm that the tree is clean.
2. Build in a fresh clone, then run Package, unit tests, performance tests, `--catalogs` and `--docs`.
3. Run the [machine, logistics and recovery](../Testing/Integration.md) suites against that package.
4. Run the [compatibility](../Testing/Compatibility.md), [migration](../Testing/Migration.md) and [interface](../Testing/Interface.md) suites.
5. Read the logs. A passing scenario with a new error in the log is not a pass.
6. Compare the package manifest with the last accepted candidate and explain each unexpected file.
7. Check the licenses, credits, preview image, package ID, supported game version and dependencies.
8. Record the commit, manifest hash, game build and result of each suite.

This repository starts from a single checked commit. The earlier development history is kept in a private archive, because older commits offer the project contributions under MIT and contain imported files that were later replaced. Do not push branches, tags or release files from that history here. Put the Ludeon disclaimer from the [notices](../../../THIRD_PARTY_NOTICES.md#rimworld) and a link to the [license](../../../LICENSE) on the Workshop page.

If a fix is needed, choose a new commit and repeat the affected checks. Test the exact package that will be uploaded. A later rebuild is a different candidate.

## Roll back

Run **Send a release to Steam** with the tag of the older version. Keep the previous package and its manifest. A save written by a newer version may contain values that an older version cannot read. Before you tell a player to return to an older version, check the save changes between the two. The safe instruction is to restore the save made before the update.
