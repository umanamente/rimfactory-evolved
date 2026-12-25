# A drone bay for the construction wagon

<!-- summary: A drone bay lets a parked construction wagon deliver materials straight to walls and frames. The wagon waits until its drones are back. -->

We set three steel wall frames in a line, 10, 16 and 22 cells from a parked construction wagon. Each needed five steel. The wagon had three stacks of 75. We wanted to see which frames it could supply and how much work would still be left for the builder.

A wagon had already shortened the long trip from the store. On a large site there could still be a considerable amount of walking between the wagon and individual walls. We considered fitting a small drone station to the vehicle. A general hauling drone could easily find another job nearby and be away from the wagon when we needed it to leave.

We gave the onboard drones one job. They take material from their own wagon to a construction blueprint or frame. They can finish the delivery and return to the bay while the colonists get on with construction. We kept the material selection on the wagon so the drones would follow the same choices about blueprints, frames and excluded supplies.

<!-- decision-figure: bay14-single.mp4 -->

[![A single onboard drone takes five steel to the first frame and returns to the platform](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-single-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/bay14-single.mp4)

*The first flight, shown closer. The drone takes the steel from the platform on the left. The nearest wall frame is ten cells away.*

We started with one drone and a radius of 12 cells. The first frame received five steel. The other two remained empty. We checked the first frame’s work counter as well. It was still at zero. A builder would have to put up the wall.

For the second level we extended the radius to 18 cells and added a second drone. We placed another frame a little to one side so there would be work for both drones at once. They supplied that frame and the one at 16 cells. The frame at 22 still had no steel.

<!-- decision-widget: widget-1 -->

<!-- decision-figure: bay14-installed.png -->

![The construction platform after the first installation with the limit of the drone range visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-installed.png?raw=true)

*The white ring shows the first level’s service radius. We tied the three levels to basic, improved and advanced drone research. The platform, Courier and Caravan can all take the bay.*

At the third level we had three drones and a radius of 24 cells. We added a fresh blueprint and another frame to the remaining job at 22 cells. We wanted to include a blueprint because the object a drone sets out towards can change into a frame during construction. We also needed to count materials that other haulers had already promised to bring.

<!-- decision-figure: bay14-trio.mp4 -->

[![Three drones supplying separate orders before the platform leaves for a new stop](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-trio-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/bay14-trio.mp4)

*We gave the platform a move order with all three drones out and at least one carrying steel. Watch the drones return to the yellow bed before the wagon leaves.*

We stopped assigning new deliveries as soon as the wagon had a destination. The drones already out could finish their work. We saved the game just before the order and again just after it. On both reloads the game found the drones already in the field, completed their jobs and waited for all three to return. Each of the last three sites received five steel.

We tried a more difficult return on the Courier and then on the Caravan. Once a drone was outside with cargo, we surrounded the wagon with walls and removed the frame it was supplying. We kept the way closed for another 300 ticks after the drone started waiting. In both runs the wagon stayed where it was. When we removed the walls, the drone brought the undelivered steel back and the wagon could finish its trip.
