---
id: device/PRF_Conveyor_Simple_I
defName: PRF_Conveyor_Simple_I
category: Logistics
family: conveyor
related: [PRF_Conveyor_Simple_II, PRF_Conveyor_Simple_III, PRF_Conveyor_Splitter_I, PRF_SimplePuller_I, PRF_ItemSlide]
requires: []
scene: scene/conveyor
language: en
---
# Conveyor belt

## What it does

Carries stacks between machines, storage and other belts. This is the first belt you can build and the usual choice for a starter line.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic conveyor networks** research.

Hold the left mouse button and drag to lay a line. The arrow shows the direction of travel. Go back over the line to shorten it, or press Esc to cancel. The line [passes walls and obstacles](README.md#walls-and-obstacles) on its own.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Select a belt to extend or turn the line. **Holding belt** keeps an item at the end until an arm or machine takes it. Without this option the last belt puts the item on the ground or into storage. **Batch** lets the belt [collect items](README.md#collect-items-on-a-belt) before it sends them on.

## Example

Put a [transfer arm](../TransferArms/PRF_SimplePuller_I.md) beside a crate and choose the belt as its output. Lead the belt to a stockpile. Turn the arm on. A stack should travel along the line and land in the stockpile.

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
| A belt has no power | Connect it to the grid. Surface belts carry power along the line |
| Drones or colonists carry items off the ground | Use a stockpile or storage at the end of the line |

## Related devices

- [Fast conveyor belt](PRF_Conveyor_Simple_II.md)
- [Express conveyor belt](PRF_Conveyor_Simple_III.md)
- [Conveyor turntable](PRF_Conveyor_Splitter_I.md)
- [Transfer arm Mk.I](../TransferArms/PRF_SimplePuller_I.md)
- [Item chute](../../Storage/PRF_ItemSlide.md)
- [How belts work](README.md)

## Technical details

Each belt holds one stack and passes the whole stack to its neighbor. Belts of different speeds connect to each other.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Conveyors/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
