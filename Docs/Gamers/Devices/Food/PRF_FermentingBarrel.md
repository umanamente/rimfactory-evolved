---
id: device/PRF_FermentingBarrel
defName: PRF_FermentingBarrel
category: Food
family: fermenting-tank
related: [PRF_SelfPrepper, PRF_SelfCookerI, PRF_IOPort_II]
requires: []
scene: scene/fermenter
language: en
---
# Fermenting tank

## What it does

Turns wort into beer without a colonist and keeps the temperature right for fermentation.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **beer brewing** and **self-cooking** research.

The white cells are the input area, and the yellow cell is the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Bring wort from the food processor on a belt and choose a freezer or dining room stockpile for the beer.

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
| Raw hops are ignored | Turn hops into wort first |
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |

## Related devices

- [Industrial food processor](PRF_SelfPrepper.md)
- [Industrial cooker](PRF_SelfCookerI.md)
- [Advanced I/O port](../Storage/Ports/PRF_IOPort_II.md)

## Technical details

The definition is in [Buildings_Cooking.xml](../../../../Modules/Food/Fermentation/Data/Defs/ThingDefs_Buildings/Buildings_Cooking.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
