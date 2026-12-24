# Releases

RimFactory Evolved has not been released. The version is 0.0.0 and the package is a development build. Publishing, tagging and uploading to the Workshop require the owner's direct decision each time.

## Prepare a candidate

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

Keep the previous package and its manifest. A save written by a newer version may contain values that an older version cannot read. Before you tell a player to return to an older version, check the save changes between the two. The safe instruction is to restore the save made before the update.
