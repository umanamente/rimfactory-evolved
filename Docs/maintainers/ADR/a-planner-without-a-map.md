# Running the wagon planner without a map

<!-- summary: Tests of how fast the supply planning of construction wagons is, and why it does not run in the background. For programmers. -->

One of our test sites needed five units of material. The only wagon was 140 cells away. The question was whether a trip would save enough walking to justify sending it. We could answer that with a few numbers, which made it a useful case for trying the calculation outside the game.

The question of a separate thread came up while we were planning [how several wagons would share the work](sharing-the-hauling.md). Each extra wagon gave us more possible stops to compare. We wanted the option of doing a large calculation in the background. We still needed to find out how much time the comparison itself would take.

We separated the work at the point where we had finished looking around the map. For a construction frame we wrote down its position, the material it needed, the outstanding quantity, the stack limit and an estimate of the walk to collect it. Once we had those values the calculation had no further reason to look inside the frame.

We did the same for wagons and stores. A store needed an identifier so that two wagons could recognise a shared supply. The planner could then deduct an order from its own copy of the stock. All the steel in the game would stay where it was until the receiver actually took a delivery.

A second wagon also needs to know what the first one is already bringing. Suppose two wall frames need five steel each. Ten steel on the way can cover both requests if both frames are within reach of the planned stop. Move one frame outside that area and the second wagon still has work to do. We kept the destination and the area served by each trip alongside the quantities already promised.

<!-- decision-figure: fleet13-snapshot.svg -->

![A construction frame, the values copied from it and the destination returned to the map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-snapshot.svg?raw=true)

*The small order from the test. The wagon starts at (0, 5). The planner returns that position and an empty loading list.*

That separation gave us two ways to run the same calculation. We could call it directly during a map update or give the values to a worker. In each case the result was a wagon number, a proposed destination and the quantities to order. The game would look up the wagon by its number and apply the order on the map thread.

For this article we repeated six of the fleet tests using both ways of calling the planner. We used the same inputs each time and compared every destination and material quantity. We also checked that the original values were unchanged afterwards.

<!-- decision-figure: fleet13-replay.svg -->

![Results of six paired runs of the supply planner on the same inputs](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-replay.svg?raw=true)

*All six pairs agreed. We also cancelled a worker request before it started and checked that it returned no order.*

There was still a cost to reading the map. We had a useful illustration of that in the driving tests. We sent one, three and six wagons on separate journeys across a test map and timed the work the fleet did on each tick.

<!-- decision-figure: fleet13-perf250.svg -->

![Fleet timing results on a 250 by 250 map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-perf250.svg?raw=true)
![Fleet timing results on a 325 by 325 map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-perf325.svg?raw=true)

*The driving tests measured a fleet update on the game thread. They included preparing routes. The background searches could continue between updates.*

On the larger map, the run with six wagons averaged 0.0381 milliseconds per update. The slowest update took 31.32 milliseconds. We could see how little the average told us about a pause. Those timings covered several kinds of work, so they could give us no reliable threshold for moving the supply calculation to a worker.

At 60 frames a second the game has about 16.7 milliseconds between pictures. That one update took nearly twice as long. The same maximum could come from a single delay on the first journey or a delay at every turn. To tell those cases apart we would need the times of the individual updates and how often the long ones occurred.

We kept supply planning on the map thread. It normally runs every 240 ticks. A requested update can run earlier, at the next 15-tick check. Route searches already use a separate queue with room for two searches at a time. For a change to supply planning we would want to time collecting the values, waiting for the worker, comparing stops and applying the result separately.
