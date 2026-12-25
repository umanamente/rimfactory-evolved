# Keeping a wagon moving between map cells

<!-- summary: Construction wagons drive smooth curves, also diagonally, and can be sent to a place with a right click. -->

The first wagons slowed down as they reached a corner, turned, then hesitated again before pulling away. On an open patch of concrete we could see the problem particularly clearly. A wagon that needed to move a little to one side would turn through a right angle, drive across and turn back.

We wanted to let it steer towards the new line of travel as soon as there was room. Our first change was to add diagonals. That immediately raised a question about speed. If it took the same time to cross a square from corner to corner as it did to follow one edge, the wagon would travel about 41 per cent faster on a diagonal.

We used the length of the path to work out the travel time. At the basic speed of 1.5 cells per second, going along one edge takes 40 game ticks. Travelling the diagonal at that speed takes about 57. We could use the length of an arc in the same calculation.

<!-- decision-figure: fleet13-distance.svg -->

![Travel times for one edge and one diagonal of a map cell](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-distance.svg?raw=true)

*These times assume the wagon has already reached cruising speed on level ground. It also needs time to accelerate and brake.*

<!-- decision-figure: drive13-angle.mp4 -->

[![A platform, a Courier and a Caravan accelerating into a diagonal on the test map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drive13-angle-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/drive13-angle.mp4)

*Three early driving tests on open ground. We took a picture every three movement ticks. Each five-second sequence starts with a different chassis.*

There were two positions to consider on the screen. The simulation advanced the wagon once per tick. The game could draw several frames in the meantime. If we displayed only the last position the simulation had calculated, the wagon would stay still for several frames and then move all at once.

We began drawing the wagon between the positions on its schedule. In a separate live run over 320 ticks we recorded 1,023 changes in the displayed position. In 764 of them the tick number was still the same as in the previous sample. We also checked that a click on the moving body selected the wagon where it appeared on screen.

Once we could select it, we wanted to change its destination during a trip. We tried calculating a replacement route while the wagon continued along the old one. The new route needed a starting point a little way ahead. If we used the wagon’s position at the instant we gave the order, it could already have passed that point by the time the route was ready.

<!-- decision-figure: drive13-retarget.mp4 -->

[![The platform following a new route while the original trip is still in progress](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drive13-retarget-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/drive13-retarget.mp4)

*An early test of the change destination command. We issued two successive orders and kept the latest one. The platform and its load stayed together throughout the turn.*

An invalid parking cell gave us a useful failure case. If we cancelled the first trip as soon as we received a click, the wagon could be left without a destination. We kept the existing trip until we had a usable replacement. We also tried a change that cost more fuel than the wagon had left. It finished the journey it had already paid for.

The next version let a selected wagon accept a destination with a right click. For short manoeuvres we could now start a search at the actual position and heading of the body. The [doorway tests](wagon-steering.md) show why a small sideways adjustment mattered for the long Caravan.

We saved one stopped wagon with its centre at (33.192822, 37.987427) on the map. On reload it was still stopped at those coordinates, down to the six decimal places we recorded. We gave it a new destination and counted all 37 steel after it parked.
