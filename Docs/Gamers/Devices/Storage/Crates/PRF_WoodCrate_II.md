---
id: device/PRF_WoodCrate_II
defName: PRF_WoodCrate_II
category: Storage
family: crate
related: [PRF_WoodCrate_I, PRF_SteelCrate_I, PRF_SteelCrate_II, PRF_DigitalStorageUnit_I, PRF_SimplePuller_I]
requires: []
scene: scene/crate
language: en
---
# Wooden crate

## What it does

Stores up to 16 stacks in a small space without power. Stored items do not deteriorate.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **wooden stockpile crates** research.

Place it where haulers and arms can reach it.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Set priority and allowed items on the **Storage** tab. Use **Items** to search the contents. Crates can share storage settings through a storage group.

## Example

Place a crate beside a workbench, allow only its ingredients and give it a higher priority than the main warehouse.

## Operating states

| State | Meaning |
|---|---|
| Accepting | The crate has a free slot or a matching partial stack |
| Full | All slots are used. Items leave normally |

## Common problems

| Symptom | What to check |
|---|---|
| The crate stays empty | Check its filter, priority and access |
| Food spoils | A crate does not cool its contents. Put it in a cold room |
| An arm takes the wrong item | Set the filter on the arm. It can search the complete crate |

## Related devices

- [Small wooden crate](PRF_WoodCrate_I.md)
- [Small steel crate](PRF_SteelCrate_I.md)
- [Steel crate](PRF_SteelCrate_II.md)
- [Digital storage unit](../PRF_DigitalStorageUnit_I.md)
- [Transfer arm Mk.I](../../Logistics/TransferArms/PRF_SimplePuller_I.md)
- [How storage works](../README.md)

## Technical details

The marks on the lid show how full the crate is. The limit counts stacks, not single items.

The definition is in [Buildings_Storage.xml](../../../../../Modules/Storage/Crates/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../../maintainers/GameSystems/Storage.md).
