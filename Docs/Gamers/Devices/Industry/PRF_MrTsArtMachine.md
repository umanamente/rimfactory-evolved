---
id: device/PRF_MrTsArtMachine
defName: PRF_MrTsArtMachine
category: Industry
family: art-machine
related: [PRF_TheArtMaster, PRF_StoneWorks, PRF_IOPort_II]
requires: []
scene: scene/art-printer
language: en
---
# Thornsworth's art machine

## What it does

Makes sculptures with artistic skill 14. It needs no sculpting bench. A large masterwork sculpture may become a unique legendary piece.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **complex machine applications** research.

The white cells are the input area, and the yellow cell is the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

1. Add bills on the **Bills** tab and arrange their order.
2. Put ingredients in the white input area, or place an [advanced I/O port](../Storage/Ports/PRF_IOPort_II.md) there.
3. Choose the yellow output cell with **Output**.
4. Turn on **Allow using forbidden** if a hopper or port supplies forbidden items.

Copy settings to similar machines, or add them to a **Bill group**.

## Example

Supply stone blocks and add a bill for large sculptures. Open **Collection** to see the unique pieces.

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

- [S.A.L. art machine Mk.II](../Production/SAL/PRF_TheArtMaster.md)
- [Industrial automatic mason](PRF_StoneWorks.md)
- [Advanced I/O port](../Storage/Ports/PRF_IOPort_II.md)

## Technical details

Uses recipes of the art bench, including those added by other mods.

The definition is in [Buildings_Industry.xml](../../../../Modules/Industry/ArtPrinter/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
