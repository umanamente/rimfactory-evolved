---
id: device/PRF_IndustrialLamp
defName: PRF_IndustrialLamp
category: Infrastructure
family: lamp
related: [PRF_WallLight, PRF_Floorspotlight, PRF_SunWallLight]
requires: []
scene: scene/lighting
language: en
---
# Industrial lamp

## What it does

Lights a very large area. Use it in factory halls and yards.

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

- [Adv. wall lamp](PRF_WallLight.md)
- [Floor spotlight](PRF_Floorspotlight.md)
- [Adv. sun wall lamp](PRF_SunWallLight.md)

## Technical details

The definition is in [Buildings_Misc.xml](../../../../Modules/Infrastructure/Lighting/Data/Defs/ThingDefs_Buildings/Buildings_Misc.xml). Developers can read about [rendering](../../../maintainers/Rendering/README.md).
