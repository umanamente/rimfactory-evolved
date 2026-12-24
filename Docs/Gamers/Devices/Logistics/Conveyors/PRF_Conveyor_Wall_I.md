---
id: device/PRF_Conveyor_Wall_I
defName: PRF_Conveyor_Wall_I
category: Logistics
family: conveyor
related: [PRF_Conveyor_Simple_I, PRF_Conveyor_Splitter_Wall, PRF_SimplePuller_II_Wall]
requires: []
scene: scene/conveyor
language: en
---
# Wall belt

## What it does

Moves items inside or through a wall. Rooms on both sides stay insulated, so it suits freezers and prisons.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic conveyor networks** research.

Place it on an existing wall. It cannot stand on its own.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Select a belt to extend or turn the line. **Holding belt** keeps an item at the end until an arm or machine takes it. Without this option the last belt puts the item on the ground or into storage. **Batch** lets the belt [collect items](README.md#collect-items-on-a-belt) before it sends them on.

## Example

Build a surface belt up to a freezer wall, place one wall belt in the wall and continue with a belt inside.

## Operating states

| State | Meaning |
|---|---|
| Empty | The belt is ready for an item |
| Moving | A stack is travelling to the next cell |
| Collecting | The belt waits until its batch is complete |
| Waiting | The next cell cannot accept the stack. It stays on the belt |
| No power | Movement stops and the stack stays in place |

## Common problems

| Symptom | What to check |
|---|---|
| Items stop at the end | Look at the cell in front. Its storage may be full, filtered or reserved. The belt retries on its own |
| Two belts do not connect | Belts facing each other cannot pass items. Turn one of them |
| The blueprint is refused | Build the wall first |

## Related devices

- [Conveyor belt](PRF_Conveyor_Simple_I.md)
- [Wall turntable](PRF_Conveyor_Splitter_Wall.md)
- [Wall transfer arm Mk.II](../TransferArms/PRF_SimplePuller_II_Wall.md)
- [How belts work](README.md)

## Technical details

The belt runs at the speed of the fastest belt connected to it. When turntables and wall belts stand next to each other, the whole chain shares that speed. Select it to see the current value.

The wall remains in place and supports the roof. The belt connects to ordinary surface belts.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Conveyors/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
