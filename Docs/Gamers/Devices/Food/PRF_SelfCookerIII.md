---
id: device/PRF_SelfCookerIII
defName: PRF_SelfCookerIII
category: Food
family: cooker
related: [PRF_SelfCookerI, PRF_SelfCookerII, PRF_SelfPrepper, PRF_IOPort_II]
requires: []
scene: scene/cookers
language: en
---
# Spacer cooker

## What it does

Prepares electric stove recipes with cooking skill 20. Meals made here do not carry food poisoning from poor cooking.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **intelligent assemblers** research.

The white cells are the input area, and the yellow cell is the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Use it as the main kitchen of a large colony and send lavish meals to cold storage.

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

- [Industrial cooker](PRF_SelfCookerI.md)
- [Modern auto-cooker](PRF_SelfCookerII.md)
- [Industrial food processor](PRF_SelfPrepper.md)
- [Advanced I/O port](../Storage/Ports/PRF_IOPort_II.md)

## Technical details

**Overclock** changes speed and input range separately.

The definition is in [Buildings_Cooking.xml](../../../../Modules/Food/Cooking/Data/Defs/ThingDefs_Buildings/Buildings_Cooking.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
