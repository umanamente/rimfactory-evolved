---
id: device/PRF_DroneCultivator_III
defName: PRF_DroneCultivator_III
category: Agriculture
family: drone-cultivator
related: [PRF_DroneCultivator_I, PRF_DroneCultivator_II, PRF_DroneCultivator_II_sun, PRF_Sprinkler_I]
requires: []
scene: scene/cultivator-drone
language: en
---
# Drone cultivator Mk.III

## What it does

Tends large fields with five skilled drones that also haul the harvest. Its work area can be enlarged.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **advanced automated agriculture** research.

Create a growing zone or place hydroponics inside the marked area.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Choose the plant in the growing zone or hydroponics. The cultivator uses that choice. **Overclock** enlarges the work area for more power.

## Example

Plant rice around the cultivator and place a crate inside its area. Drones bring the harvest to the crate.

## Operating states

| State | Meaning |
|---|---|
| Working | Drones are in the field |
| Waiting | No plant needs work |
| No power | No drones are sent |

## Common problems

| Symptom | What to check |
|---|---|
| Drones do nothing | Check the area, chosen plant, season and light |
| A crop is not sown | Its required growing skill may be higher than that of the drones |
| The harvest stays on the ground | Place allowed storage inside the drones' area |

## Related devices

- [Drone cultivator](PRF_DroneCultivator_I.md)
- [Drone cultivator Mk.II](PRF_DroneCultivator_II.md)
- [Drone cultivator Mk.II (sun lamp)](PRF_DroneCultivator_II_sun.md)
- [Sprinkler](../PRF_Sprinkler_I.md)

## Technical details

The definition is in [Buildings_Cultivators.xml](../../../../../Modules/Agriculture/Cultivation/Data/Defs/ThingDefs_Buildings/Buildings_Cultivators.xml). Developers can read about [drones and wagons](../../../../maintainers/GameSystems/DronesAndWagons.md).
