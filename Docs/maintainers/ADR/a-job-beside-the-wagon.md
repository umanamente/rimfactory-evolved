# A construction job beside the wagon

<!-- summary: Upgrades of a construction wagon are built like any other construction job: haulers bring the materials, a skilled builder does the work. -->

The Courier had been waiting for a larger cargo bed. The steel, silver, components, plasteel and gold were already beside it. The work counter still read zero out of 14,000. Even when we selected a builder and tried to assign the job directly, the game offered no way to start.

We had chosen to install upgrades through RimWorld’s construction system. An upgrade could call for thousands of units of material. The colony already knew how to divide a delivery between haulers and how to send a qualified builder once everything had arrived. Our other construction wagons could help supply the job too.

For each installation we looked for a free cell beside the parked wagon and placed a construction frame there. We recorded which wagon it belonged to and which part to fit. When the builder completed the work, we installed the part, consumed the materials and removed the frame.

<!-- decision-figure: bay14-service.png -->

![The service frame beside a platform before delivery of the materials for a drone bay](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-service.png?raw=true)
![The same service frame with the materials supplied](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-stocked.png?raw=true)
![The frame has gone and the platform has a drone bay and a delivery radius](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-installed.png?raw=true)

*We reproduced the three stages on a platform with a drone bay order. For these pictures we filled the frame and triggered completion directly. We tested the builder’s job separately on the original Courier order.*

The Courier gave us a way to check the distinction between two permissions. We wanted to keep the service frame out of the construction menu. A player placing it by hand would have no way to specify the wagon or the part. We had turned off the option that generates a build button.

On a copy of the save we followed the checks that RimWorld ran before offering the job. The builder’s ideology used that same option when deciding whether the colonist could build the object. Even with the Ideology expansion inactive, the colonists in this save still had ideology references. We briefly switched the option on in memory. The builder could immediately take the job.

We kept the button hidden and made a narrow exception for the service frame and its replacement blueprint. The skill requirement still applied. On a fresh copy of the original save a builder used the materials already in the frame and installed the bed in 2,979 ticks.

We also considered doing the work directly on the vehicle or bringing it into a depot. In the depot prototype we could see the equipment around the chassis and queue a ninth level. We put that design aside while we fixed the orders already waiting beside wagons.

<!-- decision-figure: bay14-depot.png -->

![The proposed depot screen with the Caravan’s eight installed levels](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-depot.png?raw=true)
![The depot proposal with a ninth level queued and a choice of where to install it](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-ninth.png?raw=true)

*These are design studies. The game still uses the adjacent frame.*

There was one other place the service object showed up. A trader offered to sell a wagon upgrade. Buying the object would give the colony a building with no target wagon and no installation order.

<!-- decision-figure: bay14-service-art.png -->

![Top view of the service object](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-service-art.png?raw=true)
![The service object icon](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-serviceicon-art.png?raw=true)

*The service artwork and icon. The underlying building definition was visible to the trade catalogue.*

We disabled trade on the definition. The Buy Anything mod used its own eligibility check, so we excluded the service object there as well. On two copies of the same save the catalogue went from 1,262 entries to 1,261. Steel and the wagon itself were still available.

A later controller order looked much like the Courier problem. This time all 14 qualified builders passed the permission check. The frame lacked 200 accessible plasteel. When we supplied it in the test copy, 13 colonists with construction enabled could take jobs delivering the remaining silver. The same zero on the work counter had led us to two different causes.
