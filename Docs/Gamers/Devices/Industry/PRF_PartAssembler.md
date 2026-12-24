---
id: device/PRF_PartAssembler
defName: PRF_PartAssembler
category: Industry
family: partassembler
related: [PRF_TypeOneAssembler_I, TableRoboticMachining, PRF_IOPort_II]
requires: []
scene: scene/parts-assembler
language: en
---
# Basic assembler

## What it does

Makes components, chips, frames and other parts used by RimFactory devices. It has its own recipes and needs no recipe database.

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

Add a bill for components and supply its ingredients from storage. Choose **Do until you have X** so production stops at the desired stock.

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

- [Assembler](../Production/Assemblers/PRF_TypeOneAssembler_I.md)
- [Robotic machining table](../Production/TableRoboticMachining.md)
- [Advanced I/O port](../Storage/Ports/PRF_IOPort_II.md)

## Technical details

**Overclock** changes speed and input range separately.

The definition is in [Buildings_Industry.xml](../../../../Modules/Industry/PartsAssembler/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
