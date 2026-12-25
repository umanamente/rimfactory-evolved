# Parking on an unfinished floor

<!-- summary: Construction wagons can cross and park on hidden pipes, conduits, unfinished floors and blueprints of floors. -->

The first report concerned a line of hidden ammunition pipes. Colonists walked over it. A construction wagon looking for a route treated the same cells as a wall.

We tried a surface pipe and its buried counterpart on a test map. Both were buildings as far as the game was concerned. Neither filled any of the space above the ground. Our check for an obstruction stopped at the building, so both pipes closed the route. The game’s own hidden power conduit already worked.

We let the wagon share a cell with compatible floor equipment. In the next run the wagon crossed the network, parked on a buried pipe with 37 steel and crossed the pipes again on departure. We checked that every pipe was still there.

That gave us a reason to try our own underground conveyors. The buried splitter passed the first check. The straight belt failed it on all three wagons. The two pieces used different drawing layers. We could recognise an underground belt from its conveyor settings, so we included that information in the check. We also put cargo on the belt and verified that it stayed with the belt when the wagon left.

<!-- decision-figure: fleet13-obstacles.svg -->

![Results of checking what the wheels can cross and where the wagon can park](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-obstacles.svg?raw=true)

*The raised entrance still occupies space above ground. The tree checks used wagons without a road cutter.*

A second report went in the other direction. Wagons could drive through trees. A young tree and a mature one both needed to keep the body out of their cells. We checked the full width of the wagon through the turn. In the repeat run it went around the trees and left them standing. Grass could still be crossed.

Then we had a wagon that could move only a short distance on what looked like open ground. We examined a copy of the map with the colony paused. At (227, 202) there was soil, a hidden conduit and a blueprint for concrete. One cell to the south the same kind of conduit lay under finished concrete. The wagon could use that cell.

<!-- decision-figure: fleet13-baseline2.svg -->

![The first check classed all twenty cells across row 202 as blocked](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-baseline2.svg?raw=true)
![After the first change the wagon could cross the row of floor plans](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-fixed.svg?raw=true)
![The final check allowed parking on compatible floor work](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-parking.svg?raw=true)

*The same twenty columns from the saved map in three versions of the route check. The first change opened a route to row 217. We then tried a destination on the unfinished floor itself, on row 210.*

Crossing the floor was only the first part of the fix. If we let the wagon park there, a colonist still had to be able to replace a blueprint with a frame and finish the concrete. We checked that the new floor would support the wagon and that placing either object would leave the other intact.

<!-- decision-figure: fleet13-Platform-floor.png -->

![A patch of alternating floor blueprints and frames in front of the platform](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-Platform-floor.png?raw=true)
![The platform parked over four unfinished floor cells](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-Platform-parked.png?raw=true)
![The builder beside the loaded platform after completing the four cells](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-Platform-beneath.png?raw=true)
![The four squares of concrete revealed after removing the platform](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-Platform-done.png?raw=true)
![The two completed cells that were under the Courier](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-Courier-done.png?raw=true)
![The three completed cells that were under the Caravan](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-Caravan-done.png?raw=true)

*We cleared the surrounding plans after parking, supplied the frames and shortened the work for the test. A colonist finished the cells under the wagon. We removed each vehicle afterwards to show the finished floor.*

That gave us four completed cells under the platform, two under the Courier and three under the Caravan. Each wagon still held its original 37 steel. We also finished a hidden conduit and an underground belt under the parked platform. A wall blueprint continued to block both travel and parking.
