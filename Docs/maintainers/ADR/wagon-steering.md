# Steering a three-cell wagon through a doorway

<!-- summary: How the three construction wagons take corners and drive through doors of one cell, and what the steering upgrade changes. -->

One of the first comparisons we made for the construction wagons was a one-cell door. The Courier and the Caravan are both one cell wide. Either can drive straight through the opening. Approaching the same door from a corridor along the wall gave us quite different results.

<!-- decision-figure: platform.png -->

![The square construction wagon](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/platform.png?raw=true)
![The two-cell Courier](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/courier.png?raw=true)
![The three-cell Caravan](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/caravan.png?raw=true)

*The original vehicle drawings. The platform occupies two by two cells, the Courier one by two and the Caravan one by three.*

When the leading end of the Caravan enters the doorway, its rear can still be turning in the corridor. A path that keeps the centre clear of the door frame can take the back of the wagon through the wall. We tried the same turns with a shorter body, with steering on both axles and with a joint between sections.

We made a model that let us stop at any point in a turn and look straight down at the wheels. In the articulated versions we also tried two amounts of travel in the couplings. Extending a coupling gives the two sections room to turn relative to one another. The coupling itself still has to fit around the corner.

<!-- decision-widget: widget-1 -->

The first version in the game followed the grid. At a corner the wagon reached the end of a straight section, slowed down, turned and paused again before moving off. The problem was particularly noticeable when a wagon had to move over by just one cell. There was room to steer a little to one side and straighten up, but the route called for two right-angle turns.

We first added diagonal movement and rounded the turns. One diagonal step across a cell covers about 1.41 times the distance of a step along an edge. Giving both steps the same duration would have made the wagon speed up on diagonals. We calculated travel time from the distance along the path, including the curved parts.

<!-- decision-figure: steering-early.mp4 -->

[![An articulated Caravan on an early route with diagonal travel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/steering-early-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/steering-early.mp4)

*An early driving test in the game. Watch the rear section follow the front of the Caravan as the route changes direction.*

A later test used a five-cell-wide corridor with a door to one side. We could get the Caravan through the door, but a wagon lined up beside the opening still had very few ways to adjust its position. The route search needed to consider a turn that started or ended partway across a cell.

We kept a route across the map to establish which passages to use. For the short manoeuvres we began testing steering angles from the actual position and heading of the wagon. A candidate move might be a shallow curve, a reversing move or a tighter turn available with a [steering upgrade](the-ninth-upgrade.md). We checked intermediate positions along each move. On the articulated Caravan we included the individual sections and the links between them.

<!-- decision-figure: steering-door.mp4 -->

[![The Caravan turning through a side door from a narrow passage](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/steering-door-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/steering-door.mp4)

*The side-door test. The front has to enter the opening at an angle that leaves room for the following sections. We repeated the doorway check at all five steering levels of the Courier and the Caravan.*

Once a wagon could be between cells, we also had to decide what to do when a player changed the destination. Parking it first could take it past the very turn the player wanted. We let the player select a moving wagon and right-click a new destination. The wagon follows its current route while the game calculates a new one. The two routes join at a point the wagon can reach without stopping.

<!-- decision-figure: steering-road.mp4 -->

[![A selected construction wagon changing its destination while moving](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/steering-road-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/steering-road.mp4)

*Changing the destination in the game. The wagon stays selected and keeps its load during the turn.*

We tested a new obstacle on a route that had already been accepted. The wagon braked and stayed where it stopped. Making it snap to the nearest parking cell could have put part of the body on the wrong side of the obstacle. We kept its actual position and occupied only the space covered by the stopped vehicle.

For the save test we recorded the position before closing the map. We repeated the check in motion, while stopped and with an articulated wagon partway through a manoeuvre. Each loaded at the recorded fractional position. We then let it finish the trip and checked the cargo after parking.

Across the three models we checked all 14 combinations of body and steering level. We also tried changing the destination several times in succession. Comparing the wagon’s position on either side of each change let us check for jumps too small to see in the recordings.
