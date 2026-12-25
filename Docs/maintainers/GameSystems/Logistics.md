# Logistics systems

## Belts

| Question | Source |
|---|---|
| Who owns the item? | [ThingOwner_Conveyor](../../../Modules/Logistics/Conveyors/Code/Logic/ThingOwner_Conveyor.cs) in each [Building_BeltConveyor](../../../Modules/Logistics/Conveyors/Code/Buildings/Building_BeltConveyor.cs) |
| How fast does it move? | `floatrange_SpeedFactor` of the Def. [BeltSpeeds](../../../Modules/Logistics/Conveyors/Code/Routing/BeltSpeeds.cs) replaces it for turntables and wall belts |
| Which belt is next? | A cached neighbor, cleared when buildings change |
| How are belts placed? | [Construction](../../../Modules/Logistics/Conveyors/Code/Construction) |
| How are they drawn? | [Transit rendering](../Rendering/README.md#belts-and-arms) |

One belt holds one stack. When its travel finishes, the belt offers the stack to its neighbor through `IBeltConveyorLinkable`. A refusal keeps the stack on the belt and marks it as stuck. The receiver wakes the sender when space appears. The belt also retries on its own, because another mod may have changed the receiver.

The last belt of a line has no receiver. It places the item on the ground, in a stockpile or a building. Belts have no item filter.

Cargo is not spawned, so the game does not see it. Two patches add it to the stock when **Count items on belts** is on. [UpdateResourceCounts](../../../Modules/Storage/Shared/Code/Harmony/UpdateResourceCountsPatch.cs) adds it to the resource counter every 204 ticks, together with the stock in storage. A stack that leaves a belt between two updates is therefore neither lost nor counted twice. [CountProducts](../../../Core/Runtime/Harmony/Patch_RecipeWorkerCounter_CountProducts.cs) adds it only to bills that do not read that counter, such as bills with a quality range. A bill for a single storage area ignores belts, because the destination of a stack is unknown.

The archival storage unit follows the same scheme with **Count archived items**. [ArchiveStock](../../../Modules/Storage/StorageUnits/Code/Logic/ArchiveStock.cs) adds its contents to the counter and notes in `ArchivedInCounter` how much of each number is archived. The alerts for food and medicine subtract that part, because colonists cannot reach it. When the setting is off, bills add the archive themselves. Stone cutting and butchering have their own counters and need a [separate patch](../../../Modules/Storage/StorageUnits/Code/Harmony/ArchiveStockPatches.cs) for that. The game already counts the contents of every container as wealth.

### Batches

A surface belt can hold its stack until a [BeltBatch](../../../Modules/Logistics/Conveyors/Code/Logic/BeltBatch.cs) is complete. `HoldsBatch` makes the decision wherever the belt asks whether it can output. The belt then stops as if the next one were full and keeps absorbing items. `batchSent` records that the stack may leave. The belt does not collect the same stack again, even if an arm takes a part of it on the way.

A stack also leaves when a neighbor waits with an item that cannot join it. `AnotherLoadWaits` looks for such belts. An arm or a machine that offers another item is noticed in `AcceptsThing`. `Collecting` separates a waiting batch from a blocked belt, so the display, the jam warning and the forecast for turntables treat it correctly.

Tunnels and turntables have no batches. A tunnel hides its cargo, and a waiting turntable would block all of its exits.

### Tunnels

Tunnel segments use separate Defs. An underground belt accepts items only from an entrance connector, another underground belt or an arm. [TunnelConnections](../../../Modules/Logistics/Conveyors/Code/Routing/TunnelConnections.cs) finds the matching pieces, and [TunnelRepair](../../../Modules/Logistics/Conveyors/Code/Construction/TunnelRepair.cs) fills a gap.

## Splitters

[Building_BeltSplitter](../../../Modules/Logistics/Conveyors/Code/Buildings/Building_BeltSplitter.cs) keeps an `OutputLink` for each side with a filter, priority and enabled state. It picks the highest priority output that allows the item. Equal outputs take turns. A blocked output is skipped, so a blocked route sends items down a lower one.

A stack leaves the middle of the table only after `TryClaim` has kept a place for it on the next belt. The belt must be empty, or its own load must be certain to leave before the new stack arrives. `LeavesBy` follows the line ahead to find that out, so a dense line keeps its full throughput. Until the stack arrives, the belt refuses every other sender and does not pick up items from its cell. The stack does not change its exit on the way. If the place is lost anyway, for example after a power cut, the stack returns to the middle before it may take another exit. Lines that meet on one belt take turns.

A splitter is a belt subclass. Code that searches for belts must decide whether it also wants splitters and connectors.

## Transfer arms

[Building_ItemPuller](../../../Modules/Logistics/Pullers/Code/Buildings/Building_ItemPuller.cs) uses the [machine work cycle](Machines.md#work-cycle). In the Ready state it searches the input cell or the stockpile that contains it. The picked stack becomes its product, and Placing delivers it. The search of a large stockpile is deferred. The result is checked again before the arm takes the stack.

[ArmRule](../../../Modules/Logistics/Pullers/Code/Logic/ArmRule.cs) holds the job of the arm and decides how many items of a stack it takes. Zero means that the stack stays. `Portion` applies the rule to stacks at the input and to loads from belts and machines that push into the arm. A load larger than the portion is split, and the giver keeps the rest.

For **Keep stocked**, [DeliveredStock](../../../Modules/Logistics/Pullers/Code/Logic/DeliveredStock.cs) counts the items at the output once per search. It follows the order in which the arm delivers: a belt, then storage, then the floor. It also checks for room before the pickup, because an arm that holds an undeliverable item could not refill anything else.

Saves from before these jobs had only the choice between one item and a whole stack. One item is loaded as a batch of one. The old field is still written, so an older version of the mod can read the save.

[Building_HarvestPuller](../../../Modules/Logistics/Pullers/Code/Buildings/Building_HarvestPuller.cs) picks items lying in a growing zone.

## Magnetic hopper

[Building_SmartHopper](../../../Modules/Logistics/Hoppers/Code/Building_SmartHopper.cs) collects allowed items within its radius until the set amount lies on its cell. The flight is an effect. The transfer happens at once, so the item never exists only in the animation.

## Tests

| Behavior | Test |
|---|---|
| Motion, turns and clocks | [TransitTests](../../../Modules/Logistics/Conveyors/Tests/Unit/TransitTests.cs) |
| Drag placement | [BeltStrokeTests](../../../Modules/Logistics/Conveyors/Tests/Unit/BeltStrokeTests.cs) |
| Walls and obstacles on the way | [BeltObstacles](../../../Modules/Logistics/Conveyors/Tests/Integration/BeltObstacles.cs) |
| Portions of an arm | [ArmRuleTests](../../../Modules/Logistics/Pullers/Tests/Unit/ArmRuleTests.cs) |
| Size and timer of a batch | [BeltBatchTests](../../../Modules/Logistics/Conveyors/Tests/Unit/BeltBatchTests.cs) |
| Arms and belts with batches in the game | [Batches](../../../Modules/Logistics/Conveyors/Tests/Integration/Batches.cs) |
| Cargo in bills | [BeltCargoInBills](../../../Modules/Logistics/Conveyors/Tests/Integration/BeltCargoInBills.cs) |
| Buffer reuse | [TransitPoolTests](../../../Modules/Logistics/Shared/Tests/Performance/TransitPoolTests.cs) |
| Timing in the game | [Conveyor timing](../Testing/Integration.md#conveyor-timing) |
| Full belt after an arm | [Puller delivery](../Testing/Integration.md#puller-delivery-to-a-full-belt) |
| Missing or duplicated items | [Logistics suite](../Testing/Integration.md#storage-and-pawn-logistics) |
