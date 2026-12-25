---
id: device/PRF_IOPort_I
defName: PRF_IOPort_I
category: Storage
family: port
related: [PRF_IOPort_II, PRF_IOPPusher_I, PRF_DigitalStorageUnit_I, PRF_SimplePuller_I]
requires: []
scene: scene/port
language: en
---
# I/O port

## What it does

Connects one cell to a digital or archival storage unit anywhere on the map. It either stores items or keeps one kind ready for use.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **Thornsworth holographic storage** research.

The linked unit must be on the same map. If one of them moves to another map, the port stops and shows the link sign. It works again by itself when both are on the same map.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Open the port settings.

1. Choose the storage unit.
2. Choose **To storage** or **From storage**.
3. Set the item filter.
4. Set a minimum and maximum if needed.

Select several ports to edit only the values you change. A port can be linked to a planned storage unit and connects after construction.

## Example

Link a port beside a workbench, choose **From storage** and allow only steel with a maximum of 75. A stack appears on the port and is refilled after use.

## Operating states

| State | Meaning |
|---|---|
| Input | Allowed items on the port move into storage |
| Output | The port keeps an allowed stack ready |
| Offline | The port has no link, or one of the buildings has no power |
| Waiting | The stack is reserved, storage is full or no matching item is available |

## Common problems

| Symptom | What to check |
|---|---|
| No link | Choose **Storage** and select a unit |
| The port is empty | Check the direction, filter, minimum and stored items |
| Items return to storage | The amount is below the set minimum or the filter changed |

## Related devices

- [Advanced I/O port](PRF_IOPort_II.md)
- [I/O pusher](PRF_IOPPusher_I.md)
- [Digital storage unit](../PRF_DigitalStorageUnit_I.md)
- [Transfer arm Mk.I](../../Logistics/TransferArms/PRF_SimplePuller_I.md)
- [How storage works](../README.md)

## Technical details

A colonist who can stand next to an output port can take the item without walking to the storage unit.

The definition is in [Buildings_Storage.xml](../../../../../Modules/Storage/Ports/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../../maintainers/GameSystems/Storage.md).
