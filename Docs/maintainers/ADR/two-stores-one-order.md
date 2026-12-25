# Filling one order from two digital stores

<!-- summary: A construction wagon with a network link takes one order from several digital storage units and leaves the reserve that you set. -->

A smart port had a single source. With the networked wagons we wanted to draw materials from several stores on the same trip. A colony might keep most of its steel beside the workshops and a smaller supply in the main storeroom. An order for a new building could use some of each.

Our first network panel used an order for 40 steel and four components. The central store held 55 steel. We wanted to leave 40 of those for other work, so the wagon could take 15 there. The industrial store could supply the remaining 25. We wanted to be able to see why the wagon had contacted a second store while the first still had steel.

<!-- decision-figure: wg-network.png -->

![The network prototype showing 15 steel from Central and 25 from Industrial, with a separate delivery of four components](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-network.png?raw=true)

*The first version showed the proposed trip and the deliveries on one panel. The times at the bottom were estimates for the example.*

We put the sources in a list. The wagon starts at the top for each material and moves down when a store runs short. Moving a store up makes it the first place to try. Turning a link off leaves its place in the list intact.

The reserve belongs to the link. With a reserve of nine, the wagon leaves nine units of each material it requests from that source. If a store has only six components, the wagon leaves all six and looks for components farther down the list. Another wagon can have a different agreement with the same store.

We checked the rule in the game with two powered storage units and a Courier. We put 52 steel in each unit, entered a reserve of nine on the first link and left the second at zero. We then asked the empty Courier to keep 95 steel on board.

<!-- decision-figure: wg-Tab_WagonNetwork.png -->

![The Links tab with two active sources in order and a reserve of nine on the first](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-Tab_WagonNetwork.png?raw=true)
![The Supplies tab after the Courier has received two stacks of 75 and 20 steel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/wg-Tab_WagonSupply.png?raw=true)

*The two tabs on the test Courier. We left automatic dispatch off for the whole transfer. The wagon stayed beside the platform.*

The first store supplied 43 and the second supplied 52. The receiver could take up to 30 units at a time. With 73 aboard, the next transfer could fit just two more in the first stack. The last 20 started a second stack. At the end we counted nine steel in the first store and none in the second. Together with the 95 on the Courier that accounted for the original 104.

<!-- decision-widget: widget-1 -->

We had one more quantity to keep track of when two wagons used the same store. A wagon could already be on the road with an order for steel it would collect wirelessly after parking. The steel was still in storage when the dispatcher considered the next wagon.

We gave the dispatcher a working copy of the balances for each planning pass. It deducts outstanding orders first, allowing for any part of an order already on board. Each new assignment uses what remains. The actual stock changes when the receiver takes a delivery.

In a separate planning test two wagons could see a single store with 60 units, a reserve of five and a site asking for 180. Between them the wagons got orders for 55. The store still held all 60 at the end of the calculation.
