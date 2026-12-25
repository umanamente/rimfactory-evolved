# Performance

## Principles

- Do the same work first. A faster build that skips an item, leaves a machine idle or checks fewer cells is not faster.
- Limit work per tick. A long search should continue on the next tick, not freeze this one.
- Prefer an event to polling. Keep a slow retry where another mod may change the state without an event.
- Validate a cached or deferred result when it is used.
- Do not allocate in code that runs every tick or frame for each device.

## Existing mechanisms

| Mechanism | Source | Limits |
|---|---|---|
| Deferred searches | [TickWorkQueue](../../../Core/Runtime/Scheduling/TickWorkQueue.cs) | Work per tick, across all requests |
| Search position | [GridSearchCursor](../../../Core/Framework/Utilities/GridSearchCursor.cs) | Continues a sweep instead of restarting it |
| Work spread over ticks | [TickPhase](../../../Core/Runtime/Scheduling/TickPhase.cs) | Devices built together do not all update in the same tick |
| Rebuilding during a pause | [PauseCacheQueue](../../../Core/Runtime/Caching/PauseCacheQueue.cs) | Time per frame, never changes the simulation |
| Range shapes | [GeometryCache](../../../Core/Runtime/Caching/GeometryCache.cs) | One copy for each shape |
| Stack lookup | [StorageStackIndex](../../../Modules/Storage/Shared/Code/Logic/StorageStackIndex.cs) | Avoids scanning a full storage unit |
| Archived items | [StoredContents](../../../Modules/Storage/StorageUnits/Code/Logic/StoredContents.cs) | Visits only the items that are due in this tick. Measure it with case 5 of the machine regressions |
| Emptying a storage unit | [StorageClearings](../../../Modules/Storage/StorageUnits/Code/Clearing/StorageClearings.cs) | Stacks and cells per tick, shared by all units of a map. Measure it with case 10 of the machine regressions |
| Crop lookup | [DroneFieldIndex](../../../Modules/Drones/Code/Logic/DroneFieldIndex.cs) | Shared by stations, revised after changes |
| Belt drawing | [TransitBatch](../../../Modules/Logistics/Shared/Code/Rendering/TransitBatch.cs) | Uploads after a change, not each frame |
| Conditional Harmony patches | [ConditionalPatchHelper](../../../Core/Bootstrap/ConditionalPatchHelper.cs) | No patch cost without the related building |

## Studies

- [Drawing conveyor belts](Conveyors.md)
- [Finding stacks and crops](Searches.md)

Each study states the problem, the approach, its cost and its tests. Measured figures appear only when the conditions can be repeated.

## Test for equal results

The [performance project](../../../Tests/Projects/Performance/ProjectRimFactory.PerformanceTests.csproj) checks algorithms. Most tests compare an optimized search with a simple reference, limit the number of steps, or check that repeated calls do not allocate. These tests run quickly and do not measure frames.

## Measure in the game

1. Choose two packages and record their commits and manifest hashes.
2. Prepare one save. Use the same mods, settings, camera, resolution, game speed and power state.
3. Warm up until loading, shader compilation and cache building are finished.
4. Alternate the packages. Run each one at least three times, without recording video.
5. Record CPU and GPU time per frame, tick time, ticks per second, allocations and memory. Report median, 95th and 99th percentiles.
6. Confirm equal work. Count the finished products, moved stacks and active drones.
7. Publish the raw values with the hardware, driver, game build and conditions.

GPU and CPU time can move in opposite directions. Report both. A result for belts says nothing about a colony limited by pathfinding. A comparison between two Evolved builds says nothing about Revived.

The [paired save runner](../Testing/Integration.md#compare-two-builds-on-one-save) can confirm that two builds make the same decisions.
