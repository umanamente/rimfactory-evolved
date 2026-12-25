# Showing the workbench and the job on a S.A.L.

<!-- summary: The screen of a S.A.L. machine shows the job, its progress and the direction of the workbench it operates. -->

The original S.A.L. had three white gears on its lid and a small triangle along one edge. The same picture stayed on the machine whether it was making a component or waiting for steel.

We wanted to keep the direction marker. A S.A.L. stands on the cell where a colonist would work at the bench. The player can choose a different cell for finished goods. A machine facing north can work at a bench to the north and leave its products on the floor to the east. We used the arrow for the bench and left delivery to the output controls.

<!-- decision-figure: display-old.png -->

![The original south-facing machine with three gears and a white triangle](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-old.png?raw=true)
![The south-facing housing with the new arrow and a blank screen](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-final.png?raw=true)

*The old and new drawings of the same machine, both facing south. The yellow arrow is part of the housing. It remains visible when the screen goes dark.*

We drew three versions of the front edge. In the first we enlarged the triangle into an arrow with a short stem. The second had two narrow chevrons. In the third the front of the housing came to a point. Each version also had a different way to show progress.

<!-- decision-figure: display-1.png -->

![Arrow and continuous bar](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-1.png?raw=true)
![Double chevron and eight separate segments](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-2.png?raw=true)
![Wedge and numerical percentage](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-3.png?raw=true)

*The initial drawings at 63 per cent, all making a chip. Open any drawing to see it at full size.*

The percentage took up about half the width of the screen. On a machine facing east or west there was more room above and below the chip, so we moved the number underneath it. When we reduced the drawing to 33 pixels per cell we had to replace the number with a bar anyway.

<!-- decision-figure: display-three.mp4 -->

[![The three progress indicators advancing together](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-three-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/display-three.mp4)

*The original drawing code replayed with the same progress value on all three machines. The duration here is just for comparison.*

We kept the single arrow from the first drawing. For the screen we kept the eight divisions from the second and changed each segment into a small chevron. Part of a chevron can light up as the job advances. A long recipe can therefore show progress between two whole segments.

We tried the combination on an assembler making a chip and a miner operating a drill. The window turns with the housing. Inside it we rotate the symbol back so the top of the drill still points up on the screen.

<!-- decision-widget: widget-1 -->

<!-- decision-figure: display-pair.png -->

![An assembler facing its bench and a miner facing a drill in the game](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/devices/sal/bench.png?raw=true)
![Four orientations of the same machine working at four benches](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-views.png?raw=true)

*The two examples in RimWorld and the four directions on the test floor. The yellow arrows point to the equipment being operated.*

The drawings used one example product for each model. In the game the same assembler can make many different things. We gave familiar operations such as drilling and research their own symbols. For a recipe outside that set we can use the product’s own icon. A recipe added by another mod can then show its product without a new drawing for the S.A.L.

<!-- decision-figure: display-all.png -->

![The nine S.A.L. models operating deep drills](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/devices/sal/fleet.png?raw=true)
![A second test with different workbench conditions and warning symbols](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-status.png?raw=true)

*We connected all nine models to drills for the first test. In the second we checked the symbols for problems including missing ingredients and insufficient skill. We moved the warning above the machine after it covered the direction arrow.*

Updating all those progress bars on every frame would have required the game to revisit machines whose jobs had stayed the same. We already knew how much work the recipe required, how fast the machine was working and when it started. We passed those values to the graphics processor with the drawing. The shader uses the game clock to work out how much of the row to light.

On the test map we counted how often the game printed the machines into the map mesh. The count was 15 at tick 15,157. At tick 15,587 it was still 15. The bars had advanced through 430 ticks without rebuilding those drawings.

We also [interrupted a workbench](workbench-repairs.md) during a job. We broke a biofuel refinery when its S.A.L. had recorded 574 ticks of work. The screen switched to an amber pause symbol. Two hundred ticks later the counter still read 574 and the same part of the bar was lit. The other assemblers continued working.

<!-- decision-figure: display-broken.png -->

![The interrupted refinery at tick 15589](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-broken.png?raw=true)
![The same progress after 200 ticks without the refinery](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-frozen.png?raw=true)
![The first part of the run after the refinery was repaired](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/display-resumed.png?raw=true)

*The refinery at ticks 15,589, 15,789 and 15,889. By the last frame the assembler had recorded 666 ticks of work. The 200 ticks spent waiting for the repair had added nothing to the batch.*
