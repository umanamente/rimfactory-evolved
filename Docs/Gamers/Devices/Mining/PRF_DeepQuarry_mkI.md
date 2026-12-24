---
id: device/PRF_DeepQuarry_mkI
defName: PRF_DeepQuarry_mkI
category: Mining
family: quarry
related: [PRF_DeepQuarry_mkII, PRF_DeepQuarry_mkIII, PRF_BillTypeMiner_I, PRF_SimplePuller_I]
requires: []
scene: scene/drill
language: en
---
# Auger drill

## What it does

Digs out stone and raw materials at random. It burns wood and needs no electricity.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **automatic quarries** research.

Leave space around the output for stone chunks. Drilling can attract insects. Keep defenses ready. This risk can be disabled in the [mod settings](../../ModSettings.md).

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

The drill has no bills because its output is random. Use **Output** to choose the output cell. Turn on **Haul chunks** to mark every new chunk for hauling, so colonists carry it to storage that accepts chunks. It is off by default.

## Example

Place the drill near a stonecutting line. Lead chunks to a mason and other finds to storage.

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
| An infestation appeared | This drill attracts insects. Pulse drill Mk.II and the plasma drill do not |

## Related devices

- [Pulse drill Mk.I](PRF_DeepQuarry_mkII.md)
- [Pulse drill Mk.II](PRF_DeepQuarry_mkIII.md)
- [Plasma drill](PRF_BillTypeMiner_I.md)
- [Transfer arm Mk.I](../Logistics/TransferArms/PRF_SimplePuller_I.md)

## Technical details

Resources added by other mods can appear among the finds.

The definition is in [Buildings_Miners.xml](../../../../Modules/Mining/DeepQuarry/Data/Defs/ThingDefs_Buildings/Buildings_Miners.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
