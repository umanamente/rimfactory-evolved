---
id: device/PRF_Conveyor_Connector_To_UG
defName: PRF_Conveyor_Connector_To_UG
category: Logistics
family: tunnel
related: [PRF_Conveyor_Connector_To_Floor, PRF_Conveyor_UG_I, PRF_Conveyor_Simple_I]
requires: []
scene: scene/tunnel
language: en
---
# Underground belt entrance

## What it does

Takes items from a surface belt into a tunnel.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic conveyor networks** research.

Point the arrow in the direction of travel and place the first underground belt in front of it. Turn on the **underground conveyor** overlay in the lower right corner to see tunnels across the map.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

**Connect tunnel** plans the missing sections up to an exit you choose. It can also turn existing sections.

## Example

Lead a belt into the entrance, choose **Connect tunnel** and click an exit on the other side of a wall.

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
| The entrance is marked as disconnected | It has no route to an exit. Use **Connect tunnel** or check for a gap |
| Items stop before the entrance | Check its power and direction |

## Related devices

- [Underground belt exit](PRF_Conveyor_Connector_To_Floor.md)
- [Underground belt](PRF_Conveyor_UG_I.md)
- [Conveyor belt](PRF_Conveyor_Simple_I.md)
- [How belts work](README.md)

## Technical details

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Conveyors/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
