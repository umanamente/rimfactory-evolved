# Storage systems

## Digital storage units

[Building_MassStorageUnit](../../../Modules/Storage/StorageUnits/Code/Buildings/Building_MassStorageUnit.cs) is a normal storage building with many stacks in one cell. Items stay spawned on the map, so vanilla counting, filters and hauling still see them.

1. An item enters through a colonist, a port or a machine.
2. The unit moves it to the central cell and merges it with partial stacks from [StorageStackIndex](../../../Modules/Storage/Shared/Code/Logic/StorageStackIndex.cs).
3. An item that is reserved or cannot merge yet waits in a list and is checked again.
4. The unit registers its cells with `PRFMapComponent`, which hides item labels and selection.

The limit counts stacks, not item units. Input is refused when the stacks reach the limit, but merging can still add units.

[Building_ColdStorage](../../../Modules/Storage/StorageUnits/Code/Buildings/Building_ColdStorage.cs) works differently. The archival unit removes stored items from the map and keeps them in its own `ThingOwner`. They are saved deeply and are not visible to vanilla searches. Use a port to reach them.

[StoredContents](../../../Modules/Storage/StorageUnits/Code/Logic/StoredContents.cs) ticks these items. The game would visit every item in a container on every tick. The archival unit turns this off through `ShouldTickContents` and visits only the items that are due: items with a normal ticker and items that hold other things every tick, items with a rare or long ticker at the moment that their hash gives. Each visit goes through `Thing.DoTick`, so rot, hatching and other comps work as in any container. The class also keeps the index by kind that ports and new deliveries use. The `ThingOwner` reports each change through `IThingHolderEvents`. The lists are not saved. After loading they are built again.

- Colonists deliver with the vanilla job for containers. The job puts items straight into the `ThingOwner`, so the owner holds the stack limit as well. The unit implements `IHaulEnroute`, which lets several colonists deliver at once.
- A full unit still fills partial stacks. A remainder that lies on the map or belongs to another holder stays there. A part that a port has split off has no other place, so it goes in even above the limit.
- An older save can hold more stacks than the limit. They stay until someone takes them out.

[Patch_DSU_OrbitalTrade](../../../Modules/Storage/Shared/Code/Harmony/Patch_DSU_OrbitalTrade.cs) adds powered digital and archival units to orbital trade. The game counts silver in them, but takes a payment only from the cells of a trade beacon. The patch lets the storage units pay first and leaves the rest to the beacons.

Code that handles both must go through `ILinkableStorageParent`.

## Ports

[Building_StorageUnitIOBase](../../../Modules/Storage/Ports/Code/Buildings/Building_StorageUnitIOBase.cs) links one map cell to a storage unit.

| Mode | Behavior |
|---|---|
| Output | Keeps an allowed stack on its cell. A minimum and maximum set the amount |
| Input | Moves allowed items from its cell into storage |

The port refreshes periodically and after a relevant change. It saves a reference to the unit. Because a port can load before its unit, the link is completed after spawning. When storage closes or loses power, the port stops its transfer and keeps the item on its cell.

A port reaches its unit only when both are spawned on the same map. [PortLinks](../../../Modules/Storage/Ports/Code/Logic/PortLinks.cs) holds this rule, and every transfer uses `ReachableStorage` instead of the saved link. Otherwise the link sleeps. The port keeps it, moves nothing, attracts no haulers and tells the player that the unit is too far away. Nothing has to be linked again after a move, a gravship flight or packing. The link ends only when the unit is destroyed or its map is removed. The EMC duplicator follows the same rule.

The advanced port also accepts deliveries from colonists and lets machines draw ingredients directly. [RemotePortSearch](../../../Modules/Storage/Ports/Code/Harmony/RemotePortSearch.cs) and the related Harmony patches present stored items at a reachable port. [RemoteBillIngredients](../../../Modules/Storage/Ports/Code/Harmony/RemoteBillIngredients.cs) does the same for bills when the storage unit is closed off. A machine reads the same stock through `MachineStock`. The wall pusher is a one-way port that places an item in front of itself.

