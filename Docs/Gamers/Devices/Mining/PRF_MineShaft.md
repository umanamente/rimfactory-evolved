---
id: device/PRF_MineShaft
defName: PRF_MineShaft
category: Mining
family: mine-shaft
related: [PRF_StoneWorks, PRF_DeepQuarry_mkI]
requires: []
scene: scene/mine-shaft
language: en
---
# Mine shaft

## What it does

Lets a colonist mine stone chunks inside a mountain and sometimes find other resources.

## How to build

Open the **Production** menu. It requires **stonecutting** research.

Place it on natural or smoothed rock and leave its interaction cell accessible.

See the [device catalog](../README.md) for size, cost and power.

## Configuration

Add a bill for the desired stone. The mining work type and skill are used.

## Example

Add a granite bill until you have 20 chunks and place a stonecutting machine nearby.

## Operating states

| State | Meaning |
|---|---|
| Ready | A bill is waiting for a colonist |
| Working | A colonist is mining |
| Unavailable | No bill can be done or the entrance is blocked |

## Common problems

| Symptom | What to check |
|---|---|
| It cannot be placed | Choose a rock wall instead of open ground |
| Nobody works here | Check mining priority, bill and access |

## Related devices

- [Industrial automatic mason](../Industry/PRF_StoneWorks.md)
- [Auger drill](PRF_DeepQuarry_mkI.md)

## Technical details

It needs no power.

The definition is in [Buildings_Miners.xml](../../../../Modules/Mining/MineShaft/Data/Defs/ThingDefs_Buildings/Buildings_Miners.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
