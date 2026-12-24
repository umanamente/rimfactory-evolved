---
id: device/TableRoboticMachining
defName: TableRoboticMachining
category: Production
family: machining-table
related: [PRF_PartAssembler, PRF_AutoCrafter, PRF_ResearchTerminal]
requires: []
scene: scene/robotics
language: en
---
# Robotic machining table

## What it does

Makes the arms, chips, drone modules and frames used to build other RimFactory devices. A colonist operates it.

## How to build

Open the **Production** menu. It requires **clockwork principle** and **electricity** research.

Leave its interaction cell accessible.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Add bills as you would at a machining table. Parts from simple to advanced become available with research.

## Example

Make a robotic arm and a small machine frame first. They appear in the cost of many early machines.

## Operating states

| State | Meaning |
|---|---|
| Ready | A bill is waiting for a colonist |
| Working | A colonist is making a part |
| Unavailable | The table has no power, or no bill can be done |

## Common problems

| Symptom | What to check |
|---|---|
| Nobody works here | Check the crafting work type, skill, bill and materials |
| An advanced part is missing | Finish the matching factory research |

## Related devices

- [Basic assembler](../Industry/PRF_PartAssembler.md)
- [S.A.L. assembler Mk.II](SAL/PRF_AutoCrafter.md)
- [Factory research terminal](../Research/PRF_ResearchTerminal.md)
- [How production machines work](README.md)

## Technical details

A S.A.L. machine can operate this table when its skill is sufficient.

The definition is in [Buildings_Common.xml](../../../../Modules/Production/RoboticMachining/Data/Defs/ThingDefs_Buildings/Buildings_Common.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
