---
id: device/RFE_WagonService
defName: RFE_WagonService
category: Logistics
family: wagon
related: [RFE_WagonPlatform, RFE_WagonCourier, RFE_WagonCaravan]
requires: []
scene: scene/wagon
language: en
---
# Wagon upgrade

## What it does

Represents a queued module for a parked construction wagon. Haulers bring its components, and a builder installs it.

## How to build

You do not place this object from the menu. Queue an upgrade on a parked wagon, and the wagon creates the order beside itself. It requires **wagon modernization** research.

Keep a cell beside the wagon free. Module research is shown under **Upgrades** in the wagon window.

See the [device catalog](../../README.md) for size, cost and power.

## Configuration

Open **Upgrades** on a wagon and choose **Queue**. **Cancel queue** removes an order before installation.

Each part has its own maximum level. There is no shared limit.

## Example

Queue a larger **Cargo bed** and keep the wagon parked. After the materials arrive and the work is finished, a new cargo slot becomes available.

## Operating states

| State | Meaning |
|---|---|
| Waiting for materials | Haulers still need to deliver components |
| Fitting a module | A builder is installing the upgrade |
| Waiting for space | Free an adjacent cell |

## Common problems

| Symptom | What to check |
|---|---|
| The order is not built | Keep the wagon parked and check materials, construction priority and access |
| A module is not offered | Modules depend on the chassis. See [how construction wagons work](README.md) |

## Related devices

- [Construction wagon](RFE_WagonPlatform.md)
- [Construction courier](RFE_WagonCourier.md)
- [Construction caravan](RFE_WagonCaravan.md)
- [How construction wagons work](README.md)

## Technical details

The catalog shows no fixed cost because the price depends on the module.

The definition is in [Buildings_Wagons.xml](../../../../../Modules/Logistics/Wagons/Data/Defs/ThingDefs_Buildings/Buildings_Wagons.xml). Developers can read about [drones and wagons](../../../../maintainers/GameSystems/DronesAndWagons.md).
