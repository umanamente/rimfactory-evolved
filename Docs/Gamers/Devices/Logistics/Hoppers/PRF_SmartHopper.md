---
id: device/PRF_SmartHopper
defName: PRF_SmartHopper
category: Logistics
family: hopper
related: [PRF_SimplePuller_I, PRF_TypeOneAssembler_I, PRF_ItemSlide]
requires: []
scene: scene/hopper
language: en
---
# Smart hopper

## What it does

Collects allowed items around itself onto one cell. Assemblers and transfer arms can then take them from there. A nutrient paste dispenser next to the hopper uses the food on it.

## How to build

Open the **Industrial** menu. It requires **advanced sorting systems** research.

The white cells show the pickup area.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

Set allowed items on the **Storage** tab. On **Pickup**, choose whether the hopper takes items from the ground, stockpiles, storage buildings or belts. You can also allow forbidden items.

Set a minimum and maximum amount if needed. **Overclock** increases the radius for more power.

## Example

Place the hopper next to an assembler. Allow only steel and set the maximum to 50. The hopper keeps a small supply without moving the whole stockpile.

## Operating states

| State | Meaning |
|---|---|
| Collecting | An allowed item is being pulled to the hopper |
| Stocked | The set amount is ready |
| Waiting | No suitable item is in range |
| No power | Collection stops and stored items remain |

## Common problems

| Symptom | What to check |
|---|---|
| Colonists do not take the item | The hopper forbids its stock while it meets the set limits |
| An assembler ignores the stock | Turn on **Allow using forbidden** on that assembler |
| Nothing is collected | Check the pickup sources, item filter and radius |

## Related devices

- [Transfer arm Mk.I](../TransferArms/PRF_SimplePuller_I.md)
- [Assembler](../../Production/Assemblers/PRF_TypeOneAssembler_I.md)
- [Item chute](../../Storage/PRF_ItemSlide.md)

## Technical details

Only one kind of item can lie on the hopper at a time.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Hoppers/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
