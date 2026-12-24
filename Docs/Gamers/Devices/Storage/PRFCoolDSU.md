---
id: device/PRFCoolDSU
defName: PRFCoolDSU
category: Storage
family: digital-storage
related: [PRF_DigitalStorageUnit_I, PRF_IOPort_IFridge, PRF_SelfCookerI]
requires: []
scene: scene/storage
language: en
---
# Refrigerated digital storage unit

## What it does

Combines digital storage with a freezer. Use it for meals, meat and medicine.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **Thornsworth holographic storage** research.

It replaces a large freezer but needs stable power.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Use the **Storage** tab for priority and filters. The **Items** tab searches, sorts and pins stored items. **Ports** manages all connected ports.

The buttons below the unit set the target temperature. It starts at -10°C. A new unit needs about an hour to get cold. It cannot heat, so in a colder room the items are as cold as the room.

The [storage guide](README.md) explains capacity and power.

## Example

Set it to accept raw food. Link an output port near an automatic cooker.

## Operating states

| State | Meaning |
|---|---|
| Powered | Ports work and the unit accepts items |
| Full | New stacks are refused. Partial stacks can still be filled |
| No power | Existing items stay in the unit, but transfers stop. The unit warms up. From -10°C the food stays frozen for about two hours |

## Common problems

| Symptom | What to check |
|---|---|
| Items do not arrive | Check power, the stack limit, filter and priority |
| A port does not transfer | Check that the port is linked and both buildings have power |
| Nobody deconstructs or packs the unit | It still holds items. Point at the pause sign above it and [choose what to do with them](README.md#before-you-deconstruct-storage) |
| Food spoils during an outage | Cooling needs power. Add batteries |

## Related devices

- [Digital storage unit](PRF_DigitalStorageUnit_I.md)
- [Fridge I/O port](Ports/PRF_IOPort_IFridge.md)
- [Industrial cooker](../Food/PRF_SelfCookerI.md)
- [How storage works](README.md)

## Technical details

With Simple Utilities: Fridge or RimFridge, the fridge mod cools the items instead and shows its own controls. You can remove it later. The unit keeps its items and cools them by itself from then on.

The definition is in [Buildings_Storage.xml](../../../../Modules/Storage/StorageUnits/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../maintainers/GameSystems/Storage.md).
