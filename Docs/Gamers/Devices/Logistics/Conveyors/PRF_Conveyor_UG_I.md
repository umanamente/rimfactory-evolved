---
id: device/PRF_Conveyor_UG_I
defName: PRF_Conveyor_UG_I
category: Logistics
family: tunnel
related: [PRF_Conveyor_Connector_To_UG, PRF_Conveyor_Connector_To_Floor, PRF_Conveyor_Splitter_UG]
requires: []
scene: scene/tunnel
language: en
---
# Underground belt

## What it does

Carries items under walls, machines and other belts without connecting to them.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic conveyor networks** research.

Lay the sections in the direction of travel. Turn on the **underground conveyor** overlay in the lower right corner to see tunnels across the map.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Use **Connect tunnel** on an entrance or exit to plan the missing sections.

## Example

Place an entrance on one side of a corridor and an exit on the other. Join them with underground belts. Items pass below the corridor while colonists walk above.

## Operating states

| State | Meaning |
|---|---|
| Empty | The belt is ready for an item |
| Moving | A stack is travelling to the next cell |
| Waiting | The next cell cannot accept the stack. It stays on the belt |
| No power | Movement stops and the stack stays in place |

## Common problems

| Symptom | What to check |
|---|---|
| Items never surface | Add an underground belt exit or take the items with a transfer arm |
| A surface belt does not feed the tunnel | Place an underground belt entrance between them |
| A belt has no power | Connect it to the grid. Surface belts carry power along the line |

## Related devices

- [Underground belt entrance](PRF_Conveyor_Connector_To_UG.md)
- [Underground belt exit](PRF_Conveyor_Connector_To_Floor.md)
- [Underground turntable](PRF_Conveyor_Splitter_UG.md)
- [How belts work](README.md)

## Technical details

A transfer arm can place items straight onto an underground belt, so an entrance is needed only for surface belts.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Conveyors/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
