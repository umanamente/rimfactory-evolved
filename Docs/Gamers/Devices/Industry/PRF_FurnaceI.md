---
id: device/PRF_FurnaceI
defName: PRF_FurnaceI
category: Industry
family: furnace
related: [PRF_FurnaceII, PRF_FurnaceIII, PRF_Recycler]
requires: []
scene: scene/furnaces
language: en
---
# Blast furnace

## What it does

Smelts slag and burns unwanted clothes, weapons and corpses without electricity. It suits an early colony.

## How to build

Open the **Industrial** menu. It requires **clockwork principle** research.

The white cells are the input area, and the yellow cell is the output. It produces heat, so leave ventilation in a closed room.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Put steel slag in the input area and add the smelting bill. Haulers keep the furnace supplied with wood.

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
| The fire is out | Deliver fuel. Check the target fuel level |
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |

## Related devices

- [Industrial furnace](PRF_FurnaceII.md)
- [Advanced furnace](PRF_FurnaceIII.md)
- [Smart recycler](PRF_Recycler.md)

## Technical details

By default it burns wood. A mod setting can remove the fuel requirement.

The definition is in [Buildings_Industry.xml](../../../../Modules/Industry/Furnaces/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
