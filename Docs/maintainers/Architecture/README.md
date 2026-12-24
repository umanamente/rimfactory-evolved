# Architecture

## Two assemblies

| Assembly | Loaded when | Contents |
|---|---|---|
| `ProjectRimFactory.dll` | Neither Revived nor Lite is active | The whole mod |
| Conflict assembly | Revived or Lite is active | The switching dialog and its translations |

The conditions live in `LoadFolders.xml`, assembled from [the template](../../../Build/Package/LoadFolders.template.xml) and the module manifests. Both assemblies compile [CoreProvider.cs](../../../Core/Bootstrap/CoreProvider.cs), which recognizes the competing packages. Two copies of the mod must never register the same Defs and Harmony patches.

Source modules are a way to organize files. They do not become separate assemblies or optional features. A `Requires` entry documents a dependency and lets the packager detect a missing module or cycle. The C# compiler sees all module code at once.

## Startup

1. RimWorld creates [ProjectRimFactory_ModComponent](../../../Core/Bootstrap/ProjectRimFactory_ModComponent.cs). It reads the settings definitions and saved values.
2. `RegisterPatches` applies each Harmony class. Five construction patches share the default priority and are registered in an explicit order. Do not rely on type discovery order for a new dependency.
3. `ConditionalPatchHelper` prepares patches that are applied only while the map contains a building that needs them.
4. `LoadModSupport` finds supported mods and binds to them by reflection.
5. Defs load, inherit and receive patches. Classes marked `StaticConstructorOnStartup` then resolve textures, shaders and Def references.

An exception in one step is logged and does not prevent the later steps. A missing foreign type should disable only its integration.

## Owners of state

| Scope | Owner | Examples |
|---|---|---|
| Building | `Thing` class or `ThingComp` | Work state, products, filters, output cell |
| Map | [PRFMapComponent](../../../Core/Runtime/Map/PRFMapComponent.cs) | Ports, recipe databases, undelivered cargo |
| Map | `MachineGroups`, `DroneStationGroups`, `WagonFleet`, `MapTickManager` | Groups, dispatch, scheduled actions |
| Game | [PRFGameComponent](../../../Core/Runtime/Game/PRFGameComponent.cs) | Search queue, pause caches, quantum report |
| Player profile | [ProjectRimFactory_ModSettings](../../../Core/Settings/Code/ProjectRimFactory_ModSettings.cs) | Mod settings and patch switches |
| Process | Static caches | Materials, meshes and geometry |

`PRFMapComponent` and `PRFGameComponent` are partial classes. A module adds its fields in a file such as `PRFMapComponent.Ports.cs`. Static caches must not hold a map, or it stays in memory after the colony closes.

## Ticks and scheduled work

The base class does not run a full machine update every tick. [MapTickManager](../../../Core/Runtime/Scheduling/MapTickManager.cs) offers these calls.

- `AfterAction` runs once after a delay of at least one tick.
- `EachTickAction` runs on every tick until the callback ends it.
- Each callback is isolated. One failing machine does not stop the others.

Scheduled actions are not saved. A building restores them in `SpawnSetup` from its saved state. A callback must check that its building is still spawned.

Expensive searches go through [TickWorkQueue](../../../Core/Runtime/Scheduling/TickWorkQueue.cs), which gives every request a slice of work per tick. A result can be several ticks old, so the consumer validates it again. While the game is paused, `PauseCacheQueue` may rebuild caches within a frame budget. It must not start work or change simulation state.

## Saved data

- Existing class names, `defName` values and `Scribe` keys form the save format. They still carry names from the original mod.
- [PRF_BackCompatibilityConverter](../../../Core/Persistence/BackCompatibility/PRF_BackCompatibilityConverter.cs) replaces identifiers that changed.
- A holder saves an unspawned item with `LookMode.Deep`. A reference to a spawned item uses `LookMode.Reference`. Saving both deeply duplicates the item.
- Caches, scheduled actions and animation state are rebuilt after loading.
- Load order between buildings is not guaranteed. Resolve links to other buildings after spawning, as storage ports do.

The [migration suite](../Testing/Migration.md) compares colonies saved by Revived. [Restart tests](../Testing/Integration.md#save-and-restart-twice) compare production across two cold loads.

## Harmony patches

Patches live with the feature they support, in a `Harmony` directory. Shared patches are in [Core/Runtime/Harmony](../../../Core/Runtime/Harmony). They fall into these groups.

| Purpose | Examples |
|---|---|
| Let items leave the map grid | Counting, trading, wealth and food search in linked storage |
| Keep reservations correct | Port and S.A.L. reservations, splitting and merging stacks |
| Extend construction | Upgrading ports and belts in place, drag placement, retrying designators |
| Reduce repeated work | Sowing and harvesting searches for drones |
| Replace drawing | Belt drawing, bill tab and furnace commands |

Two reachability and storage patches can be switched off in the mod settings. See the [settings guide](../../Gamers/ModSettings.md).

## Compatibility with Revived

Package identity, class names and Defs were kept so that Revived saves can load. `Compatibility/RimFactory` lets add-ons that require Revived find Evolved as a provider, in memory only. The [migration guide for players](../../Gamers/Migration.md) describes the switch.
