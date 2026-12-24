---
id: device/PRF_ItemSlide
defName: PRF_ItemSlide
category: Storage
family: item-chute
related: [PRF_Conveyor_Simple_I, PRF_SmartHopper, PRF_WoodCrate_I]
requires: []
scene: scene/chute
language: en
---
# Item chute

## What it does

Accepts deliveries from colonists and drones and pushes them onto the belt or cell in front. It needs no power.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic conveyor networks** research.

Point the front at a belt. Two chutes cannot be placed directly in a row.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Set the priority and filter on the **Storage** tab. The chute holds four stacks.

## Example

Place a chute at the start of a belt and allow steel with a high priority. Haulers fill the chute, and the belt takes the steel to a machine.

## Operating states

| State | Meaning |
|---|---|
| Empty | Waiting for deliveries |
| Pushing | The first free stack is offered to the output |
| Blocked | The receiver is full or refuses the item |
| Waiting for a colonist | The stack is reserved |

## Common problems

| Symptom | What to check |
|---|---|
| Items stay inside | Check the direction and the receiver's filter |
| Haulers do not use it | Raise its priority and allow the item |

## Related devices

- [Conveyor belt](../Logistics/Conveyors/PRF_Conveyor_Simple_I.md)
- [Smart hopper](../Logistics/Hoppers/PRF_SmartHopper.md)
- [Small wooden crate](Crates/PRF_WoodCrate_I.md)
- [How storage works](README.md)

## Technical details

The definition is in [Buildings_Storage.xml](../../../../Modules/Storage/ItemSlides/Data/Defs/ThingDefs_Buildings/Buildings_Storage.xml). Developers can read about [storage systems](../../../maintainers/GameSystems/Storage.md).
