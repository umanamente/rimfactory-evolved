---
id: device/PRF_Conveyor_Connector_To_Floor
defName: PRF_Conveyor_Connector_To_Floor
category: Logistics
family: tunnel
related: [PRF_Conveyor_Connector_To_UG, PRF_Conveyor_UG_I, PRF_Conveyor_Simple_I]
requires: []
scene: scene/tunnel
language: en
---
# Underground belt exit

## What it does

Brings items from a tunnel back to the surface.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic conveyor networks** research.

Place it after the last underground belt, with the arrow in the direction of travel. Turn on the **underground conveyor** overlay in the lower right corner to see tunnels across the map.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

**Connect tunnel** works from both ends of the route.

## Example

End a tunnel with this exit and place a surface belt in front. Without that belt, the exit puts items on the ground or into storage.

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
| The exit is marked as disconnected | It has no route from an entrance. A tunnel fed directly by an arm can work without one |
| The exit cannot be placed | Do not turn it toward the approaching belt |

## Related devices

- [Underground belt entrance](PRF_Conveyor_Connector_To_UG.md)
- [Underground belt](PRF_Conveyor_UG_I.md)
- [Conveyor belt](PRF_Conveyor_Simple_I.md)
- [How belts work](README.md)

## Technical details

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Conveyors/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
