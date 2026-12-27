# Finding stacks and crops

**Status.** The implementation is described from the current source. Measurements for a release have not been taken yet.

## For players

Large warehouses and fields are searched in small portions. A machine or drone can find a distant item a few ticks later, but one long search does not stop the game.

## Problem

A simple search looks at every stored stack or crop cell whenever a machine becomes ready. Many machines often ask the same question in the same tick and all receive no result.

## Approach

| Search | Method |
|---|---|
| Partial stack in storage | An index by item properties returns merge candidates |
| Item in a large stockpile | `TickWorkQueue` examines a portion and remembers its position |
| Mature or empty field cell | Stations share an index and sweep it progressively |
| Ingredient for a bill | Nearby cells are visited once and amounts are counted together |

## Keep the answer correct

An index is a hint. Before taking the item, code checks that it still exists, is allowed and is not reserved. When the hint is stale, the search continues with the next candidate.

A field sweep also has to be fair. New work near the station must not hide a distant crop forever, so the sweep limits how much new work it accepts before it moves on. A slow periodic check covers changes made without a notification. While it looks for ripe crops in a field that had none, drones go on sowing the empty cells they already know.

## Costs

- Indexes use memory and must be updated whenever stacks change.
- A deferred search answers later. Continuous machines hide most of this delay, single transfers do not.
- Missing one update path can leave a valid item unnoticed until the periodic check.

## What to verify

[StorageStackIndexTests](../../../Modules/Storage/Shared/Tests/Performance/StorageStackIndexTests.cs), [TickWorkQueueTests](../../../Core/Tests/Performance/TickWorkQueueTests.cs) and [DroneFieldTests](../../../Modules/Drones/Tests/Performance/DroneFieldTests.cs) check results and work limits. In the game, compare the number of completed jobs before comparing tick time. Follow the [measurement method](README.md#measure-in-the-game).
