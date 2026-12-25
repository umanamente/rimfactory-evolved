# How construction wagons work

A construction wagon is storage that travels to a building site. It keeps materials close to builders and shortens hauling.

## Choose a wagon

| Wagon | Driving | Supply |
|---|---|---|
| [Construction wagon](RFE_WagonPlatform.md) | You choose each destination | Haulers |
| [Construction courier](RFE_WagonCourier.md) | Manual or automatic | Haulers and linked storage |
| [Construction caravan](RFE_WagonCaravan.md) | Manual or automatic | Haulers and linked storage |

The basic wagon runs on chemfuel. Couriers and caravans also have a battery. Each additional wagon on the map costs more than the previous one. Upgrade prices do not rise this way.

## The wagon window

Select a wagon and choose **Wagon window**. The strip of pictures at the top switches between all wagons on the map, so you do not have to look for them. The first tile, **Fleet**, shows them in one table and turns automatic dispatch on or off for all of them.

Below the strip is the chosen wagon. **Upgrades** shows its modules, and **Settings** shows its supplies, storages, power, trips and drones. Click a card to open it on the right. The bar at the bottom holds the queue of upgrades. Drag the turntable to turn the wagon.

Every wagon has a name and a number. Click the pencil next to the name to change it.

## Battery

Couriers and caravans have a built-in battery. It needs no upgrade and holds as much energy as a full tank of chemfuel.

Park the wagon within six cells of a power conduit. It connects by itself, like any other device, and draws up to 2000 W until the battery is full. An empty battery takes half a day and 1000 Wd.

The battery also charges on the move, with the same power, wherever the route passes within six cells of a conduit. Conduits along the usual roads give a wagon power for the whole trip.

The **Power link** upgrade charges the battery from the power grid of linked storages, at any distance. Under **Storages**, open a storage and choose whether it gives materials, power or both. A conduit near the wagon comes first. Then the wagon asks the storages from top to bottom.

Trips, wireless deliveries and drones use the battery first. Chemfuel is the reserve for places without power. When the batteries of the colony fall to 20%, the wagon takes only power that nothing else needs.

The inspect panel shows the charge. **Power** in the settings of the wagon also names the source that charges it now.

## Load materials

Open **Supplies**. **Auto-fill free slots** watches blueprints and frames inside the delivery radius and orders the missing materials. Choose **Add a material** to keep a material always on board, and set when to refill it and up to which amount. It stays on board even when no project needs it.

## Automatic trips

Couriers and caravans can choose a destination by themselves. The dispatcher compares material demand, saved hauling and travel time. A manual move or a wagon group turns automatic dispatch off.

The wagon waits when a colonist or drone still uses its cargo. All drones return before departure.

## Wireless delivery

1. Open **Storages** and link a powered digital or [archival](../../Storage/PRF_ColdStorageUnit_I.md) storage unit.
2. If you link several units, put them in order. The wagon asks them from top to bottom.
3. Set **Leave in storage** to keep a reserve there.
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
| Power link | Battery power from the grid of linked storage |

The available modules and their maximum levels depend on the chassis. Every module improves independently.
