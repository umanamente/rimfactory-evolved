# Gold dust for Thornsworth’s sculptures

<!-- summary: The golden shimmer that marks the five Legendary sculptures in memory of Thornsworth. -->

The original art machine in Project RimFactory Revived had a hidden memorial to Thornsworth, an artist and developer who worked on the mod. Its description mentions his interest in 3D printing. The original dedication describes a Pegasus surrounded by friends. When we reworked the memorial as a collection of five small sculptures, we kept both the printer and the Pegasus. We gave the Pegasus fine layers along the neck and flanks, like the layers of a 3D print.

<!-- decision-figure: dust-early.png -->

![Early finishes on the five small sculptures with the three larger steles below](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/gameplay/thornsworth/noon.png?raw=true)

*An early test in midday light. The five pieces in the top row come from the art machine. The three larger steles below them can be built separately.*

We wanted the five prints to be easy to pick out on the map. We first tried different finishes. At close range the printer has a head on a rail, and the two arms on the last piece hold a drawing between them. From a normal playing distance those details occupy only a few pixels. We tried adding movement and compared four versions of each sculpture at the same scale.

<!-- decision-figure: dust-studies.mp4 -->

[![The five sculptures with a moving highlight, rising flecks, moving parts and orbiting lights](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/dust-studies-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/dust-studies.mp4)

*The first four studies. Follow one column down the picture to compare the treatments on the same sculpture.*

In the first row a highlight passed over the surface and the base. In the second, small flecks of gold rose around each piece and faded. In the third we animated the subjects themselves. The last row had points of light in orbit around the sculptures.

The moving parts were particularly noticeable on the 3D printer and the two mechanical arms. In the rest of the workshop those movements tell the player that a machine has started work. The miniature printer looked as though it was making something. We kept the figures still and chose the rising gold dust in the second row, along with the individual colours in that study.

<!-- decision-figure: print-plan.png -->

![Three people working on a shared drawing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/print-plan.png?raw=true)
![A miniature 3D printer on its plinth](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/print-printer.png?raw=true)
![A winged Pegasus with fine print layers](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-surface.png?raw=true)
![A conveyor forming a continuous loop](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/print-belt.png?raw=true)
![Two mechanical arms passing a drawing between them](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/print-hands.png?raw=true)

*The original shaded drawings before the game applies the colours. From left to right, A shared drawing, 3D printing, Pegasus, One more circuit and From hand to hand. Each drawing opens at its original resolution.*

Our first implementation used 23 particles per sculpture. Their positions advanced with the simulation. At normal speed it was possible to follow a single fleck upwards. At high speed the repeated appearances and disappearances looked like flicker.

We tried three slower versions. We gave each one a 16-second cycle so that we could compare the paths and the number of particles at the same speed.

<!-- decision-figure: dust-calm.mp4 -->

[![Three slower patterns on all five sculptures](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/dust-calm-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/dust-calm.mp4)

*The second comparison. The top row has twelve particles rising in a spiral, the middle row has eight following the edges and the bottom row has five hovering over the base.*

We chose the first row and kept the speed used in the comparison. The spiral takes a fleck across the front of a sculpture and then around the back. We use the outline of the drawing to decide how much of a fleck on the far side is visible. On the Pegasus, a wing hides the fleck, but it can still be seen through the gap under the wing.

<!-- decision-figure: dust-first.mp4 -->

[![The original gold dust running on the simulation clock](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/dust-first-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/dust-first.mp4)

*The first version with 23 particles. The speed controls below reproduce the change in pace by varying the playback speed of this recording.*

<!-- decision-widget: widget-1 -->

<!-- decision-figure: dust-approved.mp4 -->

[![A full cycle of the selected spiral on all five sculptures](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/dust-approved-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/dust-approved.mp4)

*The completed effect in the game. The twelve particles start at different points in the cycle. Each one fades before it returns to the base.*

We now use elapsed real time in the shader. We checked the clock in the game at ×1, ×3, ×6 and on pause. In all four cases it advanced one second per real second. A conveyor next to the sculpture stops when the player pauses the game. The dust continues to move while the player reads the dedication.

We compared the completed effect with the selected row of the study over all 480 frames of one cycle. Before conversion to GIF, the largest difference in any colour channel was two values on a scale of 0 to 255. We kept this effect for the five collectible prints. The three buildable steles retain their original finish.
