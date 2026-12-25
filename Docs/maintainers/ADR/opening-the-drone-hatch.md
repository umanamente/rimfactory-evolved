# Opening the hatch before a drone lands

<!-- summary: Drone stations open the hatch before a drone arrives, and several returning drones can land without waiting in line. -->

When we animated the four small drone stations, we started with the landing queue used by the farm drones. Each station occupies one cell. Letting the drones land one at a time made it easier to show how each one fitted through the opening.

<!-- decision-figure: bays.gif -->

![Four single-cell stations during an early test of take-off and landing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/drones/bays.gif?raw=true)

*The first three stations have room for the drone to descend with its arms extended. The opening in the narrow column is smaller, so the drone folds its arms as it enters.*

In the game, the queue was most noticeable when several drones finished work together. The first one could land immediately. The others stopped outside the station to wait for their turn.

We also saw a problem when the station had walls on three sides. A drone returning from the side had a route through the gap at the front. When it left its waiting position, the last part of the animation could take it straight across the wall.

<!-- decision-figure: checkflight.png -->

![Two drones approaching a narrow station with walls on three sides](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/checkflight.png?raw=true)

*The test layout. Both drones have to go around the side walls to reach the open cell in front of the station.*

We removed the queue from the small stations first. Each drone followed its route all the way in, even if another drone was landing at the same time. Their images could overlap briefly at the entrance. This let us keep the folding animation on the column without holding the next drone outside.

<!-- decision-figure: column-direct.gif -->

![Drones following the open route to the column after removal of the queue](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/decisions/column-direct.gif?raw=true)

*The column after the change. The two drones can use the same entrance on the same approach.*

We then made the same change to the four farm stations. These have a sliding hatch. If we waited for a drone to reach the station before starting the animation, it would arrive over a closed lid. We tried opening it **24 game ticks before landing**. In the first test the panels took six ticks to open, and all five drones at the Mk.III station landed during one opening.

<!-- decision-figure: approach.gif -->

![Five farm drones returning to a Mk.III station with the timed opening](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/comparisons/drones/approach.gif?raw=true)

*The timed version. The hatch starts to move quite late in the approach, when the first drone is already close to the entrance.*

We wanted the hatch to start moving while the drone was still a couple of cells away. The time needed to cross a cell varies. In our test the last step into the station took about 80 ticks. The earlier signal kept the lid open for 36 ticks. Simply sending that signal sooner would have allowed the hatch to close again before the drone arrived.

We changed the trigger to **two cells left on the route**. The game already knows how many steps the drone has left and how far it has travelled through the current step. We use those values, counting a diagonal move as one step. A drone on the other side of a wall can be one cell from the building and still have several steps to fly.

<!-- decision-figure: early-hatch.gif -->

![The Mk.III hatch starting to open while the five drones are outside the entrance](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/drones/early-hatch.gif?raw=true)

*The revised approach. The panels start to separate while the leading drone is still outside the entrance.*

<!-- decision-figure: approach-detail.png -->

![Closed panels in the timed version at 1.5 seconds](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/approach-detail.png?raw=true)
![Open panels in the distance-based version at 1.5 seconds](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/early-hatch-detail.png?raw=true)

*Both recordings at 1.5 seconds. On the left the hatch is still closed. On the right it is already open, with the drones in nearly the same positions.*

The station now keeps the lid open for the rest of the current step and another 15 ticks for the landing animation. A drone still on approach can extend that time without restarting the animation. All returning drones share the same opening. We kept the two-cell distance in one place in the code so we can adjust the timing for all four stations together.
