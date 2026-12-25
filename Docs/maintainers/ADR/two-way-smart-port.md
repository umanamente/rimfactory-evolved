# Deliveries and withdrawals through one smart port

<!-- summary: One smart port can bring items out for colonists and machines and take deliveries in at the same time. -->

We first used the smart port to shorten a colonist’s walk to storage. If a colonist needed an ingredient, the port could bring it out near the workbench. We then needed a way for a stationary machine beside the same port to get its ingredients.

A colonist has to walk to the pickup point and collect a real stack. An assembler already has a defined area from which it can take materials. We considered putting each request on the port’s tray and letting the assembler pick it up on its next check. That would occupy the tray between the two operations. Another machine could also see the stack during that interval.

<!-- decision-figure: duplex-link.png -->

![Selecting the digital storage unit linked to an advanced port](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/storage/link-storage.png?raw=true)

*The port has one link to a storage unit. Several ports can point to the same unit.*

We let the assembler look directly into the linked store when the port is within its input area. At the time of the withdrawal we check the link, power and the available quantity again. The item goes from the store to the machine in one operation.

That made the transfer difficult to see. The amount in storage went down and the machine started working, but nothing appeared at the port. We used the picture of the item to draw it coming out of the port and moving towards the machine. The drawing has no stack of its own for another machine to pick up.

<!-- decision-figure: duplex-intake.mp4 -->

[![Two mechanical arms and colonists taking goods through one advanced port](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/duplex-intake-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/duplex-intake.mp4)

*The first machine pickup test, played at a quarter of the original speed. The arms can collect materials while the tray is occupied by a colonist’s order.*

We tested two machines requesting the same stack of 16. One took a single unit and the other received the remaining 15. When a colonist had already reserved part of a stack, we took the more conservative approach and skipped that whole stack for machine requests. Other stock in the same store remained available. We also checked a machine with two ports in reach. A second route to the same shelf had been enough to make the same ingredients appear in two searches, so we count each source only once.

The next step was to let a colonist carrying goods into the workshop use the same port for a delivery. We kept the usual storage search. The game chooses the destination and reserves space there. We then compare the walk to that store with the walk to its available ports, using the regions the colonist would have to cross.

<!-- decision-figure: duplex-settings.png -->

![The digital storage window listing several linked ports on the same store](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/storage/port-settings.png?raw=true)

*Three advanced ports and a pusher linked to one store. Each advanced port has its own settings for accepting deliveries and supplying machines.*

If a port shortens the trip, the colonist can stop there. The goods go straight into the chosen store. We draw the incoming item sinking into the port. **Accept deliveries** and **Supply machines** are separate switches, so a workshop can use either direction or both. When we cut power to the port during a delivery, the colonist continued to the original store.

<!-- decision-figure: duplex-both.mp4 -->

[![Colonists delivering and collecting goods while two arms draw from the same port](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/duplex-both-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/duplex-both.mp4)

*The combined test at one third of the original speed. Four colonists and two mechanical arms use one port.*

Two deliveries could finish on the same tick. That exposed two errors in the storage code. A newly arrived stack could count twice, and two deliveries could both use the last free slot. We corrected the incoming count and checked capacity again when the goods arrived. In the repeat test one delivery filled the last slot and the other load stayed on the ground.

For the last check we used the same material in both directions. A colonist had five units of gold waiting for pickup. Another delivery brought in twelve more. The colonist collected the original five and the arms took the twelve that had just arrived. We could keep one port for all three jobs without making the machines wait for the tray to clear.

We also saw what happened when an arm left its load on an ordinary floor cell. A free colonist picked it up and carried it back through the same port. The port had handled both trips correctly. To keep a delivery beside a machine until it could use it, we needed a separate hauling rule at the point where the arm put the goods down.
