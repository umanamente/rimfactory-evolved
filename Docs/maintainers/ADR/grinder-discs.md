# Keeping the grinder turning between orders

<!-- summary: The new look of the automatic meat grinder. Its discs keep turning between orders and coast to a stop when the work is done. -->

The original meat grinder had a square housing with a blade visible through the top. We could recognise it in the construction menu, but on the workshop floor we wanted to be able to tell whether it was working. We had already redrawn the automatic cookers. We used the same colours and controls for the first set of grinder designs.

<!-- decision-figure: mincer-old.png -->

![Original meat grinder with one blade in a square housing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/mincer-old.png?raw=true)
![The new housing with the two cutting discs at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/mincer-case.png?raw=true)

*The original drawing and the idle texture used in the new version. The grinder occupies two by two cells.*

We drew each proposal twice, once empty and once with meat going through it. We then reduced all eight drawings to the sizes we had measured at two camera distances. At the larger size it was easy to see the individual teeth on the rollers. Farther out, the shape of the opening and the amount of colour that changed when a job started made more difference.

<!-- decision-figure: mincer-A-idle.svg -->

![A · Twin rollers at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-A-idle.svg?raw=true)
![A · Twin rollers in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-A-working.svg?raw=true)
![B · Round feed opening at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-B-idle.svg?raw=true)
![B · Round feed opening in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-B-working.svg?raw=true)
![C · Enclosed cutting discs at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-C-idle.svg?raw=true)
![C · Enclosed cutting discs in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-C-working.svg?raw=true)
![D · Side feed conveyor at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-D-idle.svg?raw=true)
![D · Side feed conveyor in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/mincer-D-working.svg?raw=true)

*A has two toothed rollers. B has a round feed opening and a mincing plate at the front. C has two discs under glass. D feeds the cutters from a short belt on the left.*

We chose C. The cream surround, red lower panel and controls on the right were already familiar from the cookers. The two discs occupied most of the window. There was enough room to show the cutting action there and still have a separate indicator for the progress of the order.

We kept that housing for three animation tests. In C1 the discs turned towards one another under a blue light. In C2 a piece of meat passed between them and smaller pieces came out. C3 accelerated the discs in short bursts so that each portion was cut separately.

<!-- decision-figure: mincer-tests.mp4 -->

[![Three animation studies using the same two-disc housing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/mincer-tests-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/mincer-tests.mp4)

*The three original motion studies. C1 is on the left, C2 in the middle and C3 on the right. Watch the feed between the two discs.*

We chose the continuous feed in C2. That raised a timing question. The machine processes one carcass at a time. If it finishes one and immediately looks for the next, should the motor stop while the assembler changes orders?

In the game test there were 30 ticks between the two jobs. At working speed a disc makes a complete turn in 72 ticks. In the time it took to change jobs the disc could turn another **150 degrees**. Starting the animation over for the next carcass would have been visible even during that short interval.

<!-- decision-figure: mincer-work.png -->

![The housing and discs during a cutting pass](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/mincer-work.png?raw=true)
![The cutting disc, meat, cut piece, reflections, lamp and progress display used by the shader](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/mincer-parts.png?raw=true)

*One frame from the game and the moving parts drawn separately. The shader uses the same disc drawing on both shafts.*

We gave the motor its own start time. Calling it again while it is already running leaves that time alone. The progress bar takes its value from the work left on the current order, so it can start again at zero without affecting either shaft.

<!-- decision-figure: mincer-gap.gif -->

![The end of the first job and the start of the second with the discs still moving](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/production/grinder.gif?raw=true)

*The change of order. The bar fills, the feed clears briefly and a new piece appears. The light stays on and the discs continue to turn.*

When there is no more work, the discs coast to a stop over 48 ticks. If the grinder loses power, we clear the running display. We also check for an active order when a saved game loads, since the motor may have started before the save was made.

<!-- decision-figure: mincer-run.mp4 -->

[![Full game recording of the two consecutive jobs from the idle state to shutdown](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/mincer-run-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/mincer-run.mp4)

*The complete 19-second recording. The stop at the end of the second order can be compared with the short interval between the two.*
