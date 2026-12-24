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
| Purchase and upgrade prices | [WagonEconomy](../../../Modules/Logistics/Wagons/Code/Supply/WagonEconomy.cs) |

The planner works on a snapshot without game objects. The map thread checks and commits the result. See [the planner article](../ADR/a-planner-without-a-map.md). Path code uses its own coordinates, and only `WagonRoad` reads the map.

A trip stores its route and travelled time. Older routes keep their original format. Do not reinterpret `poses` or `moves` when changing the newer `drivePoses` data.

## Tests

| Behavior | Test |
|---|---|
| Field search | [DroneFieldTests](../../../Modules/Drones/Tests/Performance/DroneFieldTests.cs) |
| Launch order | [DroneLaunchScheduleTests](../../../Modules/Drones/Tests/Performance/DroneLaunchScheduleTests.cs) |
| Flight display | [DroneFlightTests](../../../Modules/Drones/Tests/Unit/DroneFlightTests.cs) |
| Interrupted flights and saves | [Field drone retries](../Testing/Integration.md#repair-and-field-drone-retries) |
| Wagon planning and prices | [WagonTests](../../../Modules/Logistics/Wagons/Tests/Unit/WagonTests.cs) |
| Wagon motion | [WagonDriveTests](../../../Modules/Logistics/Wagons/Tests/Unit/WagonDriveTests.cs) |
