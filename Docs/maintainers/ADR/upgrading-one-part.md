# Choosing one wagon upgrade at a time

<!-- summary: Each part of a construction wagon is upgraded on its own, such as the engine, jacks, cargo bed or steering. -->

A wagon making short trips between a store and a building site spends part of each trip getting ready to leave and settling into place again. A faster engine would save a little driving time. If the two stops were close together, we could save more time by fitting faster hydraulic jacks.

That was one reason we wanted to choose the part to improve. We had considered giving the whole vehicle a level. Buying a level would improve several figures together, including some that made very little difference to the work that particular wagon did.

We took the idea for the first panel from the way RimWorld lets us schedule an operation on a colonist. We would select a wagon, choose a part and add a job to its queue. We wanted to see what the part would do and what we would have to bring to the wagon before deciding to install it.

<!-- decision-figure: bay14-bench.png -->

![The first workshop mock-up with the engine selected and a comparison of driving speeds](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-bench.png?raw=true)
![The same workshop with three engine levels, three cargo bed levels and two tyre levels queued](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-eight.png?raw=true)

*Two states of the original workshop prototype. The material prices were still provisional. The eight orange marks show the shared allowance we tried for the whole vehicle.*

The example queue gave the platform a larger bed, a faster engine and better tyres. That used up all eight places. We could see the hydraulic jacks in the list, still at their original setting of 180 ticks. We could afford to improve them, but the tyres had used the last two places.

We dropped the shared allowance. We wanted a colony with enough resources to be able to finish every upgrade that would fit a wagon. Each part still had its own useful range. We kept three stages for the jacks, reducing the setup time from 180 ticks to 150, then 120 and finally 90. The engine had its own progression from 1.5 to 2.3 cells per second.

The chassis mattered too. The platform had room for a larger cargo bed and could take terrain tyres. On the narrow wagons we had two different reasons to improve the electronics. A receiver could shorten the wait between transfers from a digital store. A controller could connect more stores. Adding another source would do little for a wagon waiting on the same store for every delivery.

<!-- decision-figure: bay14-basic.png -->

![The platform upgrade list with one drone bay level fitted](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-basic.png?raw=true)
![The lower part of the platform list with tyres, steering and the next drone research requirement](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-basicbottom.png?raw=true)
![A Caravan set up for comparison with nine levels installed and two more in its queue](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-caravan.png?raw=true)
![The lower part of the Caravan list with a gateway and a network refuelling option](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-caravanbottom.png?raw=true)

*The in-game lists on two test wagons. The top line counts installed and queued levels across the vehicle. Each row shows how much further that part can go.*

We had to count pending work as well. If a Caravan already has one of its two cargo bed levels and the other is in the queue, the next order for that part would be a third level. We hide its queue button at that point. We can still order a steering upgrade during the same visit.

We kept [the price of each stage](the-ninth-upgrade.md) independent of the wagon’s age and the other parts fitted to it. Once we picked a part, the next question was [where the builder would do the work](a-job-beside-the-wagon.md).
