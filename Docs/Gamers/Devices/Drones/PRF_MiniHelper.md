---
id: device/PRF_MiniHelper
defName: PRF_MiniHelper
category: Drones
family: drone-station
related: [PRF_MiniDroneColumn, PRF_DroneCultivator_III, PRF_ItemSlide]
requires: []
scene: scene/drone-station
language: en
---
# Workshop drone station

## What it does

Sends drones to haul, clean, flick switches and fight fires in a workshop.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **improved drone engines** research.

Place it near the work and keep a route open for its drones.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Turn jobs on or off on the production tab. Choose **Select area** to limit where drones may go. The **Drones** window can recall drones from one or several stations.

**Overclock** changes the work area.

## Example

Limit the drone zone to one workshop and allow only hauling and cleaning.

## Operating states

| State | Meaning |
|---|---|
| Ready | Drones wait in the station |
| Working | Drones are outside |
| Recalled | Drones return and are not sent again |
| No drone modules | Deliver a drone module to replace a lost drone |
| No power | No drones are sent |

## Common problems

| Symptom | What to check |
|---|---|
| Drones do not leave | Check the area, allowed jobs, modules and whether they are recalled |
| Drones ignore a task | The task lies outside the work area or another worker reserved it |
| Drones wander too far | Choose a smaller area with **Select area** |

## Related devices

- [Drone column](PRF_MiniDroneColumn.md)
- [Drone cultivator Mk.III](../Agriculture/Cultivators/PRF_DroneCultivator_III.md)
- [Item chute](../Storage/PRF_ItemSlide.md)
- [How drone stations work](README.md)

## Technical details

The station stores drone modules as its supply. Drone skill improves with factory research.

The definition is in [Buildings_Drones.xml](../../../../Modules/Drones/Data/Defs/ThingDefs_Buildings/Buildings_Drones.xml). Developers can read about [drones and wagons](../../../maintainers/GameSystems/DronesAndWagons.md).
