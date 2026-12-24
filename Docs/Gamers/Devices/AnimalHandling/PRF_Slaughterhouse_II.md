---
id: device/PRF_Slaughterhouse_II
defName: PRF_Slaughterhouse_II
category: AnimalHandling
family: slaughterhouse
related: [PRF_Slaughterhouse, PRF_MeatGrinder, PRF_GenericAnimalHarvester]
requires: []
scene: scene/slaughterhouse
language: en
---
# Armored slaughterhouse T2

## What it does

Slaughters surplus animals and puts the carcasses on an output cell. Its armored chamber contains explosions and toxic clouds.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **animal stations III** research.

Place it in a pen where animals pass by.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Open **Slaughter** and choose whose rules the machine follows:

- **This machine's own rules** set how many animals of each kind, sex and age to keep. Bonded, pregnant and trained animals have separate options. This is the default.
- **Colony auto-slaughter rules** are the limits from the **Animals** tab of the game. The machine shows them for viewing only, and **Edit colony rules** opens the window where you can change them. These rules do not protect trained animals.

Both tables show how many animals you have now. A number above its limit is orange. **Overclock** changes speed and range.

Check these limits before you turn on the power.

## Example

Keep two adult male and ten adult female sheep. Choose a belt as the output and lead it to a meat grinder.

## Operating states

| State | Meaning |
|---|---|
| Waiting | The herd is within its limits or no animal is in range |
| Working | A surplus animal is being slaughtered |
| Waiting to place | The output is full |
| No power or breakdown | Slaughter stops |

## Common problems

| Symptom | What to check |
|---|---|
| Too many animals remain | Check limits, protected groups and range |
| An important animal was killed | Raise the limit and protect bonded and trained animals before restarting |
| The settings show a warning | An animal from another mod has an unknown death effect. The armor may not contain it |

## Related devices

- [Advanced slaughterhouse](PRF_Slaughterhouse.md)
- [Meat grinder](../Food/PRF_MeatGrinder.md)
- [Animal Harvester T2](PRF_GenericAnimalHarvester.md)

## Technical details

The definition is in [Buildings_AnimalStations.xml](../../../../Modules/Agriculture/Slaughterhouses/Data/Defs/ThingDefs_Buildings/Buildings_AnimalStations.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