## Crates and chutes

[Building_Crate](../../../Modules/Storage/Crates/Code/Building_Crate.cs) extends the storage unit with a small limit. [Building_ItemSlide](../../../Modules/Storage/ItemSlides/Code/Building_ItemSlide.cs) extends the crate. Each tick it offers its first free stack to the building or cell in front.

## Taking a storage unit apart

Powered units implement `IClearableStorage`. Each has a [StorageClearing](../../../Modules/Storage/StorageUnits/Code/Clearing/StorageClearing.cs) with the answer of the player: wait, unload or destroy. An order to deconstruct, pack or move the building closes it for new items through `Ordered`. Output continues. [ClearingPatches](../../../Modules/Storage/StorageUnits/Code/Clearing/ClearingPatches.cs) refuse the work while something is inside. The order itself is not touched, so other tools can add and remove it as usual.

[StorageClearings](../../../Modules/Storage/StorageUnits/Code/Clearing/StorageClearings.cs) belongs to the map and does the work in portions. A portion is a number of stacks and cells, not a time, so that the simulation stays the same on every computer. All units of a map share one portion.

[ClearingCells](../../../Modules/Storage/StorageUnits/Code/Clearing/ClearingCells.cs) finds the free cells, the nearest first, by walking outwards from the building. `GenPlace` cannot be used, because it ends after 13 cells. Each cell is checked again when a stack arrives.

A unit can also go in other ways: damage, developer mode, another mod or an instant deconstruction. Then its contents become a [ClearingPile](../../../Modules/Storage/StorageUnits/Code/Clearing/ClearingPile.cs). The map saves the pile and lays it out in the same portions. A flight with a gravship or a ship of Save Our Ship 2 keeps the contents in the building.

`destroyContainsItems` in the Def of a powered unit keeps its name for old settings and other mods. True waits for an answer. False, which the mod setting selects, starts to unload with every order. Nothing destroys the contents without the confirmation in [ClearingCard](../../../Modules/Storage/StorageUnits/Code/Clearing/ClearingCard.cs).

The card is laid out for its longest state in the current language, so that nothing moves in it. [ClearingPreview](../../../Modules/Storage/StorageUnits/Code/Clearing/ClearingPreview.cs) searches for one millisecond in each frame while the card is open.

## Storage tab

The Items tab groups thousands of stacks for display. [StockIndex](../../../Modules/Storage/Shared/Code/UI/StockIndex.cs) prepares the data and [StockLayout](../../../Modules/Storage/Shared/Code/UI/StockLayout.cs) decides which rows are drawn. Only visible rows are drawn.

## Tests

| Behavior | Test |
|---|---|
| Stack index and merging | [StorageStackIndexTests](../../../Modules/Storage/Shared/Tests/Performance/StorageStackIndexTests.cs), [StorageStackMergerTests](../../../Modules/Storage/Shared/Tests/Performance/StorageStackMergerTests.cs) |
| Port choice | [PortChoiceTests](../../../Modules/Storage/Ports/Tests/Performance/PortChoiceTests.cs) |
| Archival unit: ticks, rot, eggs and choice of stacks | Case 4 in [Run the machine regressions](../Testing/Integration.md#run-the-machine-regressions) |
| Archival unit: delivery, limit, trade and bills | Case 2 in [Run the machine regressions](../Testing/Integration.md#run-the-machine-regressions) |
| Ports and a unit on different maps | Case 3 in [Run the machine regressions](../Testing/Integration.md#run-the-machine-regressions) |
| Contents of a unit that is taken apart | Case 9 in [Run the machine regressions](../Testing/Integration.md#run-the-machine-regressions). Case 10 measures it |
| Quantity limits | [Digital storage quantity limits](../Testing/Integration.md#digital-storage-quantity-limits) |
| Reachability | [Remote port reachability](../Testing/Integration.md#remote-port-reachability) |
| Placement and cancel | [Mass storage placement](../Testing/Integration.md#mass-storage-placement) |
