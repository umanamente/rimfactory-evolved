---
id: device/PRF_RecipeDatabase
defName: PRF_RecipeDatabase
category: Production
family: recipe-database
related: [PRF_TypeOneAssembler_I, PRF_TypeTwoAssembler_I, PRF_TypeTwoAssembler_II, TableRoboticMachining]
requires: []
scene: scene/recipe-db
language: en
---
# Portable recipe database

## What it does

Learns recipes from workbenches and shares them with nearby assemblers. One database can store recipes from several benches.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **magnetic tape** research.

Place it near a workbench first. White cells show the area in which it can learn.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Place the database near a workbench.
2. Open **Recipes**, choose a recipe and press **Learn**.
3. Wait until learning finishes.
4. Uninstall it and place it in an assembler's blue area.

## Example

Place it near a machining table and learn the recipe for components. Move it to an assembler and add the component bill.

## Operating states

| State | Meaning |
|---|---|
| Learning | A recipe is being imported |
| Queued | More recipes will follow |
| Ready | Assemblers in range can use the saved recipes |
| No power | Learning and sharing stop |

## Common problems

| Symptom | What to check |
|---|---|
| A recipe is missing | Show **learnable** recipes and check that the workbench is in range and its research is complete |
| Learning restarts after moving | Moving keeps finished recipes but interrupts the current one |

## Related devices

- [Assembler](Assemblers/PRF_TypeOneAssembler_I.md)
- [Adaptive assembler](Assemblers/PRF_TypeTwoAssembler_I.md)
- [Quantum assembler (prime)](Assemblers/PRF_TypeTwoAssembler_II.md)
- [Robotic machining table](TableRoboticMachining.md)
- [How production machines work](README.md)

## Technical details

The import radius can be changed in the mod settings.

The definition is in [Buildings_Assemblers.xml](../../../../Modules/Production/RecipeDatabase/Data/Defs/ThingDefs_Buildings/Buildings_Assemblers.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
