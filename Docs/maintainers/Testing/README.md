# Test runner

Run every command from the repository root. The [development guide](../Development/README.md#choose-checks) shows which checks a change needs. The detailed guides are listed in the [maintainer documentation](../README.md#testing).

## Checks with the game

On Windows with RimWorld 1.7 and Harmony installed, run the [three headless machine regressions](Integration.md) from the repository root in one command.

```powershell
dotnet run --project Tests/Runner -c Release
```

The runner builds a private copy, checks the loaded DLL and writes a report under `artifacts/machine-tests/`. Each run uses a fresh game copy and profile. Append `-- --restart` to compare uninterrupted production with [two cold restarts](Integration.md#save-and-restart-twice) on the same map.

To [compare two builds on the same save](Integration.md#compare-two-builds-on-one-save), use `-- --pair 938 --before <old-package> --after <fixed-package>`. The report identifies the first tick when the observed production states diverge.

Append `-- --logistics` for [storage, reservation and hauling tests](Integration.md#storage-and-pawn-logistics). These include autonomous colonists and a running power grid. Each tick after setup is checked for missing or duplicated resources.

Append `-- --recovery` for [S.A.L. repair and field drone retries](Integration.md#repair-and-field-drone-retries). The runner also reloads saves taken during an autonomous repair and a drone flight in separate processes.

Append `-- --migration <revived-3.0.0-folder>` to [compare Revived and Evolved on identical colony saves](Migration.md). This requires the pinned Revived package and creates its own colonies.

Append `-- --compatibility --profile core` to run the [compatibility baseline](Compatibility.md). Use repeated `--profile` and `--mod-dir` options for DLC, conflicts, add-ons and mod combinations. The report separates missing inputs, version warnings and failed checks.

Append `-- --catalogs` to audit localization and texture references offline. Use `-- --interface` for [graphical scenarios and screenshots](Interface.md) in isolated profiles. Repeat `--screen` to select specific displays or languages. Use `-- --review-regressions <run-id>` to [identify known symptoms](Interface.md#regression-evidence) in a saved catalog, interface, compatibility or migration report.

Append `-- --docs` to [check the documentation](../Documentation/README.md), including links, device articles and generated device data. Add `--write` after changing a device definition to update the catalog.

Use `-- --catalogs --package <dir-or-zip>` to audit an existing runtime package against the current checkout's source references without assembling another package. The audit verifies the source inventory and rejects ambiguous package roots.

Use `dotnet build Build/ProjectRimFactory.csproj -c Release --artifacts-path <directory>` for an isolated SDK compilation. The Package target still publishes to the standard runtime directory. The [developer workflow](../Modules/README.md#build-and-verify) includes an optional art export regression.

Append `-- --video` to [record and verify five scenario videos](Video.md) with the game renderer and FFmpeg. Select individual shots with `--shot`. Use `-- --reencode <run-id> --shot <name>` to rebuild a video from the original frames offline.

Append `-- --colony` to [build the demonstration colony](Colony.md) and take its pictures.

Append `-- --promo` to [film clips for a promotional video](Promo.md).

Append `-- --coverage` to [measure which code the offline tests reach](Unit.md#code-coverage). It needs no game.

Append `-- --belts` to [measure ticks and frames with up to 5,000 belts](../Performance/Conveyors.md#measurements).
