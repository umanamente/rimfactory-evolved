# Linking a port to a store that is still on the plan

<!-- summary: An I/O port can be linked to a storage unit that is not built yet. The link stays until both are finished. -->

Once we could [set a storage filter during construction](storage-under-construction.md), we tried laying out the ports at the same time. We placed a digital storage unit and an archival unit on the map. Both were still blueprints. We wanted to choose which store a port would serve before deciding which building the colonists should finish first.

A port normally keeps a reference to the building it serves. A blueprint has a position and a size, but it has no inventory and cannot accept anything. Waiting for a working building before we allowed the choice would have forced the player to come back to each port later.

We let the player select a planned store from the same list as a finished one, or click it directly on the map. We kept the construction stage visible in the list. Two identical buildings next to one another still had to be distinguishable.

<!-- decision-figure: link-list.png -->

![Choosing between the digital and archival storage blueprints](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-list.png?raw=true)
![The planned port set to take goods from the archival storage unit](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-plan.png?raw=true)
![The same port under construction, now sending goods to digital storage](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-frame.png?raw=true)
![The digital storage blueprint listing the three ports assigned to it](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-overview.png?raw=true)

*The dashed lines show future connections. The last view lists three ports against the same store, including one already under construction.*

For the first test we set a port to take goods from the archive. After the first materials arrived, we changed it to send goods to the digital store instead. We left the window open during delivery. The line on the map had to move to the other building and the old store had to lose the assignment.

We configured a second port to withdraw industrial components from the digital store. We set a limit of seven and marked the goods it supplied as forbidden so a colonist would leave them on the tray for the machine beside it.

<!-- decision-figure: link-limit.png -->

![The second port set to draw from storage with a maximum of seven items](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-limit.png?raw=true)
![The standard item filter opened from the output controls](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-filter.png?raw=true)

*The limit and the item filter on the second blueprint. We opened the game’s item filter from the panel and set the allowed item through the test script.*

We built the intake port first. Its destination was still a drawing on the ground. Registering the port as an ordinary hauling destination at that point would have invited colonists to bring it goods it had nowhere to send.

We kept the assignment and left the port out of the active storage network. The panel said it was waiting for construction. We placed 13 components on the tray and checked that the port left them there.

<!-- decision-figure: link-wait.png -->

![The completed intake waiting for the planned storage unit](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-wait.png?raw=true)
![The intake linked to the finished digital storage unit](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-start.png?raw=true)
![Seven components on the output and six left inside the store](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/link-seven.png?raw=true)

*The intake waited through a save and reload. The test recorded thirteen components entering storage, seven on the output tray and six left inside. The seven on the tray were marked forbidden.*

There was still a problem with identifying the destination. The blueprint disappears when it becomes a frame. If a builder fails, that frame can turn back into a blueprint. Saving only the cell would survive both changes, but it would also bind the port to a completely different building placed there after a cancellation.

We followed each replacement made by the construction job. A failed attempt passed the assignment back to the new blueprint. Cancelling the order cleared it. We tested that by cancelling a frame and starting another store on the same cell. The new building had no connection to the port.

We also reversed the construction order and finished the archive before its pusher. The pusher picked up its assignment when it was built. In both orders we could lay out the line in one pass and leave the timing of the deliveries to the builders.
