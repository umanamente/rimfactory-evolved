---
id: device/PRF_SunWallLight
defName: PRF_SunWallLight
category: Infrastructure
family: lamp
related: [PRF_IndustrialLamp, PRF_WallLight, PRF_Floorspotlight]
requires: []
scene: scene/lighting
language: en
---
# Adv. sun wall lamp

## What it does

Provides enough light for crops from a wall. It turns off during the plants' night rest.

## How to build

Open the **Furniture** menu. It requires **colored lights** and **electricity** research.

Place it beside a wall and turn it toward the room.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Connect power. You can change the light color.

## Example

Place it over an indoor rice field and heat the room. The rice grows only while the lamp is lit.

## Operating states

| State | Meaning |
|---|---|
| On | The area is lit |
| Night rest | Plants do not grow at night, so the lamp is off |
| No power | The lamp is dark |

## Common problems

| Symptom | What to check |
|---|---|
| Distant cells stay dark | Add another lamp or remove walls that block the light |
| Plants do not grow | Check temperature, distance from the lamp and time of day |

## Related devices

- [Industrial lamp](PRF_IndustrialLamp.md)
- [Adv. wall lamp](PRF_WallLight.md)
- [Floor spotlight](PRF_Floorspotlight.md)

## Technical details

The definition is in [Buildings_Misc.xml](../../../../Modules/Infrastructure/Lighting/Data/Defs/ThingDefs_Buildings/Buildings_Misc.xml). Developers can read about [rendering](../../../maintainers/Rendering/README.md).
