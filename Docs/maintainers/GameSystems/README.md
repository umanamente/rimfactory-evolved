# Game systems

Each page names the owner of the state, the place where it changes, and the tests that protect it. Line numbers move, so the links lead to files.

| System | Page |
|---|---|
| Belts, splitters, tunnels, transfer arms and hoppers | [Logistics](Logistics.md) |
| Digital storage, crates, chutes and ports | [Storage](Storage.md) |
| Work cycle, assemblers, S.A.L., furnaces, drills and farms | [Machines](Machines.md) |
| Drone stations and construction wagons | [Drones and wagons](DronesAndWagons.md) |

## The path of an item

An item always has one owner. The table follows a stack from storage to a workbench on the other side of the map.

| Step | Owner of the stack | Protected by |
|---|---|---|
| Stored in a digital storage unit | Map cell of the unit | Storage settings, `StorageStackIndex` |
| Chosen by an output port | Unchanged | `StockReservations.Busy` |
| Placed on the port | Map cell of the port | Port minimum and maximum |
| Taken by a transfer arm | Arm, as its product | Arm filter, split and merge handling |
| Riding a belt | Belt `ThingOwner` | Deep save, acceptance by the next belt |
| Inserted into a machine | Machine or its ingredient cell | Recipe filter and amount |
| Cannot be delivered | Same owner, or `PRFMapComponent` after the building is gone | Periodic retry |

The rules for writing such a transfer are in [move items safely](../../AI/ModdingRules.md#move-items-safely).

## Shared services

| Service | Source | Purpose |
|---|---|---|
| Reservations | [StockReservations](../../../Core/Machines/Reservations/StockReservations.cs) | Detects a stack that a colonist, drone or other machine is using |
| Ingredients | [MachineStock](../../../Core/Machines/Stock/MachineStock.cs) | Lists nearby items and those behind an advanced port, then takes exact amounts |
| Placement | [PlaceThingUtility](../../../Core/Framework/Utilities/PlaceThingUtility.cs) | Offers an item to a building, a cell or a stockpile |
| Output cells | [OutputSelection](../../../Core/Machines/Output/OutputSelection.cs) | Saves the selected cell and follows rotation |
| Undelivered items | [PRFMapComponent](../../../Core/Runtime/Map/PRFMapComponent.cs) | Keeps items without a building and tries again |
| Warnings | [MachineOverlay](../../../Core/UI/Controls/MachineOverlay.cs) | Shows missing ingredients, blocked output or a reserved stack |
| Settings | [Machine groups](../../../Core/Settings/Code/Groups/MachineGroups.cs) | Copies settings and shares bills |
