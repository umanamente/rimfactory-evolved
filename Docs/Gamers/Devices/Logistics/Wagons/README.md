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

Select a wagon and choose **Wagon window**, or click the concrete mixer in the bottom bar. The number beside the mixer is the number of your wagons on the map. The button appears with the first wagon. You can give it a key in the keyboard settings of the game.

The strip of pictures at the top switches between the wagons. **All wagons** shows them in one list and on a small map of the colony.

Below the strip is the chosen wagon. The **Upgrades** tab shows its modules. The numbered cells on a card are its levels, and the line below the cards counts the levels that are installed, queued and left. The **Settings** tab shows supplies, storages, trips and drones. Drag the turntable to turn the wagon.

Every wagon has a name and a number. Click the pencil next to the name to change it.

## Battery

Couriers and caravans have a built-in battery. It needs no upgrade and holds 1000 Wd, as much energy as a full tank of chemfuel. The **Battery** upgrade makes it bigger, and it can charge from conduits further away:

| Battery | Capacity | Reach |
|---|---|---|
| Built in | 1000 Wd | 6 cells |
| Level 1 | 1500 Wd | 8 cells |
| Level 2 | 2250 Wd | 10 cells |
| Level 3 | 3000 Wd | 12 cells |

Park the wagon within reach of a power conduit, at first six cells. It connects by itself, like any other device, and draws up to 10,000 W until the battery is full. An empty battery takes 1000 Wd and is full in about 2.5 hours of game time. Light on the conduit shows which one feeds the wagon. A parked wagon shows it for three seconds when it begins to charge, and as long as it is selected. If the nearest conduit is up to six cells too far away, the light stops where the reach ends, and red dashes show the missing part. The wagon does not charge then.

The battery also charges on the move, with the same power, wherever a conduit is within reach of the route. Conduits along the usual roads give a wagon power for the whole trip.

A wagon pays for its trip while it drives, so it can leave with less energy than the whole way needs. Before it leaves, it compares its charge with the route:

- If the charge lasts until the next conduit, it takes the shortest route.
- If it does not, the wagon follows the conduits, as long as that way costs at most twice as much as the shortest one.
- If that is not enough either, it stops beside the last conduit before the gap, charges, and drives on by itself.

Only conduits with power count. If the power fails during the trip, the wagon waits beside the conduit until it comes back.

The **Power link** upgrade charges the battery from the power grid of linked storages, at any distance. Under **Storages**, open a storage and choose whether it gives materials, power or both. A conduit near the wagon comes first. Then the wagon asks the storages from top to bottom.

Trips, wireless deliveries and drones use the battery first. Chemfuel is the reserve for places without power. When the batteries of the colony fall to 20%, the wagon takes only power that nothing else needs.

A parked wagon keeps the last 20% of its battery for driving. Deliveries and drones wait until the charge is higher. If a wagon has too little energy to leave, it keeps the order, charges, and leaves when it has enough. Its window says what it waits for.

The inspect panel shows the charge. The wagon window also names the source that charges it now.

## Load materials

Open **Materials** on the **Settings** tab. **Also bring what nearby sites need** watches blueprints and frames inside the delivery radius and orders the missing materials. Choose **Add a material** to keep a material always on board, and set when to refill it and up to which amount. It stays on board even when no project needs it.

## Automatic trips

Couriers and caravans can choose a destination by themselves. The dispatcher compares material demand, saved hauling and travel time. A manual move or a wagon group turns automatic dispatch off.

The wagon waits when a colonist or drone still uses its cargo. All drones return before departure.

## Wireless delivery

1. Open **Storages** and link a powered digital or [archival](../../Storage/PRF_ColdStorageUnit_I.md) storage unit.
2. If you link several units, put them in order. The wagon asks them from top to bottom.
3. Set **Leave there** to keep a reserve there.
4. Turn on **Wireless delivery**.

An archival storage unit only supplies. A wagon with a two-way gateway returns extra cargo to digital storage, never to an archive.

## Drones

The **Drone bay** upgrade adds drones that work around the parked wagon:

- They cut the trees that stand on blueprints and frames, and other plants that a builder would have to cut first. This works with an empty wagon too.
- They move wood and other items off the blueprints, like a builder.
- They bring materials from the wagon to blueprints and frames.

Trees come first. A wagon with two or three drones keeps one of them for deliveries. The wood stays on the ground, like after a colonist. Drones leave a tree alone if it is marked for extraction or reserved by somebody, and if the beliefs of the colony forbid cutting it. When you cancel the blueprint, the drone stops cutting.

Under **Settings**, turn off **Construction drones** to keep them on board.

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
| Drone bay | Drones that clear trees from building sites and deliver materials |
| Network refueling | Chemfuel from linked storage |
| Power link | Battery power from the grid of linked storage |
| Battery | More energy, and charging from conduits further away |

The available modules and their maximum levels depend on the chassis. Every module improves independently.
