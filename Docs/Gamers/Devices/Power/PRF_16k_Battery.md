---
id: device/PRF_16k_Battery
defName: PRF_16k_Battery
category: Power
family: battery
related: [PRF_4k_Battery, PRF_64k_Battery, PRF_256k_Battery]
requires: []
scene: scene/battery
language: en
---
# 16 kW·d battery

## What it does

Stores more power than the smallest battery in two cells. Half of the charging energy is lost.

## How to build

Open the **Power** menu and choose the device from its group. It requires **paired power cells** research.

Install it under a roof, because rain can cause a short circuit.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

A battery has no settings. Connect it to the grid with a conduit. A switch between the grid and the battery keeps a separate reserve.

## Example

Connect solar panels and one battery. Leave a machine running at night and check that the charge lasts until morning.

## Operating states

| State | Meaning |
|---|---|
| Charging | The grid produces more power than it uses |
| Discharging | Machines use more power than the grid produces |
| Empty | The reserve is used up |

## Common problems

| Symptom | What to check |
|---|---|
| It does not charge | Check the connection and the power surplus |
| Charge disappears overnight | Consumption is higher than expected. Turn off unneeded machines or add generation |
| A short circuit drains the battery | Keep a separate reserve behind a switch. Add a roof |

## Related devices

- [4 kW·d battery](PRF_4k_Battery.md)
- [64 kW·d battery](PRF_64k_Battery.md)
- [256 kW·d battery](PRF_256k_Battery.md)

## Technical details

The lights on the case show the charge.

The definition is in [Buildings_Batteries.xml](../../../../Modules/Power/Batteries/Data/Defs/ThingDefs_Buildings/Buildings_Batteries.xml). Developers can read about [rendering](../../../maintainers/Rendering/README.md).
