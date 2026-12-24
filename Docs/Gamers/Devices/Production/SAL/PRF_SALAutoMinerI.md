---
id: device/PRF_SALAutoMinerI
defName: PRF_SALAutoMinerI
category: Production
family: sal
related: [PRF_AutoCrafter, PRF_BillTypeMiner_I]
requires: []
scene: scene/sal
language: en
---
# S.A.L. automated miner

## What it does

Operates a deep drill in place of a colonist.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **S.A.L. specialization** and **automatic quarries** research.

Place it on the deep drill's interaction cell, where a colonist would stand, with the arrow facing the deep drill.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

The drill needs no bills. Place it over a scanned deposit. Choose the output cell with **Output**. **Overclock** can enlarge the input area on models that support it.

## Example

Place a deep drill on a deposit and this machine at its interaction cell. Ore appears at the chosen output.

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
- [Plasma drill](../../Mining/PRF_BillTypeMiner_I.md)
- [How production machines work](../README.md)

## Technical details

Skill levels: Mining 12. When the workbench is actually moved or removed, the machine is packed. Ingredients of an unfinished cycle are returned.

The definition is in [Buildings_SAL_Like.xml](../../../../../Modules/Production/SAL/Data/Defs/ThingDefs_Buildings/Buildings_SAL_Like.xml). Developers can read about [machine systems](../../../../maintainers/GameSystems/Machines.md).
