# Compatibility

RimFactory Evolved runs on RimWorld 1.7. It does not replace a complete compatibility test of your own mod list.

## Mods that cannot run together

Project RimFactory Revived and Project RimFactory Lite contain the same devices. Disable both. See [how to switch](Migration.md).

## Devices added for other mods

| Installed mod | Devices |
|---|---|
| Dubs Rimatomics | [mini RimAtomic station](Devices/Drones/PRF_MiniHelperAtomic.md) |
| Vanilla Fishing Expanded | [mini fishing station](Devices/Drones/PRF_MiniHelperFishing.md) |
| A supported fishing mod or Odyssey | [freshwater fish farm](Devices/AnimalHandling/PRF_T1_Aquaculture.md) and [saltwater fish farm](Devices/AnimalHandling/PRF_T2_Aquaculture.md) |
| RT Fuse | [breaker 30k](Devices/Power/Building_RTCircuitBreaker_30k.md) and [breaker 300k](Devices/Power/Building_RTCircuitBreaker_300k.md) |

The catalog lists the exact mod for each device.

## Recipes and materials from other mods

Many machines import recipes from ordinary workbenches. Recipes that another mod adds to those benches usually appear without a patch. [Assemblers](Devices/Production/Assemblers/PRF_TypeOneAssembler_I.md) can learn recipes through a [portable recipe database](Devices/Production/PRF_RecipeDatabase.md).

The mod also contains adjustments for selected stone, seed, cooking and brewing mods. They load only when the other mod is active.

With Simple Utilities: Fridge or RimFridge, the fridge mod cools the [refrigerated digital storage unit](Devices/Storage/PRFCoolDSU.md) and the [fridge I/O port](Devices/Storage/Ports/PRF_IOPort_IFridge.md). Without them, both devices cool by themselves.

With Vanilla Nutrient Paste Expanded, the paste grinder takes food from a [smart hopper](Devices/Logistics/Hoppers/PRF_SmartHopper.md) and from an [I/O port](Devices/Storage/Ports/PRF_IOPort_I.md) in output mode. The [fridge I/O port](Devices/Storage/Ports/PRF_IOPort_IFridge.md) works too. Put them next to the grinder. An advanced I/O port does not feed it.

With Dubs Mint Menus or Nice Bill Tab, the bill lists of [assemblers](Devices/Production/Assemblers/PRF_TypeTwoAssembler_I.md) show the recipes that each machine has learned.

## Combat Extended

The mod works with Combat Extended for RimWorld 1.7.

- The [fueling dispenser](Devices/Industry/PRF_FuelingMachine.md) loads turrets, mortars and automatic loaders. It takes the ammunition that is selected on the turret, and unloads the old rounds if you select another kind. A mortar can be loaded while a colonist mans it.
- [S.A.L.](Devices/Production/SAL/PRF_AutoCrafter.md) works at the ammunition bench. [Assemblers](Devices/Production/Assemblers/PRF_TypeOneAssembler_I.md) can learn its recipes through a [portable recipe database](Devices/Production/PRF_RecipeDatabase.md).
- Drones that haul also reload turrets.
- Colonists take the ammunition of their loadout from a [digital storage unit](Devices/Storage/PRF_DigitalStorageUnit_I.md).
- The [recycler](Devices/Industry/PRF_Recycler.md) does not take ammunition.

## Add-ons for Revived

Many add-ons name Revived as a requirement. Evolved can satisfy that requirement when Revived is disabled. The add-on may still depend on something that changed.

1. Start the game with Evolved and without the add-on.
2. Enable the add-on and sort the mod list.
3. Restart and test with a copy of your save.

For Project RimFactory - Materials, load Evolved first.

## Report a problem

First repeat it with only Harmony, RimFactory Evolved and the other mod. Write down the versions, the load order and the steps. Include the first red error from the log.
