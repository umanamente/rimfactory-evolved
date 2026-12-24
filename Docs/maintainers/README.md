# Maintainer documentation

These pages explain how RimFactory Evolved is built, how its systems work and how to check a change. They describe the source at the same commit. When a page and the code disagree, trust the code and correct the page.

## Understand the mod

- [Architecture](Architecture/README.md) covers assemblies, startup, saved state, scheduling and the borders between modules.
- [Game systems](GameSystems/README.md) shows who owns each kind of state and where it is updated.
- [Rendering](Rendering/README.md) covers map meshes, instancing, shaders, clocks, fallbacks and artwork.
- [Performance](Performance/README.md) explains the work limits, caches and measurements.
- [Decision records](ADR/README.md) list architecture decisions confirmed by the owner.
- [Project history](History/README.md) follows S.A.L., Project RimFactory, Revived and Evolved through the people, releases and artwork behind them.

## Change the mod

- [Development](Development/README.md) covers the tools, the build and the checks for each kind of change.
- [Developing modules](Modules/README.md) covers the directory conventions, manifest options and integrations.
- [Packaging](Packaging/README.md) explains how sources become the directory loaded by the game.
- [Releases](Releases/README.md) lists the checks before a version leaves the repository.
- [Translation guide](Localization/Translators.md) covers terminology and context for translated text.
- [Documentation](Documentation/README.md) covers page ownership and the device article format.

## Testing

The [test runner guide](Testing/README.md) lists every command.

| Guide | Use it to |
|---|---|
| [Unit](Testing/Unit.md) | Add offline tests and see what they cover |
| [Integration](Testing/Integration.md) | Run machine, logistics and recovery scenarios in the game |
| [Interface](Testing/Interface.md) | Audit catalogs and capture the interface in each language |
| [Compatibility](Testing/Compatibility.md) | Check DLC, conflicts, add-ons and mod combinations |
| [Migration](Testing/Migration.md) | Compare Revived and Evolved on identical saves |
| [Video](Testing/Video.md) | Record and verify gameplay scenarios |
| [Demonstration colony](Testing/Colony.md) | Build one working base and take its pictures |

Return to the [documentation index](../README.md).
