---
id: device/PRF_IOPort_II
defName: PRF_IOPort_II
category: Storage
family: port
related: [PRF_IOPort_I, PRF_IOPPusher_I, PRF_DigitalStorageUnit_I, PRF_TypeOneAssembler_I]
requires: []
scene: scene/port
language: en
---
# Advanced I/O port

## What it does

Gives colonists and machines access to linked storage from one place. Colonists can drop off and pick up goods, and machines can use many kinds of materials.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **improved wireless storage** research.

Place it inside a machine's input area to supply that machine.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Open the port settings.

1. Choose the storage unit.
2. Choose **To storage** or **From storage**.
3. Set the item filter.
4. Set a minimum and maximum if needed.

Select several ports to edit only the values you change. A port can be linked to a planned storage unit and connects after construction.

- **Accept deliveries** lets colonists deliver here when it shortens their walk.
- **Supply machines** lets machines take any unreserved ingredient they need.

## Example

Place the port in the input area of an assembler and turn on **Supply machines**. Several bills can use materials from the same port.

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
| Colonists still walk to storage | The route through this port is not shorter or the item is not allowed |

## Related devices

- [I/O port](PRF_IOPort_I.md)
- [I/O pusher](PRF_IOPPusher_I.md)
- [Digital storage unit](../PRF_DigitalStorageUnit_I.md)
- [Assembler](../../Production/Assemblers/PRF_TypeOneAssembler_I.md)
- [How storage works](../README.md)

## Technical details

Pickup requests are served on demand. The [mod settings](../../../ModSettings.md) contain an option for ports when the path to storage itself is blocked.

The definition is in [Buildings_Storage.xml](../../../../../Modules/Storage/Ports/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../../maintainers/GameSystems/Storage.md).
