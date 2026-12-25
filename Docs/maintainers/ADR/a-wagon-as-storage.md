# A stockpile that travels to the building site

<!-- summary: A parked construction wagon works as a stockpile beside the building site. How to use it with builders and haulers. -->

The first sketch of a construction wagon came out of the work on [smart ports](smart-port-walking-cost.md). A builder needed steel for a wall. There might be several places to collect it, and the shortest walk to a port could still leave the builder a long way from the wall. We had to consider both parts of the trip while the game was choosing a job.

For a row of walls we could make that choice much simpler. We could bring a supply of steel to the site before the builder went looking for it. RimWorld already knew how to find a stack of steel in a nearby stockpile. We wanted to give it a real stack to find.

Our example was a pair of rooms 70 cells from the main store. Thirty wall sections at five steel each came to two stacks of 75. If we parked an empty wagon beside the rooms and asked colonists to fill it, they would still make the long trip with both stacks. They would also have to pick up the steel again to build the walls.

So the first wagon could load at the store. Haulers would carry the steel a few cells, the wagon would take both stacks across the map in one trip, and the builders would collect what they needed at the other end. That also gave the basic wagon a use before the colony had wireless storage.

<!-- decision-figure: wg-scene.png -->

![The yellow platform on the concrete with the first stack of steel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-scene.png?raw=true)
![The platform travelling north with its steel on board](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-moving.png?raw=true)
![The same platform parked on the soil five cells north of its starting point](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-parked2.png?raw=true)

*The yellow platform starts on the left. The other two wagons stay where they are throughout the move. We used a partly filled stack of 37 steel so that we could check the exact quantity at the new stop.*

While parked, the wagon is a storage building. Its cargo occupies storage cells on the map. That lets a colonist reserve the steel in the usual way. It also puts a condition on departure. Suppose a builder has already claimed the stack and is walking towards it when we give the wagon a move order.

We let the job finish. The wagon checks reservations on the building, the stacks and the cells of the bed. It also waits for anyone standing on those cells to step clear. As soon as it has a destination it stops accepting new deliveries.

Once the wagon can leave, the game removes the building and its stacks from the map together. A travelling object holds them for the duration of the trip. We draw the load from those same items, so we can still see the steel as the wagon moves. A second builder looking for supplies at the old stop can no longer reserve it there.

We saved a test game during the move and loaded it again. The save contained one wagon in transit. It finished the trip and reopened as a stockpile at cell (46, 56) with all 37 steel.

In a separate run we checked whether an ordinary hauler could [top up that stack](pinned-cargo.md) at the new stop. We set a target of 45. RimWorld gave the colonist a standard hauling job for eight steel, and the colonist delivered all eight to the wagon.
