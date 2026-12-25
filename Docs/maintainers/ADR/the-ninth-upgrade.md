# Pricing construction wagons and their upgrades

<!-- summary: What construction wagons and their upgrades cost, and why upgrades are a good use for a rich colony's surplus. -->

We wanted a colony to be able to build its first construction wagon while hauling materials by hand was still a significant part of the work. A basic wagon can take supplies to a building site without any upgrades. We set the cost of the first standard wagon at **100 steel and two components**.

Later in the game, a colony can accumulate tens of thousands of units of steel and several hundred thousand silver. By then it may have very few construction projects left that need those quantities. We wanted players to have a practical use for the surplus, either by expanding the fleet or by improving a wagon they already used.

We considered six wagons a large fleet for one map. That left only a few purchases over which to increase the cost. We made the second wagon a substantial investment and priced the third for a late-game colony. These are the materials for each additional standard wagon.

| Wagon | Steel | Silver | Components |
|---|---:|---:|---:|
| First | 100 | 0 | 2 |
| Second | 1,500 | 2,000 | 6 |
| Third | 10,000 | 15,000 | 12 |
| Fourth | 25,000 | 40,000 | 20 |
| Fifth | 50,000 | 80,000 | 30 |
| Sixth | 100,000 | 160,000 | 42 |

When the player places a blueprint, we count the wagons already on that map, including other blueprints and unfinished frames. Placing the first three blueprints together therefore gives three different prices. We keep the price with the order through construction. All three chassis count towards the same total. The Courier and Caravan have higher material requirements. Prices stop increasing after the tenth wagon.

At these quantities, delivering the materials becomes a significant part of building the next wagon. We kept the usual construction process so that wagons already in service can deliver supplies to the new site.

<!-- decision-figure: wagon-upgrades.png -->

![A standard construction wagon with four stacks of wood and a restocking target of 300](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/wagons/wagon-upgrades.png?raw=true)

*The supply settings on a standard wagon. The four cargo slots each hold 75 wood. A larger cargo bed lets the same wagon carry more on each trip.*

We considered scaling upgrade prices with the wagon’s original purchase number as well. That would have required keeping track of which wagon had been built first. Two otherwise identical wagons would then need different amounts of steel for the same cargo bed.

We decided to give each part a fixed cost per level. Since the wagon is useful without upgrades, we could make even the first level expensive. Each cargo bed level costs 10,000 steel, 20,000 silver, 24 components, 250 plasteel, three advanced components and 50 gold.

On a standard wagon the first cargo bed upgrade increases capacity from four stacks to six. The second adds a seventh slot and the third adds an eighth. With the wood in the example above, a fully upgraded wagon can carry 600 units in one trip. The steel alone for the first upgrade would also be enough to build a third wagon. The choice depends in part on whether the colony needs larger deliveries to one site or separate wagons working at different sites.

The first version of the upgrade system allowed eight levels per construction wagon. Each level counted towards the same total, regardless of which part it improved. A level of steering used one slot, as did a larger cargo bed or an engine upgrade.

<!-- decision-figure: wagons.png -->

![Early artwork for the short and long construction wagon chassis](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/wagons/concepts/chassis.png?raw=true)

*Early designs for the three chassis. Their different lengths and cargo arrangements led to different requirements for steering, capacity and access to storage.*

The upgrade panel showed the number of installed levels and the number waiting for a builder.

**Installed 0/8 · Queued 0**

*The old counter combined all parts in one total. The panel counted queued levels when deciding whether to accept another order.*

The shared limit became more restrictive as we added equipment. For example, a standard wagon could have three engine levels, three fuel system levels and two levels of terrain tyres. With all eight levels installed, the player could no longer improve the cargo bed or steering on that wagon.

Adding a road cutter or a construction drone bay increased the number of available upgrades without increasing the number a player could install. A colony that had already improved its wagons could have the research and materials for the new equipment and still be unable to fit it.

<!-- decision-figure: drive.gif -->

![A construction wagon on the move in a demonstration colony](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/wagons/wagon-drive.gif?raw=true)

*A standard wagon in the demonstration colony. Improving its steering changes which turns it can make. The space available for cargo is a separate property of the vehicle.*

We wanted players to be able to fully equip a wagon they had already built. We decided to keep a maximum level for each part on each chassis and remove the limit on their combined total.

The standard wagon supports three cargo bed levels and three steering levels. The Courier and Caravan each support two cargo bed levels and four steering levels. Their fourth steering level adds an articulated joint for tight turns. Only these two models can receive materials from a digital storage network.

<!-- decision-figure: platform.png -->

![The short platform](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/platform.png?raw=true)
![The Courier](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/courier.png?raw=true)
![The long Caravan chassis](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/caravan.png?raw=true)

*The finished construction wagon, Courier and Caravan. The chassis determines which parts are available and how far each one can be upgraded.*

The change affected two checks. The upgrade panel now counts installed and queued levels of the selected part. When a builder completes the order, the game checks the part’s limit and research requirements again. We removed the shared limit from both checks and updated the counter.

We tested the change on a copy of a save containing a Caravan with eight installed levels and room for another cargo bed level. The test checked that the wagon could accept the order, added it to the queue and supplied the materials directly to the construction frame. This let us verify the installation without waiting for deliveries.

**Installed 9 · Queued 0**

The ninth level installed successfully and the queue cleared. We also checked that the game still refused an order for a part already at its own maximum level.
