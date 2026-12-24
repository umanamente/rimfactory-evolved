---
id: device/Building_RTCircuitBreaker_300k
defName: Building_RTCircuitBreaker_300k
category: Power
family: circuit-breaker
related: [Building_RTCircuitBreaker_30k, PRF_256k_Battery]
requires: [RT Fuse, ratys.rtfuse]
scene: scene/breaker
language: en
---
# Breaker 300k

## What it does

Protects a power grid from short circuits caused by large batteries. This model absorbs up to 300,000 Wd.

## How to build

Open the **Power** menu. It requires **circuit breakers (RT Fuse)** and **machine learning** research. The device appears only with RT Fuse.

Connect it to the same grid as the batteries.

See the [device catalog](../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Compare the total battery charge with the breaker's limit. Turn the breaker on again after it trips.

## Example

Place a breaker beside a battery bank and check its switch after a short circuit.

## Operating states

| State | Meaning |
|---|---|
| On | The grid is protected |
| Tripped | The breaker absorbed a discharge and turned itself off |

## Common problems

| Symptom | What to check |
|---|---|
| It no longer protects the grid | Turn it on after it trips |
| An explosion still happened | The stored charge exceeded the limit |

## Related devices

- [Breaker 30k](Building_RTCircuitBreaker_30k.md)
- [256 kW·d battery](PRF_256k_Battery.md)

## Technical details

RT Fuse controls the behavior of the breaker.

The definition is in [RT_Fuse.xml](../../../../Compatibility/Mods/RTFuse/Data/Patches/RT_Fuse.xml). Developers can read about [machine systems](../../../maintainers/GameSystems/Machines.md).
