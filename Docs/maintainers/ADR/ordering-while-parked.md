# Ordering materials while the wagon stays put

<!-- summary: A parked construction wagon orders the materials for the buildings around it. What "Automatic dispatch" and "Auto-fill free slots" do. -->

We wanted to be able to park the first wagon between two rooms under construction and leave it there. As work moved from the walls to the furniture, the list of materials would change several times. There was little reason to make the player edit that list every time a builder finished a wall.

At first we had described the two levels of wagon as manual and automatic. That left a fairly important question open. If the player drove the basic wagon, who would decide what went in the back?

We gave the basic wagon a choice of loading methods. In the first version of the panel we put them on two tabs. On one we could list the materials ourselves, set quantities and change their order. On the other we could tell the wagon which construction work to look at.

<!-- decision-figure: wg-list.png -->

![The first manual loading list, with wood taking the last slot and components waiting for space](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-list.png?raw=true)
![The automatic list for the same example, with components in the last slot and wood waiting](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-auto.png?raw=true)

*The two original layouts with English labels. Switching tabs changes which material gets the fourth slot. In both cases colonists would bring the supplies.*

The automatic list needed a boundary. A new room at the opposite end of the colony could easily consume every free slot. We started with a radius of 12 cells around the parked wagon. The player could reduce it for a small job or extend it to cover several buildings. The slider in the game runs from 4 to 30.

Within that area the wagon looks for blueprints and partially built frames. A blueprint tells us what a new building will cost. Once construction has started, some of the materials may already be in the frame. Other supplies may be on the way. We subtract both from the amount still to order when the game can tell us what is in transit. A forbidden or burning project drops out of the calculation.

<!-- decision-figure: wg-orders.png -->

![The basic wagon choosing silver for a nearby frame with the radius set to fourteen](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-orders.png?raw=true)
![The same order with the blueprint and frame controls visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-options.png?raw=true)
![The order list after we cancelled the frame, with the original steel still in the wagon](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-parked.png?raw=true)

*We put a frame 13 cells from a stationary platform and set the radius to 14. The frame called for 40,000 silver. The wagon set a target of 2,000 for this load. Cancelling the frame cleared the silver target.*

The advanced panel lets us consider frames on their own, for instance when we want builders to finish work already in progress. We also kept three ways of sorting requests. We can favour the hauling a delivery would save, start with the closest work or give smaller outstanding orders a chance to finish first.

A quest monument gave us a useful check on when an order should appear. We placed its marker, parked a wagon beside it and waited. The list stayed empty. The marker held a layout, and several parts of the monument still needed a choice of building material.

We considered reading the layout directly and choosing a suitable material for each part. Then we repeated the check after choosing the materials in the game. The wagon picked up the resulting construction orders on its own. We left that choice with the player.

On a networked wagon the same distinction comes up when we take over the driving. A manual move switches off **Automatic dispatch**. **Auto-fill free slots** can stay on. Once the wagon parks, it can work out a new load for the site we chose.
