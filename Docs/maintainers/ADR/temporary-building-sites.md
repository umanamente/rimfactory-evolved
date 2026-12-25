# Why we dropped service zones for construction wagons

<!-- summary: Why construction wagons have a delivery radius around them instead of service zones on the map. -->

We had three wagons, two stores and a bridge. On the far bank of the river we were building a wall and a workshop. On the near bank we needed wood for a barracks. We used this little map to try out a way of telling each wagon which part of the colony to supply.

In the zone editor we drew two service areas. The northern one covered the wall. The southern one covered both the workshop and the barracks, with the river running through the middle. Wagon 01 served the north, 03 served the south and 02 could go anywhere.

<!-- decision-figure: fleet13-north.png -->

![The northern area includes the wall and assigns it to wagon 01](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-north.png?raw=true)
![The southern area includes the workshop and barracks on opposite banks](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-south.png?raw=true)

*The original zone editor with English labels. We could drag a rectangle on the map or select a project by name. The buttons below the map assigned wagons to the area.*

We let a wagon cross the boundary of another zone on the way to work. The boundary decided which orders it could accept. If we had also used it to restrict travel, we would have had to include the approaches to the bridge in every area that needed a crossing.

There was a separate priority control for each building site. We could give the wall the highest priority, leave the workshop at normal priority and pause deliveries to the barracks. That gave us quite precise control over a map with three jobs.

Then we tried changing the amount still needed at the wall. The first order was for 120 steel. Wagons 01 and 02 split it between them, while 03 took the workshop order. We had a colonist bring 30 steel to the wall and asked the prototype to assign the wagons again.

<!-- decision-figure: fleet13-territories.png -->

![The wall order is split between 01 and 02 while 03 supplies the workshop](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-territories.png?raw=true)
![After a delivery of 30 steel the unrestricted wagon takes the order for the barracks](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet13-zones-carry.png?raw=true)

*The same map before and after the delivery. Wagon 01 stays on the wall order. Wagon 02 is free to collect wood for the barracks.*

The zone worked exactly as we had drawn it. What gave us trouble was deciding how long the drawing would be useful. Once the wall was finished, wagon 01 would have no work in the north. The workshop might still need components and we might have started another room right beside it.

A colony can have dozens of these small projects at once. A few sections of floor go down, a wall is extended and a machine gets a foundation. Each has a short list of materials. Many of the orders disappear before a wagon could make a second trip. Keeping the areas up to date would mean editing them as often as we changed the construction plans.

We dropped the zone editor and the separate site priorities from automatic dispatch. We kept the delivery radius of each wagon. It moves with the vehicle and describes how much work a single stop can cover. When the work changes, the fleet can [compare the stops again](sharing-the-hauling.md).

For a job we want to supervise ourselves, we can still park a wagon beside it and leave automatic ordering on. That gives us a way to keep supplies at one site for as long as we need them.
