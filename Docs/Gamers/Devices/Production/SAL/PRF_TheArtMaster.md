---
id: device/PRF_TheArtMaster
defName: PRF_TheArtMaster
category: Production
family: sal
related: [PRF_TheArtMachine, PRF_MrTsArtMachine]
requires: []
scene: scene/sal
language: en
---
# S.A.L. art machine Mk.II

## What it does

Creates high-skill art at a sculpting bench without a colonist.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **S.A.L. art II** research.

Place it on the sculpting bench's interaction cell, where a colonist would stand, with the arrow facing the sculpting bench.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Add bills to the sculpting bench, not to this machine. Choose the output cell with **Output**. **Overclock** can enlarge the input area on models that support it.

## Example

Place blocks in the input area and add a small sculpture bill. Send finished sculptures to storage.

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

- [S.A.L. art machine Mk.I](PRF_TheArtMachine.md)
- [Thornsworth's art machine](../../Industry/PRF_MrTsArtMachine.md)
- [How production machines work](../README.md)

## Technical details

Skill levels: Artistic 18, crafting 9. When the workbench is actually moved or removed, the machine is packed. Ingredients of an unfinished cycle are returned.

The definition is in [Buildings_SAL_Like.xml](../../../../../Modules/Production/SAL/Data/Defs/ThingDefs_Buildings/Buildings_SAL_Like.xml). Developers can read about [machine systems](../../../../maintainers/GameSystems/Machines.md).
