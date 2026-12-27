# Drones and wagons

## Drone stations

[Building_DroneStation](../../../Modules/Drones/Code/Buildings/Building_DroneStation.cs) owns stored drones, permission to launch, the allowed area and enabled work types. A launched drone is a [Pawn_Drone](../../../Modules/Drones/Code/Logic/Pawn_Drone.cs), a real pawn with a reference to its station. It uses vanilla work givers, so ordinary reservations and work rules apply.

1. The station checks power, sleeping hours, stored drones and lockdown.
2. A shared [DroneLaunchSchedule](../../../Modules/Drones/Code/Logic/DroneLaunchSchedule.cs) spreads the checks of many stations over ticks.
3. The station looks for a job. Hints can skip a search, but a timeout forces a full one.
4. A drone is spawned with that job and takes further jobs while it finds them.
5. It returns, drops its cargo and becomes a stored drone again.

Field stations sweep crops through [DroneFieldPass](../../../Modules/Drones/Code/Logic/DroneFieldPass.cs). Workshop stations keep their drones as refuelable drone modules. [DroneStationGroups](../../../Modules/Drones/Code/Logic/DroneStationGroups.cs) stores names for the control window.

A drone can disappear while carrying an item. Code that removes a drone must first clear its hands and inventory.

## Construction wagons

[Wagon](../../../Modules/Logistics/Wagons/Code/Buildings/Wagon.cs) is a storage building while parked and a `WagonTransit` thing while driving. The transit thing holds the wagon and its cargo in a deep-saved container. The two forms never exist on the map together.

| Task | Source |
|---|---|
| Material orders and network links | [Supply](../../../Modules/Logistics/Wagons/Code/Supply) |
| Choosing a construction site | [WagonPlanner](../../../Modules/Logistics/Wagons/Code/Supply/WagonPlanner.cs) |
| Assigning wagons on a map | [WagonFleet](../../../Modules/Logistics/Wagons/Code/Supply/WagonFleet.cs) |
| Route geometry and search | [Driving](../../../Modules/Logistics/Wagons/Code/Driving) |
| Wagon drones | [Drones](../../../Modules/Logistics/Wagons/Code/Drones) |
| Battery and charging | [WagonPower](../../../Modules/Logistics/Wagons/Code/Supply/WagonPower.cs), [WagonBattery](../../../Modules/Logistics/Wagons/Code/Supply/WagonBattery.cs) |
| Routes along conduits | [WagonForecast](../../../Modules/Logistics/Wagons/Code/Driving/WagonForecast.cs), [WagonRouteRequest](../../../Modules/Logistics/Wagons/Code/Driving/WagonRouteRequest.cs) |
| Charging on the move | [WagonWires](../../../Modules/Logistics/Wagons/Code/Driving/WagonWires.cs), [WagonDriveCharging](../../../Modules/Logistics/Wagons/Code/Supply/WagonDriveCharging.cs) |
| Light on the conduit | [WagonGlow](../../../Modules/Logistics/Wagons/Code/Rendering/WagonGlow.cs), [RFE_WagonCharge](../../../Modules/Logistics/Wagons/Graphics/Shaders/Map/RFE_WagonCharge.frag.glsl) |
| Window | [WagonWindow](../../../Modules/Logistics/Wagons/Code/UI/WagonWindow.cs), [WagonTurntable](../../../Modules/Logistics/Wagons/Code/Rendering/WagonTurntable.cs) |
| Purchase and upgrade prices | [WagonEconomy](../../../Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs) |

The planner works on a snapshot without game objects. The map thread checks and commits the result. See [the planner article](../ADR/a-planner-without-a-map.md). Path code uses its own coordinates, and only `WagonRoad` reads the map.

`Wagon.TickDrones` hands out the jobs of wagon drones. `RFE_WagonDroneClear` cuts a plant that blocks a blueprint or frame, by the rules of `GenConstruct.BlocksConstruction`. It is the game's own cutting, so speed, yield and the stump are the same as for a colonist, and it ends when the site is gone. Wood and other items on a blueprint are moved aside with the job that builders use. `RFE_WagonDroneDeliver` brings a material. Clearing goes first, but one of several drones stays free while there is something to deliver.

