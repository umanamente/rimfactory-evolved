---
id: device/PRF_ColdStorageUnit_I
defName: PRF_ColdStorageUnit_I
category: Storage
family: digital-storage
related: [PRF_DigitalStorageUnit_I, PRF_IOPort_I, PRF_IOPort_II]
requires: []
scene: scene/storage
language: en
---
# Archival storage unit

## What it does

Archives up to 10,000 stacks, far more than a digital storage unit. Colonists can deliver to it directly and take items through ports.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **improved wireless storage** research.

Build at least one linked port. Without it, the archive cannot hand out items.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Use the **Storage** tab for priority and filters. The **Items** tab searches, sorts and pins stored items. **Ports** manages all connected ports.

The [storage guide](README.md) explains capacity and power.

## Example

Send tainted clothes and spare weapons to the archive. Keep daily materials in a normal digital storage unit.

## Operating states

| State | Meaning |
|---|---|
| Powered | Ports work and the unit accepts items |
| Full | New stacks are refused. Partial stacks can still be filled |
| Colonist access off | Colonists do not deliver. Ports still work |
| No power | Existing items stay safe, but deliveries, ports and trade stop |

## Common problems

| Symptom | What to check |
|---|---|
| Items do not arrive | Check power, the stack limit, filter, priority and the colonist access button |
| A port does not transfer | Check that the port is linked and both buildings have power |
| Items disappear after deconstruction | By default, deconstruction destroys the contents. Empty the unit first or enable **Keep items when deconstructing the DSU** in the [mod settings](../../ModSettings.md) |
| Food still spoils | The archive has no refrigerator. Cool its room or use a refrigerated unit |

## Related devices

- [Digital storage unit](PRF_DigitalStorageUnit_I.md)
- [I/O port](Ports/PRF_IOPort_I.md)
- [Advanced I/O port](Ports/PRF_IOPort_II.md)
- [How storage works](README.md)

## Technical details

A powered archive works as a trade beacon for its own contents. Silver inside also pays for services such as a request to a faction.

Archived items are kept in the building instead of on the map. Some mods that search map cells may not see them. A mod setting decides whether they count toward colony wealth.

The definition is in [Buildings_Storage.xml](../../../../Modules/Storage/StorageUnits/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../maintainers/GameSystems/Storage.md).
