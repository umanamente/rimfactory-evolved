# Moving a station while its drones are working

<!-- summary: Moving a drone station while its drones are away: they finish safely, keep what they carry, and the station keeps its modules. -->

We put two workshop drone stations side by side, fitted each with two modules and marked the right station for reinstallation two cells north of its neighbour. Both stations could reach the destination. In one run a drone moved the station successfully. In another, the installation blueprint remained on the map and there was only one station left.

We repeated the move from the same save and recorded which station supplied the worker. The difference was the order in which the two stations looked for work. When the left station found the job first, its drone could pick up the right station and install it. When the right station found the job first, it sent a drone to collect its own base.

<!-- decision-figure: packing-base.png -->

![The workshop drone station used in the move test](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/audit-mini.png?raw=true)
![The drone module fitted to the station](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/audit-drone.png?raw=true)

*The workshop station and a drone module. We counted the buildings and the modules separately after each move.*

On tick 677 the drone from the right station took the job. Packing a building removes it from the map so that a worker can carry it. Removing a drone station also removes its active drones. On tick 761 the station was inside a package, the worker carrying it had disappeared and there was no package on the ground for another worker to collect.

We excluded a drone’s own station when looking for hauling jobs. Then we loaded a save made on tick 680. The drone had already accepted the job three ticks earlier. It would never go through the selection check again. We added a check for an existing assignment, released the reservation and kept the installation blueprint available for another worker.

In the repeat run the neighbouring station sent a drone on tick 730. It picked up the package on tick 815 and installed the station on tick 826. The colony had both stations again, each with two modules.

<!-- decision-widget: widget-1 -->

There was a second way to lose equipment. We let the neighbouring drone handle the move and gave the station being moved a cleaning job. Its own drone started cleaning on tick 724. When the station was packed on tick 754, it went from two modules to one. We installed it again, saved and reloaded. It still had only one module.

We considered recalling every drone when the player placed a move order. That would leave them idle until someone came to collect the station. In one test we waited 1,000 ticks without an eligible worker. The player could also cancel the move. Waiting for every drone to fly home once a worker arrived would add a delay to the pickup itself.

We chose **the tick when the station is packed**. Until then its drones can keep working. At pickup we release their jobs, put down what they are carrying and account for the installed modules before removing the active drones. The worker can take the package on the same tick. A normal recall from the station controls still gives the drones time to [fly back and land](opening-the-drone-hatch.md).

In the second run with the cleaner, it was still working on tick 724. The station was packed on tick 754 with both modules, installed on tick 765 and sending out a cleaner again by tick 1,310.

We also gave two drones goods to carry and put more items in their inventories. We checked all four stacks after packing and reloading.

| Material | Before pickup | After reload |
| --- | --- | --- |
| Gold | 17 | 17 |
| Plasteel | 23 | 23 |
| Components | 7 | 7 |
| Silver | 31 | 31 |

For the last test we blocked 554 cells around the drones. An existing stack of 495 gold had room for five more. The other twelve units and the three remaining loads had to wait. We kept them with the map, saved and reloaded, then freed some space. There were 512 gold on the ground, including the original 495, and nothing left waiting to be placed.

We moved the same station back and forth ten times. At the end of each trip both stations had their two modules and there were no extra packages or installation blueprints.
