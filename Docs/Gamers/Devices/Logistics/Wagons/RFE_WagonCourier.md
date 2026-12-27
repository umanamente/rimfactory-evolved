---
id: device/RFE_WagonCourier
defName: RFE_WagonCourier
category: Logistics
family: wagon
related: [RFE_WagonPlatform, RFE_WagonCaravan, PRF_DigitalStorageUnit_I, RFE_WagonService]
requires: []
scene: scene/wagon
language: en
---
# Construction courier

## What it does

Brings materials to construction sites. It can choose sites by itself and receive materials wirelessly from linked digital or archival storage.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **networked construction wagons** research.

Leave enough clear floor for the wagon and its route.

See the [device catalog](../../README.md) for size, cost and power.

## Configuration

Choose **Wagon window**. [How construction wagons work](README.md#the-wagon-window) explains its parts.

- **Materials** sets target amounts and whether the wagon also brings what nearby sites need.
- **Storages** links digital or archival storage units, their order and what they give.
- **Drive to building sites** turns on automatic dispatch.
- **Drones** controls installed construction drones.
- The **Upgrades** tab queues modules. The other settings are on the **Settings** tab.

Choose **Move wagon** and click a destination. A manual order turns automatic dispatch off. Turn on **Drive to building sites** to let the wagon choose sites by demand, travel time and saved hauling.

Under **Storages**, link a storage unit and set **Leave there** to keep a reserve there.

## Example

Connect a digital storage unit, place several wall blueprints and turn on **Drive to building sites**. The wagon parks near the site and receives the required materials.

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
| The battery does not charge | Park within six cells of a power conduit, or further with the **Battery** upgrade, and check that the colony has power to spare. The **Power link** upgrade also uses the grid of linked storages |
| No available route or parking space | The complete wagon must fit along the route and at the destination |
| Wrong materials arrive | Check the materials that are always on board, the ones that are never carried and automatic filling under **Materials** |
| No active source | Link a powered storage unit or turn off wireless delivery |

## Related devices

- [Construction wagon](RFE_WagonPlatform.md)
- [Construction caravan](RFE_WagonCaravan.md)
- [Digital storage unit](../../Storage/PRF_DigitalStorageUnit_I.md)
- [Wagon upgrade](RFE_WagonService.md)
- [How construction wagons work](README.md)

## Technical details

Wireless delivery uses the order and reserve under **Storages**.

The definition is in [Buildings_Wagons.xml](../../../../../Modules/Logistics/Wagons/Data/Defs/ThingDefs_Buildings/Buildings_Wagons.xml). Developers can read about [drones and wagons](../../../../maintainers/GameSystems/DronesAndWagons.md).
