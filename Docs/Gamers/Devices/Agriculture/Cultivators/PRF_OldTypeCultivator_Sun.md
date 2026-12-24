---
id: device/PRF_OldTypeCultivator_Sun
defName: PRF_OldTypeCultivator_Sun
category: Agriculture
family: nano-cultivator
related: [PRF_OldTypeCultivator_I, PRF_OldTypeCultivator_Xl, PRF_Sprinkler_II, PRF_Conveyor_Simple_I]
requires: []
scene: scene/cultivator-nano
language: en
---
# Nano cultivator (sun lamp)

## What it does

Sows and harvests without drones. Its built-in sun lamp allows indoor farming.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **advanced automated agriculture** research.

The marked cells show its work area. A command creates a growing zone that fits the area.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Choose the plant in the growing zone or hydroponics and choose the output cell with **Output**. You can choose the lamp color.

## Example

Create a corn field with the cultivator's command and choose a belt as the output. The belt carries corn to storage.

## Operating states

| State | Meaning |
|---|---|
| Working | The machine checks cells one after another |
| Waiting to place | The output is full |
| No power | Field work stops |

## Common problems

| Symptom | What to check |
|---|---|
| Wild plants disappear | Foreign plants in the work area are removed |
| Nothing is sown | Check the zone, chosen plant, light and temperature. A seed mod may require seeds |
| The harvest stops | Free the output cell |

## Related devices

- [Nano cultivator](PRF_OldTypeCultivator_I.md)
- [Nano cultivator Mk.II](PRF_OldTypeCultivator_Xl.md)
- [Sprinkler Mk.II](../PRF_Sprinkler_II.md)
- [Conveyor belt](../../Logistics/Conveyors/PRF_Conveyor_Simple_I.md)

## Technical details

The definition is in [Buildings_Cultivators.xml](../../../../../Modules/Agriculture/Cultivation/Data/Defs/ThingDefs_Buildings/Buildings_Cultivators.xml). Developers can read about [machine systems](../../../../maintainers/GameSystems/Machines.md).
