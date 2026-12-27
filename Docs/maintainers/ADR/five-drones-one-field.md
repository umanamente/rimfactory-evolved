# Sharing field searches between drones at one station

<!-- summary: Drones of one station share the search for work in a field and take the nearest cells first, so they fly much less. -->

During sowing, we observed drones working up a strip of a field and then flying back to the bottom to start the next strip. In several cases the nearest unplanted cell was in the adjacent row, only one cell from the drone’s current position.

We wanted each drone to continue with nearby work. Searching the whole area again after every planting would have repeated many of the same checks, particularly when several drones were flying from the same station.

<!-- decision-figure: field.jpg -->

![An overhead view of a working drone station between fields of crops](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/field.jpg?raw=true)

*The station supplies several drones working on the same growing area. Each drone has a different starting position for its next job.*

We first measured how much time went into reading the map and how much went into choosing a target. For the sowing test, we used five drones and a 31 × 31 area around a Mk III station. The values below are medians from 680 samples per measurement.

| Operation | Time |
|---|---:|
| Check 961 map cells and build a list of candidates | 108.45 µs |
| Select five targets from the list | 3.33 µs |
| Select five targets using row masks | 0.95 µs |
| Exchange data with a separate worker thread | 4.10 µs |

A worker thread would still need the game to read the map first. Even the cost of sending the data and collecting the result exceeded the time needed to choose five targets from the list. We kept the search on the game thread and changed how often the station reads each cell.

Each station now scans the growing area in small batches. It keeps one set of candidate cells for sowing and another for harvesting. A drone can take the first suitable job while the scan continues. Other drones use the same results, with assigned targets marked as taken.

We store the available cells in groups of 32 along each row. Each bit in a group represents one cell. This lets the station check nearby positions without reading the map again. A wider field simply uses more groups in each row.

The groups line up with the map. Even a two-cell patch can cross a boundary if it starts in column 31 and ends in column 32. We keep an entry for each group that still has work. Once the last cell in it has been claimed, we can drop the entry. Two small plots far apart on the same row take up very little space that way.

When a drone finishes a job, the station looks for the nearest known candidate from the drone’s current position. RimWorld still checks that the drone can use the cell and reserve it. If a job is interrupted, the station checks the affected cells again so another drone can take over.

On a busy field we can often find the next job by checking just the nearest cells. We needed this shortcut to give the same answer as a search of the whole list. Suppose two empty cells are equally close to the drone. Both searches choose the lower row number first and then the lower column number. Changing the order in which the station discovered the cells can no longer break that tie.

We tested the change on a separate strip of **203 cells**, seven wide and 29 long, with a station halfway along the long edge. Both runs used five drones and the same planting area. The earlier search assigned the first drone a cell fourteen rows south of the station. With the revised search, the first target was one cell east.

<!-- decision-figure: flight-paths.svg -->

![Recorded flight paths of five drones before and after the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/flight-paths.svg?raw=true)

*The square marks the station. Lines show recorded movements, and dots show assigned planting cells. Select a drone to follow its route in each run. The totals cover all five drones.*

Both groups planted all 203 cells exactly once. At 4,289 ticks the revised version had finished planting and the earlier version had completed 71 cells. The earlier run finished at 11,944 ticks. We measured elapsed time from the first assignment to the last completed planting.

Total travel, including the return flights, fell from 1,679 to 314 cells. The number of follow-up assignments more than five cells away fell from 160 to five.

<!-- decision-figure: harvest.gif -->

![Drones working on a harvest in a demonstration colony](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/drones/harvesting.gif?raw=true)

*Harvesting uses its own scan because a cell that contains a mature plant becomes eligible for sowing only after the plant has been removed and the remaining conditions are met.*

The two tests measured different parts of the change. The timings on the 31 × 31 area showed that reading the map was the most expensive step and justified sharing that work. The planting trial measured the combined effect of a shared search and assigning nearby cells first. We did not measure the contribution of each change to flight distance separately.
