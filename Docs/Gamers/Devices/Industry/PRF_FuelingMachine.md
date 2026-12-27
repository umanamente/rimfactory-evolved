---
id: device/PRF_FuelingMachine
defName: PRF_FuelingMachine
category: Industry
family: fueling
related: [PRF_FurnaceII, PRF_Conveyor_Simple_I, PRF_SimplePuller_I]
requires: []
scene: scene/fueler
language: en
---
# Fueling dispenser

## What it does

Refuels one generator, furnace, mortar or another building that uses fuel.

## How to build

Open the **Industrial** menu. It requires **basic conveyor networks** research.

Turn it so that the yellow cell lies on the building. It takes fuel from the cells around itself.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

There are no bills. The dispenser fills the building up to its target fuel level. Change this level on the building being refueled.

## Example

Place the yellow cell on a wood-fired generator and bring logs with a belt.

## Operating states

| State | Meaning |
|---|---|
| Ready | The target has enough fuel |
| Refueling | Fuel moves from the input cells to the building |
| No fuel | No suitable fuel lies nearby |
| No power | Refueling stops |

## Common problems

| Symptom | What to check |
|---|---|
| The building is not refueled | Check the yellow cell, fuel type and target fuel level |
| Fuel is ignored | Check whether it is forbidden or reserved |

## Related devices

- [Industrial furnace](PRF_FurnaceII.md)
- [Conveyor belt](../Logistics/Conveyors/PRF_Conveyor_Simple_I.md)
- [Transfer arm Mk.I](../Logistics/TransferArms/PRF_SimplePuller_I.md)

## Technical details

It also supports some fuel systems added by other mods, and [turrets of Combat Extended](../../Compatibility.md#combat-extended).

The definition is in [Buildings_Logistics.xml](../../../../Modules/Industry/Fueling/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
