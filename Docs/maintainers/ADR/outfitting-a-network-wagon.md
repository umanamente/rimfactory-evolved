# Clearing a road, returning spare steel and refuelling

<!-- summary: Extra equipment of construction wagons: a cutter for trees in the way, returning unused materials, and refueling from storage. -->

Once we had [stopped wagons from driving through trees](parking-on-blueprints.md), a single oak could close the only passage to a building site. Out in the open we could usually go round it. In a narrow passage the alternatives were to wait for a colonist to cut it down or to give the wagon a cutter of its own.

We made the road cutter an optional part on all three chassis. It starts switched off. With it switched on, we include the time needed to fell the tree in the cost of a route. That gave us a useful check on the design. On open ground the wagon took the quicker detour and left the oak standing.

<!-- decision-figure: bay14-cut.mp4 -->

[![A loaded wagon finishing a cut and continuing through a narrow passage](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-cut-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/bay14-cut.mp4)

*We saved during a cut, loaded the game and recorded the rest of the trip. The wagon had to clear the oak to get through.*

We tried counting the wood as a check that loading a save could never give us a second harvest. The first test expected 46 wood. It found 49. The oak had left a stump, which gave us another three when the wagon cleared the cell. We included the stump in the check and verified that the combined yield appeared once.

We kept planted trees, trees in growing zones and trees marked for extraction out of the cutter’s route. The wagon checks the tree again before collecting the wood. A colonist might have reserved it since the route was calculated.

At the building site we had a different use for a networked wagon. We could already bring steel in from [one or more digital stores](two-stores-one-order.md). We wanted haulers to be able to leave spare materials on the same wagon for the return trip through the network.

We added a two-way gateway and tried allowing steel in both directions. The receiver could fill an order for 50 steel and the sender could immediately see 50 steel ready to go back. We needed to know how much of the stack the wagon was meant to keep.

<!-- decision-figure: bay14-gateway.png -->

![The advanced Links panel on a Caravan with the two-way gateway installed](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bay14-gateway.png?raw=true)

*The gateway adds outgoing filters, a limit on the space for incoming haulers and a way to release surplus received from the network. This test Caravan has no stores connected yet.*

We recorded the amount supplied by the network for each material. We kept enough to cover that amount, the present order and the pinned minimum, taking the largest of the three. When we added 25 steel by hand to a delivery of 50, the gateway could send 25 to another store and leave the original 50 in place. We repeated the test with an unavailable store and with cargo reserved by a colonist. The wagon kept the material until the transfer was possible.

<!-- decision-widget: widget-1 -->

The last addition was network refuelling. An empty wagon could be sitting beside a finished project with plenty of chemfuel in a linked store and no one nearby to fill the tank. We made fuel go straight into the tank so it could arrive even when every cargo slot was occupied.

In the test the first store supplied all but two units of fuel and kept its reserve of ten. The second supplied the last two and had 16 left. We then used half a unit from the full tank. A second check left both stores unchanged. We wait until a whole unit will fit before taking it.

The receiver, gateway and refuelling equipment use the same list of stores. A link set up only for sending materials out cannot supply fuel, and disabling automatic refuelling on the tank still stops the wagon from drawing it.
