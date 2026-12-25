# What to put in the food processor’s kettle

<!-- summary: What the food processor shows in its kettle: hops boiling into wort for beer, also when the power fails in the middle of an order. -->

Before choosing a design for the food processor, we checked which recipes it could actually run. The industrial cooker and the larger auto-cookers already prepared meals. On a test map without extra cooking mods the food processor had just one recipe. It boiled hops to make wort.

One order used 25 hops and produced five units of wort. We had to run it twice to supply the smallest batch in the [fermenting tank](fermenter-window.md). That gave us a complete process to illustrate. The processor turned 50 hops into ten units of wort, and the tank turned the wort into ten bottles of beer.

<!-- decision-figure: processor-old.png -->

![The original square food processor with a sack and a stalk on the lid](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-old.png?raw=true)
![The mint green kettle with its empty bowl and stationary paddle](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-case.png?raw=true)

*The original food processor and the replacement at rest. Both fit the same two-by-two footprint.*

We still wanted to allow for recipes added by other mods. The compatibility work included recipes for flour, seasonings and processed vegetables. Some of those operations were closer to grinding or mixing than to boiling hops. We tried four different mechanisms.

<!-- decision-figure: processor-A-idle.svg -->

![A · Open kettle at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-A-idle.svg?raw=true)
![A · Open kettle in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-A-working.svg?raw=true)
![B · Hopper and rollers at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-B-idle.svg?raw=true)
![B · Hopper and rollers in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-B-working.svg?raw=true)
![C · Separate grinding and mixing bowls at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-C-idle.svg?raw=true)
![C · Separate grinding and mixing bowls in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-C-working.svg?raw=true)
![D · Horizontal screw at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-D-idle.svg?raw=true)
![D · Horizontal screw in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/processor-D-working.svg?raw=true)

*A uses a paddle in a single kettle. B feeds rollers above a window into the liquid. C has a grinding bowl on the left and a mixing bowl on the right. D moves the ingredients along a horizontal screw.*

We chose the kettle in A. It had a large open bowl, and we could show it starting, mixing and stopping with one rotating part. For wort we kept the two little hop cones from the drawing. They move with the liquid as the paddle turns.

The first suggestion for other recipes was to replace the hops with the pictures of the actual ingredients. An ingredient icon can include a box, a bag or a whole stack of goods. Putting that picture in the liquid would make the packaging go round the bowl as well.

We kept the hop cones as part of the wort animation. For other recipes we used a lighter mixture and moved the ingredient pictures to the panel on the front of the machine. This also left room to show two different ingredients at once.

<!-- decision-figure: processor-hops.png -->

![Eight positions of the paddle in amber wort with hop cones](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-hops.png?raw=true)
![The same paddle turning in the lighter mixture used for other recipes](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-corn.png?raw=true)

*Frames from the two bowl animations. The second batch uses corn. Its ingredient picture appears on the front panel, outside this close-up.*

We check what the machine has actually loaded. A recipe can accept several kinds of produce, so the list of allowed ingredients alone would tell us very little about the current batch. We take up to two different usable icons, keep their proportions and apply their usual game colours. Two stacks with the same picture occupy one space. If an icon is missing or the game returns a placeholder, we skip it.

<!-- decision-figure: processor-run.mp4 -->

[![Five food processors with an empty kettle, wort, two ingredients, no usable icons and one ingredient](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-run-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/processor-run.mp4)

*The five cases in the game, from left to right. The first kettle is idle. The second is making wort. The remaining three use test recipes with corn and berries, no usable picture, and berries alone.*

<!-- decision-figure: processor-parts.png -->

![The kettle, hop cone, paddle, dial and lamp elements used by the animation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-parts.png?raw=true)
![A finished batch placed beside the processor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-finished.png?raw=true)

*The parts used by the shader and the machine after delivery. The wort on the floor is the product of the recipe.*

The two orders for one batch of beer also gave us a way to check the motor. The assembler normally looks for ingredients again within 60 ticks. When another order is pending and the machine still has power, we keep the drive running through that interval. If nothing loads, the kettle returns to its idle drawing.

A power cut during an order is a different case. The ingredients have already been taken. We leave the mixture visible, stop the paddle and subtract the interruption from its running time when power returns. It resumes from the angle at which it stopped.

<!-- decision-figure: processor-mid.png -->

![Five food processors at the middle camera distance](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/processor-mid.png?raw=true)

*The same five cases at a more usual playing distance. The colour of the mixture remains visible even when the two ingredient pictures are difficult to distinguish.*
