# Keeping supplies on board between jobs

<!-- summary: The Hybrid loading of a construction wagon keeps chosen supplies on board and fills the remaining space for the current site. -->

On the first loading panel we could write a list or let the wagon choose its cargo. We ran into a fairly ordinary case that needed a bit of each. We wanted to keep steel and a few components on the wagon between jobs. At a granite building site we wanted it to use the remaining space for blocks.

We added a third tab called **Hybrid**. We could pin steel and components there, give each a minimum and a maximum, and see how much room was left for the building site. In the example below we had 30 steel on board and a colonist was carrying another 15. The component slot was empty. The two free slots took 150 granite blocks between them.

<!-- decision-figure: wg-hybrid.png -->

![Early hybrid loading panel showing the pinned supplies, expected deliveries and a shortage of space for wood](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-hybrid.png?raw=true)

*The first hybrid prototype. The upper row shows the intended load. The figures below it separate stock on hand from deliveries already on the way.*

The panel worked, but to add one permanent supply to an automatic load we had to know there was a third mode. We tried three simpler ways to start. We could select a material from a list, choose an empty space on a drawing of the bed, or pick a preset for the whole wagon.

<!-- decision-figure: wg-materials.png -->

![The list version with a row for each material to keep](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-materials.png?raw=true)
![The slot version with the first steel stack selected](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-slots.png?raw=true)
![The preset version with a choice of three loading policies](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-presets.png?raw=true)
![The combined design with the four cargo slots above the material list](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-combined.png?raw=true)

*The first three layouts use the same job. The fourth combines the first two. We kept the slots above the list so we could see what a change in quantity would cost in space.*

A row was convenient for entering a number. The row alone gave little indication of what would happen if we increased the steel maximum from 75 to 76. The extra unit needed a second stack. On a four-slot bed with one slot already set aside for components, that left room for just 75 granite blocks.

<!-- decision-widget: widget-1 -->

We reserved space for the maximum even when the wagon was carrying very little steel. Otherwise the wagon could fill the vacant space with granite and have nowhere to put the next delivery of steel. When several pins compete for the same space the wagon considers them in the order shown. The arrows let us put the most important material first.

We also wanted to avoid sending a hauler out for one unit every time a builder used a little steel. The minimum tells the wagon when to start refilling. With a minimum of 42 and a maximum of 45, a stock of 42 can stay where it is. At 41 the wagon asks for four. If the first delivery brings only two, the order stays open for the other two even though the stock has passed 42.

<!-- decision-figure: wg-before.png -->

![The game panel with 37 steel on board and a target of 45](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-before.png?raw=true)
![The same panel after the hauler has delivered eight steel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-after.png?raw=true)

*In the game we started with 37 steel and gave a hauler a stack of 74 to draw from. The hauler took eight and left 66 on the ground.*

A minimum of zero keeps a standing order up to the maximum. We can also leave automatic selection on. A nearby project that needs the pinned material can raise the target within its limit even before the next routine refill. That lets us keep one set of controls for a fixed list, a fully automatic load and any combination in between.
