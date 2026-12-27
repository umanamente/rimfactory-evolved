---
id: device/RFE_WagonPlatform
defName: RFE_WagonPlatform
category: Logistics
family: wagon
related: [RFE_WagonCourier, RFE_WagonCaravan, RFE_WagonService, PRF_WoodCrate_I]
requires: []
scene: scene/wagon
language: en
---
# Construction wagon

## What it does

Works as a mobile stockpile for construction. Haulers load it near storage, and builders take materials from it beside the site. You choose every trip yourself.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **mobile stockpiles** research.

Leave enough clear floor for the wagon and its route.

See the [device catalog](../../README.md) for size, cost and power.

## Configuration

Choose **Wagon window**. [How construction wagons work](README.md#the-wagon-window) explains its parts.

- **Materials** sets target amounts and whether the wagon also brings what nearby sites need.
- **More settings** holds rare settings, such as the priority for haulers.
- **Drones** controls installed construction drones.
- The **Upgrades** tab queues modules. The other settings are on the **Settings** tab.

Choose **Move wagon** and click a destination. A manual order turns automatic dispatch off.

## Example

Park the wagon near a new wall. Turn on **Also bring what nearby sites need**. Haulers bring the materials required by blueprints within its radius.

## Operating states

| State | Meaning |
|---|---|
| Parked | Haulers and drones can load and unload the wagon |
| Calculating route | The wagon is looking for a path and parking space |
| Travelling | Cargo stays inside the moving wagon |
| Waiting for access to the cargo | Someone still has cargo reserved |
| Stopped in transit | The wagon has no route. Clear the way or choose a new destination |

## Common problems

| Symptom | What to check |
|---|---|
| The wagon does not leave | Check chemfuel, cargo reservations and whether all drones have returned |
| No available route or parking space | The complete wagon must fit along the route and at the destination |
| Wrong materials arrive | Check pinned materials, excluded materials and automatic filling under **Materials** |
| Automatic dispatch is missing | This chassis is always driven manually. Use a courier or caravan for automatic trips |

## Related devices

- [Construction courier](RFE_WagonCourier.md)
- [Construction caravan](RFE_WagonCaravan.md)
- [Wagon upgrade](RFE_WagonService.md)
- [Small wooden crate](../../Storage/Crates/PRF_WoodCrate_I.md)
- [How construction wagons work](README.md)

## Technical details

The price of another wagon rises with the number already on the map.

The definition is in [Buildings_Wagons.xml](../../../../../Modules/Logistics/Wagons/Data/Defs/ThingDefs_Buildings/Buildings_Wagons.xml). Developers can read about [drones and wagons](../../../../maintainers/GameSystems/DronesAndWagons.md).
