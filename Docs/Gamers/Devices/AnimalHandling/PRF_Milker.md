---
id: device/PRF_Milker
defName: PRF_Milker
category: AnimalHandling
family: animal-station
related: [PRF_Shearer, PRF_GenericAnimalHarvester, PRF_GenericAnimalHarvester_II, PRF_SimplePuller_I]
requires: []
scene: scene/animal-milk
language: en
---
# Milker

## What it does

Milks colony animals that come to the station.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **animal stations I** research.

Place it inside a pen or on a path used by animals. Leave free cells around it.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Set the bait on the **Storage** tab. Hay is allowed by default. Food attracts animals to the station.

## Example

Place the station in a cow pen and keep hay in it. Collect milk with a transfer arm or haulers.

## Operating states

| State | Meaning |
|---|---|
| Waiting | No nearby animal is ready |
| Working | Products are being collected |
| Waiting to place | The output is full |
| No power | Collection stops |

## Common problems

| Symptom | What to check |
|---|---|
| Animals do not come | Allow food they can eat and keep it stocked |
| An animal gives nothing | Its milk or wool has not grown fully |
| Milk spoils | Move it to a cold room quickly |

## Related devices

- [Shearer](PRF_Shearer.md)
- [Animal Harvester T2](PRF_GenericAnimalHarvester.md)
- [Animal Harvester T3](PRF_GenericAnimalHarvester_II.md)
- [Transfer arm Mk.I](../Logistics/TransferArms/PRF_SimplePuller_I.md)

## Technical details

The definition is in [Buildings_AnimalStations.xml](../../../../Modules/Agriculture/AnimalHarvesters/Data/Defs/ThingDefs_Buildings/Buildings_AnimalStations.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
