---
id: device/PRF_IOPPusher_I
defName: PRF_IOPPusher_I
category: Storage
family: port
related: [PRF_IOPort_I, PRF_IOPort_II, PRF_Conveyor_Simple_I, PRF_DigitalStorageUnit_I]
requires: []
scene: scene/port
language: en
---
# I/O pusher

## What it does

Takes items from linked storage and pushes them into the cell in front. It replaces an output port and a transfer arm.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **improved wireless storage** research.

Point the front at a belt, machine or storage cell.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Choose storage, then set the item filter and limits. The pusher only sends items out.

## Example

Point the pusher at the start of a belt and allow one ingredient. The belt receives stacks while there is free space.

## Operating states

| State | Meaning |
|---|---|
| Pushing | An allowed stack goes to the cell in front |
| Waiting | No matching item is stored or the output is blocked |
| Offline | The pusher has no link or power |

## Common problems

| Symptom | What to check |
|---|---|
| It never stops | Set limits or let the line fill. A belt in front keeps taking items |

## Related devices

- [I/O port](PRF_IOPort_I.md)
- [Advanced I/O port](PRF_IOPort_II.md)
- [Conveyor belt](../../Logistics/Conveyors/PRF_Conveyor_Simple_I.md)
- [Digital storage unit](../PRF_DigitalStorageUnit_I.md)
- [How storage works](../README.md)

## Technical details

The definition is in [Buildings_Storage.xml](../../../../../Modules/Storage/StorageUnits/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../../maintainers/GameSystems/Storage.md).
