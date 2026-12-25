# Why a hopper leaves 75 steel on the floor

<!-- summary: Why a smart hopper or belt leaves a stack that a colonist is coming for, and what the hand sign above it means. -->

A builder was on the way to collect five steel. There were 75 in the stack beside a smart hopper. We wanted to know whether the hopper could take the other 70 while the builder was walking across the map.

We checked the construction job and the reservation separately. The job asked the builder to carry five. In this particular case RimWorld had reserved the entire stack for the job. A machine looking only at the quantity on the floor could remove the builder’s target before the builder arrived.

There are jobs that reserve a smaller quantity. We considered subtracting that quantity and making the rest available to machines. A machine can also move a stack into a building, combine it with another stack or take the entire stack to a different cell. The total amount of steel could stay the same while the object the builder was walking towards disappeared.

We decided to leave the whole stack in place while another job has a claim on it. The machine can look for another source. We check again when it takes the goods, since someone may have claimed them after the first search. When combining stacks we check both the one being moved and the one receiving the goods.

That fixed the missing deliveries. It also left us with a hopper that appeared to be doing nothing beside a perfectly usable stack of steel.

<!-- decision-figure: pickup-person.png -->

![First proposal with a blue pawn symbol next to the stack count](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-person.png?raw=true)
![Second proposal with an open hand above the steel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-proposal.png?raw=true)

*The first two interface studies. Both show 32 wood and 75 steel. The mark applies only to the steel.*

In the first drawing we put a small blue figure beside the number 75. We already had a hand picking up a box on the control that lets colonists use a storage unit. We tried the same hand without the box and moved it above the goods. The actual stack supplied the missing part of the picture, and the number was clear again.

<!-- decision-figure: pickup-box.png -->

![The hand and box from the storage access command](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-box.png?raw=true)
![The separate hand drawn above a stack awaiting pickup](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-hand.png?raw=true)

*The storage command and the final pickup mark. In the game we draw the hand at 70% opacity without flashing.*

We show the hand at close zoom over a visible item that a machine has skipped. We leave the contents of digital storage inside the building. A hand over the roof would give the player no way to tell which item it referred to.

For the tooltip we tried explaining that the stack was reserved. That still left the player to work out who was coming, how much they needed and why the hopper was waiting. We used the name from the job so the wording would work for a colonist, a mech or another kind of carrier.

<!-- decision-figure: pickup-stack.png -->

![Steel stack tooltip naming Lina and the five units she will collect](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-stack.png?raw=true)
![The hopper waiting for Lina to pick up five steel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-machine.png?raw=true)
![The remaining 70 steel after the builder collected five](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-after.png?raw=true)

*The same delivery from three points of view. Hovering over the steel explains what Lina will take. Hovering over the hopper explains the wait. The last frame shows the remaining 70.*

When we have a hauling job with a definite count, we also check how much the carrier can hold and how much is still there. We can say that Lina will take five, or that she will take the entire stack if only five remain. A reservation by itself does not always tell us the amount. In that case we leave the number out.

<!-- decision-figure: pickup-all.png -->

![A whole stack of five awaiting pickup](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-all.png?raw=true)
![An example where the amount to be collected is unknown](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-some.png?raw=true)
![The message while an item is in use](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-use.png?raw=true)
![The message when more than one worker has a claim](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-several.png?raw=true)

*The whole-stack test and three additional cases set up through the game’s reservation system. The pictures show the messages the mod displays for each case.*

A conveyor needed one more adjustment. The item and the machine occupy the same cell. We let the player point at the hand for the item’s message and at the belt for the machine’s message.

<!-- decision-figure: pickup-belt.png -->

![A conveyor explaining why it is waiting for a pickup](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/pickup-belt.png?raw=true)

*The belt during a pickup. We checked a separate case in which the item was already in physical use. The belt waited 49 ticks and resumed when the interaction ended.*

In the repeated construction test Lina arrived on tick 454. She still had the same job, took five steel and left 70 on the floor. The hand disappeared and the remaining steel became available to the hopper without a new order.
