---
id: device/PRF_Sprinkler_II
defName: PRF_Sprinkler_II
category: Agriculture
family: sprinkler
related: [PRF_Sprinkler_I, PRF_OldTypeCultivator_I, PRF_DroneCultivator_II]
requires: []
scene: scene/sprinkler
language: en
---
# Sprinkler Mk.II

## What it does

Waters plants twice as often as the first sprinkler, and each watering gives more growth.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **advanced automated agriculture** research.

Place it so that its circle covers the field.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

There are no settings. Several sprinklers can cover the same plants.

## Example

Place a sprinkler in the middle of a rice field. The watering starts at the centre and moves outward cell by cell, then starts again.

## Operating states

| State | Meaning |
|---|---|
| Watering | The next plant in the circle receives growth |
| No power or breakdown | Watering stops |

## Common problems

| Symptom | What to check |
|---|---|
| Some plants do not change | The round has not reached them yet. Wait or add another sprinkler |
| Nothing is harvested | A sprinkler does not harvest. Add a cultivator |

## Related devices

- [Sprinkler](PRF_Sprinkler_I.md)
- [Nano cultivator](Cultivators/PRF_OldTypeCultivator_I.md)
- [Drone cultivator Mk.II](Cultivators/PRF_DroneCultivator_II.md)

## Technical details

The definition is in [Buildings_Cultivators.xml](../../../../Modules/Agriculture/Cultivation/Data/Defs/ThingDefs_Buildings/Buildings_Cultivators.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
