# Setting both ends of a transfer arm

<!-- summary: The Route window sets the pickup and drop-off cells of a transfer arm, also for several arms at once. -->

A transfer arm between two storage ports has two different sets of directions to describe. The output port is where the arm picks things up. The input port is where the arm puts them down. With separate controls labelled Input and Output it was easy to start at the wrong end.

We also had to read routes laid out before either control existed. An old arm facing east picked up its load on the west side. A straight model delivered east. A side model had a setting that sent the load to its left or right, so the same starting cell could lead north or south. When a save has no separate delivery direction, we still use that model’s original rule. The player can then change one end of the trip without rebuilding the arm.

We had already used a drawing of the cells around a machine to choose where it should put its products. We tried the same arrangement for an arm, with one **Route** button and the arm in the middle of the diagram. Both ends of the trip were visible at once.

<!-- decision-figure: arm-corner.mp4 -->

[![A transfer arm carrying goods around a corner](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/arm-corner-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/arm-corner.mp4)

*The green fork marks the pickup and the yellow arrow points to the delivery cell. The [markings on the platform](rotating-arm-platform.md) stay in place as the gripper turns.*

An empty floor cell could serve either purpose. A wall ruled a cell out. A port gave us a useful recommendation. We could mark its output as a good place to pick up cargo and its input as a good place to drop it off. We kept the choice of a floor cell available even when the arm had a port beside it.

We used a right click for pickup and a left click for delivery. That let us change just one end of a route. For someone using only the left button we added a second way to enter the same two cells. The first click picks the source and the second picks the destination.

<!-- decision-figure: aim-single.png -->

![The first Route window with two mouse buttons and a preview](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-single.png?raw=true)
![The first step of the guided route with the western pickup selected](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-pick.png?raw=true)
![The eastern delivery selected with Apply still waiting for confirmation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-drop.png?raw=true)
![The route after applying it and reopening the window](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-done.png?raw=true)

*The first working version in RimWorld. Follow the route from the original south-to-north transfer through the two clicks that change it to west-to-east.*

In this version the diagram could show a complete route while the arm was still using the previous one. In the test we selected the western port, then the eastern port and read back the directions stored on the arm. They still pointed south and north. Only after we pressed Apply did the machine take the new route.

We removed Apply and Reset. Each valid click now changes the machine immediately. In left-click-only mode the window keeps track of which end comes next. Closing it leaves the changes in place.

The difference from [editing a filter on several turntables](turntables-together.md) is what one click means. Choosing the north cell gives the arm a complete instruction. Clearing a filter may be just the first step in making a list of exceptions. Applying that first step to a whole row of exits would stop deliveries while the player was still editing.

<!-- decision-figure: aim-plan.png -->

![The revised window on a blueprint with a route from west to east](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-plan.png?raw=true)
![The same window still open on the frame after changing to east and north](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-frame.png?raw=true)
![The completed arm with components delivered to the northern cell](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-live.png?raw=true)

*The later version, with the item filter open at the left of the full screenshot. We changed both ends during construction and checked the first delivery after a restart.*

Selecting several arms exposed a difference between the map and the diagram. East on the diagram means the cell immediately east of each arm. One particular cell on the map might be east of one arm and west of its neighbour. We kept the common diagram for a change to the whole selection and numbered the arms so that we could work on one at a time.

<!-- decision-figure: aim-many.png -->

![Three different routes in the original editor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-many.png?raw=true)
![The proposed matches to nearby ports in the early editor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-auto.png?raw=true)
![The revised route editor working on a blueprint, a frame and a finished arm](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/aim-group.png?raw=true)

*Three arms selected together. Match ports can give each arm a different route. A direction chosen on the common diagram is relative to each arm.*

We limited automatic matching to cases where the ports gave a clear answer. We also checked each arm separately when a direction was blocked. Otherwise a wall beside one arm could prevent a valid edit to the other two.

For the delivery test we allowed industrial components and left four steel on the new pickup cell. The powered arm ran for 650 ticks without moving the steel. We replaced it with six components. The arm picked them up on the first tick and delivered all six to the north by tick 14. The stacks on the two unused sides stayed where they were.
