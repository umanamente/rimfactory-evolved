---
id: device/PRF_DigitalStorageUnit_I
defName: PRF_DigitalStorageUnit_I
category: Storage
family: digital-storage
related: [PRF_ColdStorageUnit_I, PRF_IOPort_I, PRF_IOPort_II, PRF_IOPPusher_I]
requires: []
scene: scene/storage
language: en
---
# Digital storage unit

## What it does

Holds a large stock in one building. Ports can bring items in or out anywhere on the same map.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **Thornsworth holographic storage** research.

Leave a path to it for direct deliveries, or place ports closer to your workshops.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Use the **Storage** tab for priority and filters. The **Items** tab searches, sorts and pins stored items. **Ports** manages all connected ports.

The [storage guide](README.md) explains capacity and power.

## Example

Build the unit in a central warehouse. Place an advanced port beside an assembler and link it. The machine can now use the main stock.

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

## Related devices

- [Archival storage unit](PRF_ColdStorageUnit_I.md)
- [I/O port](Ports/PRF_IOPort_I.md)
- [Advanced I/O port](Ports/PRF_IOPort_II.md)
- [I/O pusher](Ports/PRF_IOPPusher_I.md)
- [How storage works](README.md)

## Technical details

Items remain on the map in the central cell. The capacity can be changed in the mod settings. Power use grows with each stack.

The definition is in [Buildings_Storage.xml](../../../../Modules/Storage/StorageUnits/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../maintainers/GameSystems/Storage.md).
