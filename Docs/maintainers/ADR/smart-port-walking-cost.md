# The last step into a digital store

<!-- summary: How the game picks the storage port with the shortest whole trip for a colonist, including the walk to the building site. -->

After the [portal experiment](portal-experiment.md) we tried moving the steel to a convenient pickup point. We put a builder in the middle of a test map and a wall blueprint 18 cells to the east. We connected four smart ports to one digital store and timed a delivery through each. With the way clear, the builder finished the delivery through port B1 in 270 ticks. The other three routes took 318, 420 and 458.

<!-- decision-figure: walk-IO_Advanced.png -->

![The base texture of the advanced I/O port](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/walk-IO_Advanced.png?raw=true)
![The construction menu icon with the blue arrow](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/walk-IO_AdvancedIcon.png?raw=true)

*The smart port appears in the construction menu as the advanced I/O port. These are the base drawing and the separate menu icon.*

We built a wall between B1 and the construction site. The builder could still get to the steel at B1 in 107 ticks. Reaching A2 took 139. We timed the second part of each trip as well.

| Pickup | To the steel | To the site | Total |
| --- | ---: | ---: | ---: |
| B1 | 107 | 255 | 362 |
| A2 | 139 | 190 | 329 |

We saved 33 ticks by walking farther before picking up the steel. This was the reason for including the destination when the game already knew where the goods were going.

We also tried putting a loose stack beside the builder. We wanted the usual job search to have a chance to use that steel. We let the game choose the stack first. If it belonged to a digital store, we compared the direct trip with trips through ports linked to that store. The builder took the loose steel in the nearby stack test.

<!-- decision-figure: duplex-both.mp4 -->

[![A smart port in use for both withdrawals and deliveries](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/duplex-both-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/duplex-both.mp4)

*The [two-way port](two-way-smart-port.md) during a separate workshop test. For a withdrawal we need to compare the walk to the pickup point and the walk from there to the job.*

A direct pickup and four ports give us five possible stops. Asking the game for both parts of every route would mean up to ten path searches for a single decision. We wanted the ordinary pathfinder to handle the trip the colonist actually took.

We tried estimating the distances through the connected regions RimWorld already maintains on the map. We counted the doors along the way and shared a budget of 768 visits across the search. A tie went to the direct pickup. We used complete paths separately to check how often we chose the cheapest route.

On a copy of a large colony we tried four starting positions and seven destinations. Two of the 28 choices came out worse than before. We ran both alternatives for each of those deliveries and recorded every cell the colonist entered.

<!-- decision-figure: steel-walks.svg -->

![Recorded walks to collect and deliver five steel in cases 13 and 8](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/steel-walks.svg?raw=true)

*The paths come from separate runs on copies of the same map. Each line follows one colonist from the same start to the same delivery cell. The counters include pickup and unloading.*

In **case 13** the estimate came to 409 for the store and 523 for the west port. The colonist walked to the edge of the store in 292 ticks. The next step took another **155 ticks**. The pickup took place on tick 447 and the delivery finished on tick 621.

We checked the movement grid. Every cell the colonist could use to pick up the steel at the store carried an extra cost of 150. The regional estimate had missed it. At the port the colonist could stand on an ordinary floor cell.

We added the lowest entry cost among the reachable pickup cells we were already checking. We charged it once, on the way in. If the colonist was already standing in a valid spot, we added zero. At a different pickup point the centre cost 42 and a usable neighbour cost 2. We charged 2.

That brought the store to 559 and left the port at 523. In a fresh run the colonist chose the west port, picked up the steel on tick 191 and finished on tick 501. The route took 96 steps against 88 for the store and saved 120 ticks.

**Case 8** had a different cause. The estimate assumed a southern approach to the west port. The ordinary pickup job took the northern corridor. The two full route scores differed by four points, but the two deliveries both took 666 ticks. We left the choice of the exact standing cell to the game.

We checked another 196 pairs of points. Across all 224, the regional estimate matched the lowest full path cost **183 times**. With the entry cost it matched **204 times**. These were comparisons of route choices. We only timed completed walks for the individual cases above.

We also tried running extra path searches when the regional choice differed from the one based on straight-line distance. That raised the count to 213. It also raised the mean time to select a pickup point from 57 to 192.5 microseconds. The two regional versions both averaged 57 microseconds with four ports on this map. We kept the entry cost and accepted the remaining twenty differences.
