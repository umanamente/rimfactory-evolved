---
id: device/PRF_MeatGrinder
defName: PRF_MeatGrinder
category: Food
family: butcher
related: [PRF_Slaughterhouse, PRF_SelfCookerII, PRF_SelfPrepper]
requires: []
scene: scene/grinder
language: en
---
# Meat grinder

## What it does

Butchers corpses without a colonist and produces meat and leather.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **self-cooking** research.

The white cells are the input area, and the yellow cell is the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Send carcasses from the slaughterhouse to its input area. Allow only animals in the bill.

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
| Colonists are upset | Exclude human corpses from the bill |
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |

## Related devices

- [Advanced slaughterhouse](../AnimalHandling/PRF_Slaughterhouse.md)
- [Modern auto-cooker](PRF_SelfCookerII.md)
- [Industrial food processor](PRF_SelfPrepper.md)

## Technical details

Uses recipes of the butcher table.

The definition is in [Buildings_Cooking.xml](../../../../Modules/Food/Preparation/Data/Defs/ThingDefs_Buildings/Buildings_Cooking.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
