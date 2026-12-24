---
id: device/PRF_IOPort_IFridge
defName: PRF_IOPort_IFridge
category: Storage
family: port
related: [PRF_IOPort_I, PRFCoolDSU, PRF_SelfCookerI]
requires: []
scene: scene/port
language: en
---
# Fridge I/O port

## What it does

Works as an I/O port that keeps the item on its cell cold.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **Thornsworth holographic storage** and **air conditioning** research.

The linked unit must be on the same map. If one of them moves to another map, the port stops and shows the link sign. It works again by itself when both are on the same map.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Open the port settings.

1. Choose the storage unit.
2. Choose **To storage** or **From storage**.
3. Set the item filter.
4. Set a minimum and maximum if needed.

The buttons below the port set the target temperature. It starts at -10°C.

Select several ports to edit only the values you change. A port can be linked to a planned storage unit and connects after construction.

## Example

Place it in a dining room, choose **From storage** and allow meals.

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
| Food on the port spoils | Check power and the target temperature |

## Related devices

- [I/O port](PRF_IOPort_I.md)
- [Refrigerated digital storage unit](../PRFCoolDSU.md)
- [Industrial cooker](../../Food/PRF_SelfCookerI.md)
- [How storage works](../README.md)

## Technical details

With Simple Utilities: Fridge or RimFridge, the fridge mod cools the item instead and shows its own controls.

The definition is in [Buildings_Storage.xml](../../../../../Modules/Storage/Ports/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../../maintainers/GameSystems/Storage.md).
