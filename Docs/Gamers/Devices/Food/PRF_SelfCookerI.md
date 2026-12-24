---
id: device/PRF_SelfCookerI
defName: PRF_SelfCookerI
category: Food
family: cooker
related: [PRF_SelfCookerII, PRF_SelfCookerIII, PRF_SelfPrepper, PRF_IOPort_II]
requires: []
scene: scene/cookers
language: en
---
# Industrial cooker

## What it does

Prepares nutrient paste, simple meals and pemmican without a cook.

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

Supply rice with a transfer arm, add a simple meal bill and move finished meals to a freezer.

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
| Food in the input area spoils | Keep a small supply or cool the room |
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |

## Related devices

- [Modern auto-cooker](PRF_SelfCookerII.md)
- [Spacer cooker](PRF_SelfCookerIII.md)
- [Industrial food processor](PRF_SelfPrepper.md)
- [Advanced I/O port](../Storage/Ports/PRF_IOPort_II.md)

## Technical details

Cooking skill is 8.

The definition is in [Buildings_Cooking.xml](../../../../Modules/Food/Cooking/Data/Defs/ThingDefs_Buildings/Buildings_Cooking.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
