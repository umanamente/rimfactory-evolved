---
id: device/PRFCoolDSU
defName: PRFCoolDSU
category: Storage
family: digital-storage
related: [PRF_DigitalStorageUnit_I, PRF_IOPort_IFridge, PRF_SelfCookerI]
requires: [Simple Utilities: Fridge, RimFridge: Now with Shelves!]
scene: scene/storage
language: en
---
# Refrigerated digital storage unit

## What it does

Combines digital storage with refrigeration from a supported fridge mod. Use it for meals, meat and medicine.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **Thornsworth holographic storage** research. The device appears only with one of these: Simple Utilities: Fridge, RimFridge: Now with Shelves!.

It replaces a large freezer but needs stable power.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Use the **Storage** tab for priority and filters. The **Items** tab searches, sorts and pins stored items. **Ports** manages all connected ports.

The [storage guide](README.md) explains capacity and power.

## Example

Set it to accept raw food. Link an output port near an automatic cooker.

## Operating states

| State | Meaning |
|---|---|
| Powered | Ports work and the unit accepts items |
| Full | New stacks are refused. Partial stacks can still be filled |
| No power | Existing items stay safe, but transfers stop |

## Common problems

| Symptom | What to check |
|---|---|
| Items do not arrive | Check power, the stack limit, filter and priority |
| A port does not transfer | Check that the port is linked and both buildings have power |
| Items disappear after deconstruction | By default, deconstruction destroys the contents. Empty the unit first or enable **Keep items when deconstructing the DSU** in the [mod settings](../../ModSettings.md) |
| Food spoils during an outage | Cooling needs power. Add batteries |

## Related devices

- [Digital storage unit](PRF_DigitalStorageUnit_I.md)
- [Fridge I/O port](Ports/PRF_IOPort_IFridge.md)
- [Industrial cooker](../Food/PRF_SelfCookerI.md)
- [How storage works](README.md)

## Technical details

The fridge mod controls the cooling. Its version can affect this device.

The definition is in [SimpleFridge.xml](../../../../Compatibility/Mods/FridgeUtilities/Data/Patches/SimpleFridge.xml). Developers can read about [storage systems](../../../maintainers/GameSystems/Storage.md).
