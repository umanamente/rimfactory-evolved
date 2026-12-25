# When two wagons should make the same trip

<!-- summary: How several construction wagons divide the building sites among themselves, one trip at a time. -->

We went back to the first version of the river map to see how the wagons divided the work before we tried [service zones](temporary-building-sites.md). The wall still needed 120 steel and the workshop needed 40 steel and four components. At first the dispatch looked familiar. Two wagons took the wall order. The third went to the workshop.

Then a colonist brought 30 steel. This time wagon 01 could take the wood to the barracks on its own bank. Wagon 02 had the shorter trip to the wall and could take 75 steel. That left 15 outstanding. We could see the advantage of letting the fleet reconsider all three jobs together.

<!-- decision-figure: fleet13-queue.png -->

![The original fleet prototype with two wagons assigned to the wall and one to the workshop](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-queue.png?raw=true)
![After the local delivery wagon 01 stays west of the bridge and takes 45 wood to the barracks](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-carry.png?raw=true)

*In this early simulation the coloured bars show the share assigned to each wagon. The last 15 steel are still visible in the list. The times and loads here belong to the prototype.*

We considered a simple rule that would take a site off the list as soon as a wagon was on the way. It would prevent two wagons from bringing the last few steel for a small job. It would also leave one wagon making repeated trips to a very large job while another sat idle.

We decided to keep track of quantities. At the beginning of a calculation we count the loads already promised to sites. For a wagon on the road we start with work nearest its destination and use its delivery radius to decide which orders it can cover. If the load covers an order in full, that request disappears from the next comparison.

We then look at what the parked wagons can supply from where they are. A wagon that the player has left at a site gets a chance to cover nearby work before we send an automatic one across the map.

For the wagons that can travel we estimate how much walking each stop would save. We consider the distance from the existing supplies, the short walk from the proposed stop to the job and the number of loads the bed can hold. We give some extra weight to frames where work has already started. We also allow time for the drive and for getting ready at the site.

<!-- decision-figure: fleet13-two.svg -->

![Two orders for 70 units each, with a wagon at either end of the test map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-two.svg?raw=true)
![An incoming shipment covers the western order and frees wagon 01](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-incoming.svg?raw=true)
![The two wagons share an order for 237 units at the centre of the map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/fleet13-shared.svg?raw=true)

*Three checks from the fleet tests. The lines connect starting positions to the work being supplied. The route finder chooses the actual parking cells later.*

In the third check each wagon had room for two stacks of 75. The first took 150. We deducted that amount, compared the remaining work again and gave the second wagon 87. Both could help at the same site without ordering the last 87 twice.

When two large projects offered similar savings, we wanted the second wagon to try the unserved one first. We reduced the estimated benefit of a further delivery to a partly covered order to 60 per cent. In a test with requests for 25,000 and 50,000 units, the two wagons took 150 each to different sites.

This gives us a practical way to distribute work one trip at a time. The first choice affects all the choices that follow. We can still miss a better combination of trips, especially when a short distance on the map turns out to involve a long detour.
