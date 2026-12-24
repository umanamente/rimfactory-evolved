# Repository map

| Path | Contents |
|---|---|
| `Core/` | Shared runtime, building base classes, settings, interface and resources |
| `Modules/` | Gameplay features, grouped by area |
| `Compatibility/` | Integrations with DLC, other mods and the RimFactory family |
| `Build/` | Main project, MSBuild targets, packager and package templates |
| `Tests/` | Test projects, shared test code, game scenarios and the runner |
| `Docs/` | Player, maintainer and agent documentation |
| `artifacts/` | Generated packages and reports, ignored by Git |

The directory names inside a module are fixed. `Code`, `Data`, `Graphics`, `Localization` and `Tests` are described in the [module guide](../maintainers/Modules/README.md#add-a-feature).

## Find the owner of a subsystem

| Subsystem | Start here |
|---|---|
| Mod startup and Harmony registration | `Core/Bootstrap/ProjectRimFactory_ModComponent.cs` |
| Per-map state and undelivered items | `Core/Runtime/Map/PRFMapComponent.cs` and its partial files in the modules |
| Timed work on a map | `Core/Runtime/Scheduling/MapTickManager.cs` |
| Deferred searches | `Core/Runtime/Scheduling/TickWorkQueue.cs`, owned by `PRFGameComponent` |
| Work cycle of a machine | `Core/UI/Controls/Building_Base.cs` |
| Reservations | `Core/Machines/Reservations/StockReservations.cs` |
| Ingredients from storage | `Core/Machines/Stock/MachineStock.cs` |
| Output cell selection | `Core/Machines/Output/` |
| Mod settings and machine groups | `Core/Settings/` |
| Belts, splitters and tunnels | `Modules/Logistics/Conveyors/` |
| Transfer arms | `Modules/Logistics/Pullers/` |
| Shared belt and arm rendering | `Modules/Logistics/Shared/` |
| Construction wagons | `Modules/Logistics/Wagons/` |
| Digital and cold storage | `Modules/Storage/StorageUnits/` |
| Input and output ports | `Modules/Storage/Ports/` |
| Storage tab and storage patches | `Modules/Storage/Shared/` |
| Assemblers | `Modules/Production/Assemblers/` |
| S.A.L. machines | `Modules/Production/SAL/` |
| Drones and stations | `Modules/Drones/`, field stations also use `Modules/Agriculture/Cultivation/` |
| Drills and quarries | `Modules/Mining/` |
| Switching from Revived | `Compatibility/RimFactory/` |
| Package assembly | `Build/Packager/Program.cs` and `Validation.cs` |

Historical names can mislead. Code calls transfer arms "pullers". Some namespaces still start with `ProjectRimFactory.AutoMachineTool` or `ProjectRimFactory.SAL3` even when the file now lives in Core. Search by class or `defName` instead of guessing a path from its namespace.

## Useful searches

```powershell
git grep -n "PRF_DigitalStorageUnit_I"
git grep -n "class Building_BeltConveyor"
git grep -l "RFE_TransitBelt" -- "*.xml" "*.cs" "*.glsl"
```

Search the `defName` across all file types. A device can be affected by its own Defs, a patch, a settings row, language catalogs, tests and C# at once.
