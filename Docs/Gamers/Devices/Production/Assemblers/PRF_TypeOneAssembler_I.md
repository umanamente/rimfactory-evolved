---
id: device/PRF_TypeOneAssembler_I
defName: PRF_TypeOneAssembler_I
category: Production
family: assembler
related: [PRF_TypeTwoAssembler_I, PRF_TypeTwoAssembler_II, PRF_TypeTwoAssembler_III, PRF_RecipeDatabase, PRF_IOPort_II]
requires: []
scene: scene/assembler
language: en
---
# Assembler

## What it does

Crafts recipes learned from ordinary workbenches. It works without a colonist and has a constant skill level.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **universal auto-crafting** research.

Learn recipes with a [portable recipe database](../PRF_RecipeDatabase.md) and install it in the blue area. White cells are the input area, and the yellow cell is the output.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Learn a component recipe with the database, install the database nearby and add the bill. Provide steel through an advanced port.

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
| Bill is skipped | Check its skill requirement, repeat target and research |
| No recipes are available | The database has no power, is out of range or has not learned the recipe |

## Related devices

- [Adaptive assembler](PRF_TypeTwoAssembler_I.md)
- [Quantum assembler (prime)](PRF_TypeTwoAssembler_II.md)
- [Quantum assembler (overclocked)](PRF_TypeTwoAssembler_III.md)
- [Portable recipe database](../PRF_RecipeDatabase.md)
- [Advanced I/O port](../../Storage/Ports/PRF_IOPort_II.md)
- [How production machines work](../README.md)

## Technical details

Its artistic skill is lower than its other skills, so it suits standard goods better than art.

The definition is in [Buildings_Assemblers.xml](../../../../../Modules/Production/Assemblers/Data/Defs/ThingDefs_Buildings/Buildings_Assemblers.xml). Developers can read about [machine systems](../../../../maintainers/GameSystems/Machines.md).
