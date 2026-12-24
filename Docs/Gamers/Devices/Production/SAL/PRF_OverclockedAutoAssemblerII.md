---
id: device/PRF_OverclockedAutoAssemblerII
defName: PRF_OverclockedAutoAssemblerII
category: Production
family: sal
related: [PRF_OverclockedAutoAssembler, PRF_GodlyCrafter, TableRoboticMachining]
requires: []
scene: scene/sal
language: en
---
# S.A.L. overclocked assembler Mk.II

## What it does

Works at a bench even faster than the first overclocked model. Its skill stays minimal.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **S.A.L. autonomous overclocking II** research.

Place it on the workbench's interaction cell, where a colonist would stand, with the arrow facing the workbench.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Add bills to the workbench, not to this machine. Choose the output cell with **Output**. **Overclock** can enlarge the input area on models that support it.

## Example

Place it at a tailoring bench, add a clothing bill to the bench and supply cloth in the input area.

## Operating states

| State | Meaning |
|---|---|
| Waiting for a workbench | The target is missing, broken or without power |
| Ready | The machine looks for a bill and ingredients |
| Working | Ingredients are inside and progress is shown |
| Waiting to place | The output is blocked. Finished products stay in the machine |
| No power or breakdown | Work stops and progress is kept |

## Common problems

| Symptom | What to check |
|---|---|
| The machine cannot be placed | Its front must touch the bench at the interaction cell |
| Insufficient skill | Use a model with higher skill or choose another recipe |
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |

## Related devices

- [S.A.L. overclocked assembler](PRF_OverclockedAutoAssembler.md)
- [S.A.L. prime crafter](PRF_GodlyCrafter.md)
- [Robotic machining table](../TableRoboticMachining.md)
- [How production machines work](../README.md)

## Technical details

Skill levels: All skills 1. When the workbench is actually moved or removed, the machine is packed. Ingredients of an unfinished cycle are returned.

The definition is in [Buildings_SAL_Like.xml](../../../../../Modules/Production/SAL/Data/Defs/ThingDefs_Buildings/Buildings_SAL_Like.xml). Developers can read about [machine systems](../../../../maintainers/GameSystems/Machines.md).
