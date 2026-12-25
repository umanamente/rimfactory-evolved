# Keeping furnace heat continuous across orders

<!-- summary: Why a furnace stays hot between two orders and starts to cool only when no more work is waiting. -->

We wanted the furnace to show whether it was working, how much fuel remained and when it had stopped. We started with the wood-fired blast furnace, then adapted the design for the industrial and induction models.

<!-- decision-figure: kilns.png -->

![Three early, heavily textured wood furnace concepts](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/kilns.png?raw=true)
![Three simpler drawings with larger shapes and cleaner outlines](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bellows.png?raw=true)

*The first two rounds of concepts for the blast furnace. The second set uses broader outlines and fewer surface details to match the other machines in the mod.*

The first drawings showed the furnace almost directly from the front. We changed the viewing angle to match the rest of the workshop. Looking down into the furnace also made the colour of the hot metal visible from above.

<!-- decision-figure: angle.png -->

![Two early furnaces viewed from above, with the wood stacks and output trays visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/angle.png?raw=true)

*Two early designs seen from a higher angle. Both include a tray of finished metal in front of the furnace.*

We selected the stone furnace with bellows and a wood rack. The tray extended into the adjacent cell and always showed the same ingots, even when a recipe produced a different item. We removed it and used the available space to make the opening of the furnace and the fuel supply easier to read.

The wood rack initially overlapped the chimney. We moved it behind the chimney and adjusted the taper of the furnace body so the logs would remain visible. The rack holds ten visible logs. Each one represents a tenth of the fuel capacity, rounded up so that the last log remains visible until the fuel runs out.

<!-- decision-figure: logs.png -->

![Tapered furnace with a full rack, a half-full rack and a single log](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/logs.png?raw=true)

*The same rack with 50, 25 and 5 units of fuel remaining out of 50. The display shows ten, five and one log respectively.*

We had already encountered a timing issue with the automatic cookers. One order can finish several ticks before the machine starts the next one. During that interval it may still be checking which ingredients are available. If the animation stopped with each order, the furnace would begin cooling and then immediately heat up again.

We separated the timing of the heating cycle from the timing of individual orders. The first order starts the cycle. When it finishes, the furnace delivers the product and keeps its current heat while it looks for more work. A new order can start its own loading animation without restarting the bellows or fans.

<!-- decision-figure: consecutive.gif -->

![A wood-fed industrial furnace working through consecutive orders](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/furnaces/continuous-firing.gif?raw=true)

*The industrial furnace still burns wood. Its electric blower continues to turn between consecutive orders.*

When the search finishes without finding another job, the furnace starts cooling. The drive stops first. On the wood-fired models, the flame dies down while the interior is still hot. The remaining glow fades over the rest of the cooling cycle, which lasts up to 240 game ticks.

<!-- decision-figure: furnaces.png -->

![The final brick blast furnace, blue industrial smelter and white induction furnace working side by side](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/devices/furnaces/finishes.png?raw=true)

*The finished blast, industrial and induction furnaces. The induction model uses electricity alone. Its fans and the colour of the crucible show the operating state.*

To check the transition, we recorded two consecutive orders on the induction furnace. The first started at tick 15,028 and finished at 15,228. The next started at 15,268. During the 40 ticks between them, the furnace kept the original start time for its heat and fan animation.

<!-- decision-figure: tick-15204.png -->

![A hot induction furnace at the end of the first order](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/tick-15204.png?raw=true)
![The same hot crucible while the next order is pending](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/tick-15228.png?raw=true)
![The furnace at the start of the second order](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/tick-15268.png?raw=true)

*Ticks 15,204, 15,228 and 15,268. The first order is still running in the first frame. The middle frame shows the interval between orders. The last frame shows the start of the second order.*

The second order finished at tick 15,468. At 15,508 the search confirmed that there was no further work, and cooling began. The same 40-tick interval occurred twice in this test. The result of the search determined whether the furnace stayed hot. We also tested delays of 10, 20, 60 and 135 ticks to check that the animation could continue across a longer search.

<!-- decision-figure: two-orders.mp4 -->

[![Two consecutive orders and a final cool-down in the finished induction furnace](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/two-orders-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/two-orders.mp4)

*Full recording of the two orders. The second starts about nine seconds into the video. After the final search the fans stop and the crucible cools.*
