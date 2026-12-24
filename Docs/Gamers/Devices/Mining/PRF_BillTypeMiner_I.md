---
id: device/PRF_BillTypeMiner_I
defName: PRF_BillTypeMiner_I
category: Mining
family: quarry
related: [PRF_DeepQuarry_mkIII, PRF_MetalRefinery, PRF_SALAutoMinerI]
requires: []
scene: scene/drill
language: en
---
# Plasma drill

## What it does

Mines the ore you choose. Each batch may also contain a bonus item. It does not attract insects.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **deep core quarries** research.

It works anywhere and does not need an ore deposit. Its power use is high.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Add a bill for the ore you need. Choose the output cell with **Output** and trade power for speed on **Overclock**. Turn on **Haul chunks** if you mine stone chunks and want colonists to carry them to storage. It is off by default.

## Example

Add a steel bill with **Do until you have X** and a uranium bill below it. Uranium is mined after the steel target is reached.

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
| Output is blocked | Free the yellow output cell or choose another destination |
| An ore is missing | Some ores are excluded by default. See the [mod settings](../../ModSettings.md) |

## Related devices

- [Pulse drill Mk.II](PRF_DeepQuarry_mkIII.md)
- [Metal refinery](../Industry/PRF_MetalRefinery.md)
- [S.A.L. automated miner](../Production/SAL/PRF_SALAutoMinerI.md)

## Technical details

Ores added by other mods receive bills automatically when their definitions are suitable.

The definition is in [Buildings_Miners.xml](../../../../Modules/Mining/Shared/Data/Defs/ThingDefs_Buildings/Buildings_Miners.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
