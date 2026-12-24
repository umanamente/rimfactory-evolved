---
id: device/PRF_Conveyor_Splitter_I
defName: PRF_Conveyor_Splitter_I
category: Logistics
family: turntable
related: [PRF_Conveyor_Splitter_Wall, PRF_Conveyor_Splitter_UG, PRF_Conveyor_Simple_I]
requires: []
scene: scene/splitter
language: en
---
# Conveyor turntable

## What it does

Joins several belts and sends items to different outputs. Use it to sort a mixed line or share items between machines.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic sorting systems** research.

Place it where belts meet. Belts pointing at it become inputs.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Choose **Route**. Left-click a side to select it and right-click to open or close it. Set a priority and an item filter for each output. You can edit several turntables together.

The highest priority output that accepts the item is used first. Outputs with the same priority take turns. An item waits in the middle until the next belt has a free place. The turntable keeps that place, so nothing else can take it while the item is on its way. If the preferred output is occupied, the turntable tries another suitable one. Lines that meet behind an output take turns.

## Example

Bring a mixed belt to the turntable. Allow only stone blocks on the left output with high priority. Allow everything on the front output with low priority. Blocks turn left and the rest continues.

## Operating states

| State | Meaning |
|---|---|
| Input | Items arrive from this side |
| Open output | Items may leave through this side |
| Closed output | The side is disabled |
| Waiting | No open output accepts the item |
| No power | Items stay on the turntable |

## Common problems

| Symptom | What to check |
|---|---|
| Everything goes in one direction | Compare priorities. A high priority output is always tried before a normal one |
| An item does not leave | No filter allows it. Keep one low priority output for all other items |
| Items fall on the ground | An open side without a belt can place items on its cell. Close it if you do not need it |

## Related devices

- [Wall turntable](PRF_Conveyor_Splitter_Wall.md)
- [Underground turntable](PRF_Conveyor_Splitter_UG.md)
- [Conveyor belt](PRF_Conveyor_Simple_I.md)
- [How belts work](README.md)

## Technical details

The turntable runs at the speed of the fastest belt connected to it. When turntables and wall belts stand next to each other, the whole chain shares that speed. Select it to see the current value. A closed output does not count as a connection.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Conveyors/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
