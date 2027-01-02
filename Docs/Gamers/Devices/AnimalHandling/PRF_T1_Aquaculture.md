---
id: device/PRF_T1_Aquaculture
defName: PRF_T1_Aquaculture
category: AnimalHandling
family: fish-farm
related: [PRF_T2_Aquaculture, PRF_SelfCookerII]
requires: [FishIndustry (Continued), Fishing Nets, [RF] Fishing, Thanks For All The Fish, Vanilla Fishing Expanded, Odyssey]
scene: scene/aquaculture
language: en
---
# Freshwater fish farm

## What it does

Produces freshwater fish from bills without water nearby or a colonist.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **animal stations II** research. The device appears only with one of these: FishIndustry (Continued), Fishing Nets, [RF] Fishing, Thanks For All The Fish, Vanilla Fishing Expanded, Odyssey.

It occupies a large square. Leave space for the output.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Add fish bills and choose the output cell with **Output**. Available fish depend on installed mods.

## Example

Add a bill with **Do until you have X** and send fish to a freezer.

## Operating states

| State | Meaning |
|---|---|
| Ready | The machine looks for a bill and ingredients |
| Working | Ingredients are inside and progress is shown |
| Waiting to place | The output is blocked. Finished products stay in the machine |
| No power or breakdown | Work stops and progress is kept |

## Common problems

| Symptom | What to check |
|---|---|
| Not enough ingredients | Check the white input cells, bill filter, forbidden items and reservations |
| Output is blocked | Free the yellow output cell or choose another destination |
| No bills are available | Check the fish mod and research |

## Related devices

- [Saltwater fish farm](PRF_T2_Aquaculture.md)
- [Modern auto-cooker](../Food/PRF_SelfCookerII.md)

## Technical details

The definition is in [00_OnlyIfFish.xml](../../../../Modules/Agriculture/Aquaculture/Data/Patches/00_OnlyIfFish.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
