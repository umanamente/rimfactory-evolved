---
id: device/PRF_Conveyor_Simple_II
defName: PRF_Conveyor_Simple_II
category: Logistics
family: conveyor
related: [PRF_Conveyor_Simple_I, PRF_Conveyor_Simple_III, PRF_Conveyor_Splitter_I, PRF_SimplePuller_I, PRF_ItemSlide]
requires: []
scene: scene/conveyor
language: en
---
# Fast conveyor belt

## What it does

Carries stacks at twice the speed of the basic belt. Use it where several lines join or a machine empties the basic belt too quickly.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic sorting systems** research.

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
| A fast line backs up | Items can move only as fast as the slowest belt or receiver after them |

## Related devices

- [Conveyor belt](PRF_Conveyor_Simple_I.md)
- [Express conveyor belt](PRF_Conveyor_Simple_III.md)
- [Conveyor turntable](PRF_Conveyor_Splitter_I.md)
- [Transfer arm Mk.I](../TransferArms/PRF_SimplePuller_I.md)
- [Item chute](../../Storage/PRF_ItemSlide.md)
- [How belts work](README.md)

## Technical details

Each belt holds one stack and passes the whole stack to its neighbor. Belts of different speeds connect to each other.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Conveyors/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
