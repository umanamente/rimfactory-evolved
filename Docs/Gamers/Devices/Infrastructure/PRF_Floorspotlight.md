---
id: device/PRF_Floorspotlight
defName: PRF_Floorspotlight
category: Infrastructure
family: lamp
related: [PRF_IndustrialLamp, PRF_WallLight, PRF_SunWallLight]
requires: []
scene: scene/lighting
language: en
---
# Floor spotlight

## What it does

Lights the surrounding area from the floor.

## How to build

Open the **Furniture** menu. It requires **colored lights** and **electricity** research.

It works indoors and outdoors.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Connect power. You can change the light color after **Colored lights** research.

## Example

Place one lamp in a dark workshop and check the light level in the farthest work cell.

## Operating states

| State | Meaning |
|---|---|
| On | The area is lit |
| No power | The lamp is dark |

## Common problems

| Symptom | What to check |
|---|---|
| Distant cells stay dark | Add another lamp or remove walls that block the light |

## Related devices

- [Industrial lamp](PRF_IndustrialLamp.md)
- [Adv. wall lamp](PRF_WallLight.md)
- [Adv. sun wall lamp](PRF_SunWallLight.md)

## Technical details

The definition is in [Buildings_Misc.xml](../../../../Modules/Infrastructure/Lighting/Data/Defs/ThingDefs_Buildings/Buildings_Misc.xml). Developers can read about [rendering](../../../maintainers/Rendering/README.md).
