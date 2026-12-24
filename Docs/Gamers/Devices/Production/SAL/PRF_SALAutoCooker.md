---
id: device/PRF_SALAutoCooker
defName: PRF_SALAutoCooker
category: Production
family: sal
related: [PRF_AutoCrafter, PRF_SelfCookerII]
requires: []
scene: scene/sal
language: en
---
# S.A.L. automated cooker

## What it does

Cooks at a stove in place of a colonist. Its cooking skill is 12, higher than that of the general models. It works as fast as the S.A.L. assembler Mk.I and half as fast as the Mk.II.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **S.A.L. autonomous cooking** research.

Place it on the stove's interaction cell, where a colonist would stand, with the arrow facing the stove.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Add bills to the stove, not to this machine. Choose the output cell with **Output**. **Overclock** can enlarge the input area on models that support it.

## Example

Put ingredients around the machine and add a simple meal bill to the stove. Send meals to a freezer belt.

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

- [S.A.L. assembler Mk.II](PRF_AutoCrafter.md)
- [Modern auto-cooker](../../Food/PRF_SelfCookerII.md)
- [How production machines work](../README.md)

## Technical details

Skill levels: Cooking 12, crafting 8. When the workbench is actually moved or removed, the machine is packed. Ingredients of an unfinished cycle are returned.

The definition is in [Buildings_SAL_Like.xml](../../../../../Modules/Production/SAL/Data/Defs/ThingDefs_Buildings/Buildings_SAL_Like.xml). Developers can read about [machine systems](../../../../maintainers/GameSystems/Machines.md).
