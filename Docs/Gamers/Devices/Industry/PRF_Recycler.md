---
id: device/PRF_Recycler
defName: PRF_Recycler
category: Industry
family: recycler
related: [PRF_FurnaceIII, PRF_StoneWorks, PRF_IOPort_II]
requires: []
scene: scene/recycler
language: en
---
# Smart recycler

## What it does

Breaks weapons, clothes and mechanoid corpses into materials. Some of the original material is lost.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **complex machine applications** research.

The white cells are the input area, and the yellow cell is the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Allow low-quality clothes in a bill and supply them through a port. Keep valuable equipment out of the bill filter.

## Operating states

| State | Meaning |
|---|---|
| Ready | The machine looks for a bill and ingredients |
| Working | Ingredients are inside and progress is shown |
| Waiting to place | The output is blocked. Finished products stay in the machine |
| No power or breakdown | Work stops and progress is kept |

## Common problems

| Symptom | What to check |
|---|---|
| Useful equipment was destroyed | Limit quality, hit points and item types in the bill |
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |

## Related devices

- [Advanced furnace](PRF_FurnaceIII.md)
- [Industrial automatic mason](PRF_StoneWorks.md)
- [Advanced I/O port](../Storage/Ports/PRF_IOPort_II.md)

## Technical details

It can also destroy stone chunks and other unwanted items. Destroyed items are lost for good.

The definition is in [Buildings_Industry.xml](../../../../Modules/Industry/Recycler/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
