---
id: device/PRF_StoneWorks
defName: PRF_StoneWorks
category: Industry
family: mason
related: [PRF_Recycler, PRF_MrTsArtMachine, PRF_MineShaft]
requires: []
scene: scene/stone
language: en
---
# Industrial automatic mason

## What it does

Cuts stone chunks into blocks without a colonist.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **stonecutting** and **Euler's identity** research.

The white cells are the input area, and the yellow cell is the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Place stone chunks near the input, add a bill for blocks and send the output to a construction stockpile.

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
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |

## Related devices

- [Smart recycler](PRF_Recycler.md)
- [Thornsworth's art machine](PRF_MrTsArtMachine.md)
- [Mine shaft](../Mining/PRF_MineShaft.md)

## Technical details

Uses recipes of the stonecutter's table, including those added by other mods.

The definition is in [Buildings_Industry.xml](../../../../Modules/Industry/StoneWorks/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
