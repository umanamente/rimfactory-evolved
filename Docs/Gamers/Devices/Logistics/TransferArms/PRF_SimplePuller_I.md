---
id: device/PRF_SimplePuller_I
defName: PRF_SimplePuller_I
category: Logistics
family: transfer-arm
related: [PRF_SimplePuller_II, PRF_SimplePuller_II_Side, PRF_SimplePuller_II_Wall, PRF_Conveyor_Simple_I, PRF_IOPort_I]
requires: []
scene: scene/puller
language: en
---
# Transfer arm Mk.I

## What it does

Moves items from one adjacent cell to another. It connects stockpiles, crates, belts, ports and machines.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic sorting systems** research.

The white cell is the input and the yellow cell is the output.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

The arm is **off** after construction. Select it, open **Arm settings** and press **On**.

| Option | What it does |
|---|---|
| Move everything | Takes whole stacks while the output has room |
| Keep stocked | Refills the output to the chosen number of each item and stops |
| Batches | Moves the chosen number at a time. **Smaller stacks too** lets it take less |
| Take forbidden items | Delivered items become allowed |

[How to choose a job](README.md#choose-the-job) explains the differences.

Choose the pickup and drop-off cells with **Route**. Set the allowed items on the **Storage** tab. The **Overclock** tab trades power for speed.

## Example

Place the arm between a stockpile and a machine. Allow only the ingredient, choose **Keep stocked** and set 20. The machine always has 20 of the ingredient, and the rest stays in the stockpile.

## Operating states

| State | Meaning |
|---|---|
| Off | The arm waits until you switch it on |
| Waiting | No allowed item is available at the input, or the stack is smaller than the batch |
| Stocked | The output holds the chosen number of each item |
| Moving | The arm carries an item |
| Waiting to place | The output is full or refuses the item. The arm keeps holding it |
| No power | Movement stops |

## Common problems

| Symptom | What to check |
|---|---|
| The new arm does nothing | Open **Arm settings** and press **On** |
| It leaves a stack at the input | **Batches** waits for a large enough stack. **Keep stocked** stops at the chosen number |
| It ignores an item | Check the filter, whether the item is forbidden and whether a colonist has reserved it |
| It holds an item and waits | Free the output cell or change the receiver's filter |
| It takes items from another part of a stockpile | When the input belongs to a stockpile, the whole stockpile is searched |
| It stops at a limit although little stock is in sight | With **Activate limit** and **No zone**, items in an [archival storage unit](../../Storage/PRF_ColdStorageUnit_I.md) count too. Raise the limit, choose a zone, or turn off **Count archived items** in the [mod settings](../../../ModSettings.md) |

## Related devices

- [Transfer arm Mk.II](PRF_SimplePuller_II.md)
- [Angled transfer arm Mk.II](PRF_SimplePuller_II_Side.md)
- [Wall transfer arm Mk.II](PRF_SimplePuller_II_Wall.md)
- [Conveyor belt](../Conveyors/PRF_Conveyor_Simple_I.md)
- [I/O port](../../Storage/Ports/PRF_IOPort_I.md)
- [How transfer arms work](README.md)

## Technical details

All four transfer arms share the same work cycle. They keep the picked item in their own container until the output accepts it.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Pullers/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
