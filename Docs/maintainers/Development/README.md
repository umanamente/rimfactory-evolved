# Development

## Tools

You need Git and .NET SDK 10. The game and its assemblies are not required for a build, because the compiler uses reference assemblies from NuGet. Node.js is needed only for the [artwork exporters](../Modules/README.md#graphics). Tests inside the game need Windows, RimWorld 1.7 and Harmony.

## First build

```powershell
dotnet build Build/ProjectRimFactory.csproj -c Release
dotnet build Build/ProjectRimFactory.csproj -c Release -t:Package
```

The second command writes a loadable mod to `artifacts/package/RimFactoryEvolved`. Use a separate game profile and a copy of your save. Never point a test at a folder managed by Steam.

## Choose checks

| Change | Run |
|---|---|
| C# | Build, unit and performance projects, the related game scenario |
| Defs or patches | Build, Package, unit tests, `--catalogs`, `--docs` |
| Text | `--catalogs`, then the [interface suite](../Testing/Interface.md) for layout |
| Texture or shader | Unit tests for the asset, then a screenshot or [video](../Testing/Video.md) |
| Module, manifest or load rule | Package and the [developer workflow regression](../Modules/README.md#build-and-verify) |
| Integration | The matching [compatibility profile](../Testing/Compatibility.md) |
| Saved data | [Restart](../Testing/Integration.md#save-and-restart-twice) and [migration](../Testing/Migration.md) comparisons |
| Documentation | [`--docs`](../Documentation/DeviceArticles.md#what-the-check-reports) |

```powershell
dotnet test Tests/Projects/Unit/ProjectRimFactory.Tests.csproj -c Release
dotnet test Tests/Projects/Performance/ProjectRimFactory.PerformanceTests.csproj -c Release
dotnet run --project Tests/Runner -c Release -- --catalogs
dotnet run --project Tests/Runner -c Release -- --docs
```

An offline check cannot show that a machine works in a colony. State which checks ran and which did not.

## Tests inside the source tree

Module tests live beside the module, but the projects in `Tests/Projects` list them explicitly. Add each new file and the linked game source to the appropriate project. A test that is not listed is never compiled.

Tests link individual source files and use small stand-ins for engine types. Keep calculations that deserve a test in a class without Verse or Unity dependencies. `TransitMotion`, `StorageStackIndex` and `QuantumProduction` follow this pattern.

## Commits

Start from `develop` and open the pull request against it. `main` holds [released versions](../Releases/README.md#branches).

Use Conventional Commit titles in English, such as `fix(storage): keep a refused stack in the port`. The type decides [the next version of the mod](../Releases/README.md#versions). Commit one complete change with its tests and documentation. Do not commit `artifacts`, local notes, game files, saves or logs.
