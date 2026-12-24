---
id: device/PRF_DroneCultivator_I
defName: PRF_DroneCultivator_I
category: Agriculture
family: drone-cultivator
related: [PRF_DroneCultivator_II, PRF_DroneCultivator_II_sun, PRF_DroneCultivator_III, PRF_GrowzonePuller_I]
requires: []
scene: scene/cultivator-drone
language: en
---
# Drone cultivator

## What it does

Sows and harvests nearby fields with one drone. It leaves the harvest on the ground and rests at night.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **automated agriculture** research.

Create a growing zone or place hydroponics inside the marked area.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Choose the plant in the growing zone or hydroponics. The cultivator uses that choice.

## Example

Create a rice zone around the cultivator and place a growzone puller at its edge to collect the harvest.

## Operating states

| State | Meaning |
|---|---|
| Working | Drones are in the field |
| Waiting | No plant needs work |
| Resting | The drone returns for the night |
| No power | No drones are sent |

## Common problems

| Symptom | What to check |
|---|---|
| Drones do nothing | Check the area, chosen plant, season and light |
| A crop is not sown | Its required growing skill may be higher than that of the drones |
| The harvest stays on the ground | This model does not haul. Use a puller or colonists |

## Related devices

- [Drone cultivator Mk.II](PRF_DroneCultivator_II.md)
- [Drone cultivator Mk.II (sun lamp)](PRF_DroneCultivator_II_sun.md)
- [Drone cultivator Mk.III](PRF_DroneCultivator_III.md)
- [Growzone puller](../../Logistics/TransferArms/PRF_GrowzonePuller_I.md)

## Technical details

The definition is in [Buildings_Cultivators.xml](../../../../../Modules/Agriculture/Cultivation/Data/Defs/ThingDefs_Buildings/Buildings_Cultivators.xml). Developers can read about [drones and wagons](../../../../maintainers/GameSystems/DronesAndWagons.md).
