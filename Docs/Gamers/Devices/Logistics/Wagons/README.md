# How construction wagons work

A construction wagon is storage that travels to a building site. It keeps materials close to builders and shortens hauling.

## Choose a wagon

| Wagon | Driving | Supply |
|---|---|---|
| [Construction wagon](RFE_WagonPlatform.md) | You choose each destination | Haulers |
| [Construction courier](RFE_WagonCourier.md) | Manual or automatic | Haulers and linked storage |
| [Construction caravan](RFE_WagonCaravan.md) | Manual or automatic | Haulers and linked storage |

Wagons use chemfuel. Each additional wagon on the map costs more than the previous one. Upgrade prices do not rise this way.

## Load materials

Open **Supplies**. **Auto-fill free slots** watches blueprints and frames inside the delivery radius and orders the missing materials. You can also pin a material and set its amount. A pinned material stays on board even when no project needs it.

## Automatic trips

Couriers and caravans can choose a destination by themselves. The dispatcher compares material demand, saved hauling and travel time. A manual move or a wagon group turns automatic dispatch off.

The wagon waits when a colonist or drone still uses its cargo. All drones return before departure.

## Wireless delivery

1. Open **Links** and connect a powered digital or [archival](../../Storage/PRF_ColdStorageUnit_I.md) storage unit.
2. Set source priority if you use several units.
3. Set a reserve that must stay in storage.
4. Turn on **Wireless delivery**.

An archival storage unit only supplies. A wagon with a two-way gateway returns extra cargo to digital storage, never to an archive.

## Upgrades

Open **Upgrades** and queue a module. Keep the wagon parked. Haulers bring components to a [service order](RFE_WagonService.md), and a builder installs the module.

| Module | Effect |
|---|---|
| Cargo bed | More cargo slots |
| Engine | Faster driving |
| Hydraulic jacks | Faster parking and departure |
| Fuel system | Longer trips on the same fuel |
| Terrain tyres | Less slowdown on rough ground, for the manual wagon |
| Receiver | Shorter interval between wireless transfers |
| Controller | More linked storage units |
| Steering | Tighter turns |
| Road cutter | Clears wild trees on the way |
| Two-way gateway | Returns extra cargo to linked digital storage |
| Drone bay | Construction drones on board |
| Network refueling | Chemfuel from linked storage |

The available modules and their maximum levels depend on the chassis. Every module improves independently.
