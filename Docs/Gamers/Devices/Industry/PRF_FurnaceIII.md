---
id: device/PRF_FurnaceIII
defName: PRF_FurnaceIII
category: Industry
family: furnace
related: [PRF_FurnaceI, PRF_FurnaceII, PRF_Recycler]
requires: []
scene: scene/furnaces
language: en
---
# Advanced furnace

## What it does

Smelts and burns items with electricity alone. It also accepts recipes of the electric smelter and crematorium.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **complex machine applications** research.

The white cells are the input area, and the yellow cell is the output. It produces heat, so leave ventilation in a closed room.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Add bills for tainted clothes, weapons and slag. Feed them from a storage port with a matching filter.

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

## Related devices

- [Blast furnace](PRF_FurnaceI.md)
- [Industrial furnace](PRF_FurnaceII.md)
- [Smart recycler](PRF_Recycler.md)

## Technical details

Recipes added to the electric smelter by other mods are imported too.

The definition is in [Buildings_Industry.xml](../../../../Modules/Industry/Furnaces/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
