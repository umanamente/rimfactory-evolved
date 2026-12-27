---
id: device/RFE_WagonCaravan
defName: RFE_WagonCaravan
category: Logistics
family: wagon
related: [RFE_WagonPlatform, RFE_WagonCourier, PRF_DigitalStorageUnit_I, RFE_WagonService]
requires: []
scene: scene/wagon
language: en
---
# Construction caravan

## What it does

Does the same work as the courier with a longer chassis. A steering upgrade adds a second joint, which helps it turn.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **networked construction wagons** research.

Leave room for its full length in every corridor and corner.

See the [device catalog](../../README.md) for size, cost and power.

## Configuration

Choose **Wagon window**. [How construction wagons work](README.md#the-wagon-window) explains its parts.

- **Materials** sets target amounts and whether the wagon also brings what nearby sites need.
- **Storages** links digital or archival storage units, their order and what they give.
- **Drive to building sites** turns on automatic dispatch.
- **Drones** controls installed construction drones.
- The **Upgrades** tab queues modules. The other settings are on the **Settings** tab.

Choose **Move wagon** and click a destination. A manual order turns automatic dispatch off. **Drive to building sites** lets the caravan choose sites by itself. **Storages** supplies it from digital or archival storage.

## Example

Use a caravan for a large outdoor project and a courier for narrow factory corridors.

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
| The wagon does not leave | Check the battery and chemfuel, cargo reservations and whether all drones have returned |
| Deliveries and drones wait | The last 20% of the battery is for driving. Wait until it charges, or add the **Battery** upgrade |
| The battery does not charge | Park within six cells of a power conduit, or further with the **Battery** upgrade, and check that the colony has power to spare |
| No available route or parking space | The complete wagon must fit along the route and at the destination |
| Wrong materials arrive | Check pinned materials, excluded materials and automatic filling under **Materials** |
| It cannot turn into a corridor | Widen the corner, choose another parking cell or upgrade **Steering** |

## Related devices

- [Construction wagon](RFE_WagonPlatform.md)
- [Construction courier](RFE_WagonCourier.md)
- [Digital storage unit](../../Storage/PRF_DigitalStorageUnit_I.md)
- [Wagon upgrade](RFE_WagonService.md)
- [How construction wagons work](README.md)

## Technical details

The definition is in [Buildings_Wagons.xml](../../../../../Modules/Logistics/Wagons/Data/Defs/ThingDefs_Buildings/Buildings_Wagons.xml). Developers can read about [drones and wagons](../../../../maintainers/GameSystems/DronesAndWagons.md).
