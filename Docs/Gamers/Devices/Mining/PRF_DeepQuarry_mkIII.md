---
id: device/PRF_DeepQuarry_mkIII
defName: PRF_DeepQuarry_mkIII
category: Mining
family: quarry
related: [PRF_DeepQuarry_mkI, PRF_DeepQuarry_mkII, PRF_BillTypeMiner_I, PRF_SimplePuller_I]
requires: []
scene: scene/drill
language: en
---
# Pulse drill Mk.II

## What it does

Digs out valuable resources without stone chunks. It does not attract insects.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **deep core quarries** research.

It works anywhere and does not need an ore deposit.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

The drill has no bills because its output is random. Use **Output** to choose the output cell.

## Example

Send the output straight to digital storage.

## Operating states

| State | Meaning |
|---|---|
| Drilling | Progress toward the next batch is shown |
| Waiting to place | The output has no free space |
| No power, fuel or breakdown | Drilling stops |

## Common problems

| Symptom | What to check |
|---|---|
| Items lie beside the output | When the output is occupied, a batch may land nearby. Clear the area or use a belt |
| The desired ore is rare | Results are random. Use a plasma drill to choose the ore |

## Related devices

- [Auger drill](PRF_DeepQuarry_mkI.md)
- [Pulse drill Mk.I](PRF_DeepQuarry_mkII.md)
- [Plasma drill](PRF_BillTypeMiner_I.md)
- [Transfer arm Mk.I](../Logistics/TransferArms/PRF_SimplePuller_I.md)

## Technical details

Resources added by other mods can appear among the finds.

The definition is in [Buildings_Miners.xml](../../../../Modules/Mining/DeepQuarry/Data/Defs/ThingDefs_Buildings/Buildings_Miners.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
