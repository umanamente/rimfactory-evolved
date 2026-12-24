---
id: device/PRF_MetalRefinery
defName: PRF_MetalRefinery
category: Industry
family: refinery
related: [PRF_FurnaceIII, PRF_BillTypeMiner_I, PRF_64k_Battery]
requires: []
scene: scene/refinery
language: en
---
# Metal refinery

## What it does

Turns common materials into plasteel. It uses a lot of electricity.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **metal refining** research.

The white cells are the input area, and the yellow cell is the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Send steel and the other ingredients of the bill to its input area. Limit the bill so it does not use steel needed elsewhere.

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

- [Advanced furnace](PRF_FurnaceIII.md)
- [Plasma drill](../Mining/PRF_BillTypeMiner_I.md)
- [64 kW·d battery](../Power/PRF_64k_Battery.md)

## Technical details

The definition is in [Buildings_Industry.xml](../../../../Modules/Industry/Refinery/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