The battery charge is a separate number, not fuel in the tank, because the game drops the contents of a tank as chemfuel when a building is taken apart. Pay with `Wagon.Spend`, never with the tank directly. A moving wagon pays every 15 ticks for the distance since the last payment. A trip from an older save was paid at the start, so the first tick after loading returns the unused part, and electricity never becomes chemfuel.

The game connects devices only within six cells. A parked wagon with a better battery looks for a further conduit by itself, once per second, and takes power through `WagonDriveCharging` like a moving one.

A moving wagon never searches for a conduit. The route thread finds the nearest one for every leg from a snapshot taken with the map, and the trip checks only that cell, once per second. A conduit built after the route was planned is used on the next trip.

`WagonForecast` follows the energy leg by leg: what the leg costs, and what a conduit beside it gives in that time. The route thread searches for a second route only if the shortest one would run empty. That search counts every cell without a conduit as 3 cells, then as 10, but the price of a leg stays the same. On the road, `WagonTransit` asks the same forecast before it leaves the last conduit. It compares with the energy it really has, so a power failure after planning makes it wait instead of stopping it halfway.

The Power link upgrade takes power from the grid of a linked storage, so it needs no conduit near the wagon. `WagonDriveCharging` handles it for parked and moving wagons. The conduit gives power first, then the links from top to bottom, up to 10,000 W together. Wagons on one net share what it can spare.

The light on the conduit is one rectangle per charging wagon. The shader moves it by game time. `WagonGlow` changes its values only when the wagon takes another conduit, or starts or stops charging. A parked wagon that charges shows the light for 180 ticks after it arrives or begins to charge, and while it is selected. With an almost full battery it would begin after every delivery, so then only the arrival counts. A visible wagon that needs power and has no conduit in reach also looks for one a little further away, four times per second, to show the wire as too short.

`WagonMap` paints the small map of the wagon window on the main thread, because the lists of things on a cell and the pictures are not safe to read elsewhere. It works before the window opens: 0.05 ms per frame while the game runs, up to 1 ms while it is paused, then a rest of one minute. The average colours of all pictures take much longer than the painting, so a save with wagons reads them behind the loading screen. The route snapshot cannot replace it, because it knows only where a wagon can drive.

The window reads its numbers from `Gain`, the same class that the wagon uses. `Wagon.State` is the only place that decides what a wagon says about itself. The turntable renders the model of the wagon with a hidden camera, only while the window is open.

A trip stores its route and travelled time. Older routes keep their original format. Do not reinterpret `poses` or `moves` when changing the newer `drivePoses` data.

## Tests

| Behavior | Test |
|---|---|
| Field search | [DroneFieldTests](../../../Modules/Drones/Tests/Performance/DroneFieldTests.cs) |
| Launch order | [DroneLaunchScheduleTests](../../../Modules/Drones/Tests/Performance/DroneLaunchScheduleTests.cs) |
| Flight display | [DroneFlightTests](../../../Modules/Drones/Tests/Unit/DroneFlightTests.cs) |
| Interrupted flights and saves | [Field drone retries](../Testing/Integration.md#repair-and-field-drone-retries) |
| Wagon planning and prices | [WagonTests](../../../Modules/Logistics/Wagons/Tests/Unit/WagonTests.cs) |
| Battery | [WagonPowerTests](../../../Modules/Logistics/Wagons/Tests/Unit/WagonPowerTests.cs), [WagonForecastTests](../../../Modules/Logistics/Wagons/Tests/Unit/WagonForecastTests.cs), cases #14 to #17 of the [machine regressions](../Testing/Integration.md) |
| Trees on building sites | Case #18 of the [machine regressions](../Testing/Integration.md) |
| Wagon motion | [WagonDriveTests](../../../Modules/Logistics/Wagons/Tests/Unit/WagonDriveTests.cs) |
