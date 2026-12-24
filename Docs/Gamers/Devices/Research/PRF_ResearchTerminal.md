---
id: device/PRF_ResearchTerminal
defName: PRF_ResearchTerminal
category: Research
family: research-terminal
related: [TableRoboticMachining, PRF_RecipeDatabase]
requires: []
scene: scene/research-terminal
language: en
---
# Factory research terminal

## What it does

Unlocks advanced factory research and speeds up a linked hi-tech research bench.

## How to build

Open the **Misc** menu. It requires **machine learning** and **multi-analyzer** research.

Place it near a hi-tech research bench. Lines during placement show the link.

See the [device catalog](../README.md) for size, cost and power.

## Configuration

Choose a project in the research window. The terminal links itself to a suitable bench.

## Example

Place the terminal beside a hi-tech bench that already has a multi-analyzer. Projects that require the terminal become available.

## Operating states

| State | Meaning |
|---|---|
| Linked | The bench receives the terminal's bonus |
| Not linked | No suitable bench is close enough |
| No power | The bonus and the terminal requirement are not met |

## Common problems

| Symptom | What to check |
|---|---|
| A project remains unavailable | Check power, the link, the multi-analyzer and earlier projects |
| Nobody uses it as a bench | Projects that need a hi-tech bench must be researched there |

## Related devices

- [Robotic machining table](../Production/TableRoboticMachining.md)
- [Portable recipe database](../Production/PRF_RecipeDatabase.md)

## Technical details

It can also serve as a simple research bench. A hi-tech bench can use up to two terminals.

The definition is in [Buildings_Common.xml](../../../../Modules/Infrastructure/ResearchTerminal/Data/Defs/ThingDefs_Buildings/Buildings_Common.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
