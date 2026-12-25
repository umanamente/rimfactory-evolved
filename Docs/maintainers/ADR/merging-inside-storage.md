# Merging two stacks inside a full store

<!-- summary: A storage unit merges its own incomplete stacks. Colonists and drones no longer carry items from one stack to another inside it. -->

We were checking whether a colonist could [repair a workbench](workbench-repairs.md) when a hauling drone started a succession of jobs in a single tick. Each job involved two industrial components. The pickup point and the destination were inside the same digital storage unit.

The store had **768 stacks in 768 slots**. A stack of 47 components still had room for three more. The game could see that two stacks could be combined, so it offered the drone a hauling job.

<!-- decision-figure: store-Digital.png -->

![Digital storage unit with the stack counter on the front](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/store-Digital.png?raw=true)
![Refrigerated digital storage unit with a snowflake above the counter](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/store-Refrigerated.png?raw=true)

*The two powered stores that handle their own stacks. The figures on these drawings are examples. The store in the test was full.*

We followed one stack through the job log. The drone split off two components, leaving 45 in the store. That stack still occupied its slot. When the drone tried to put the two components back, the store checked whether it could accept a delivery. There was no free slot. The job failed and the next search found another opportunity to merge.

<!-- decision-figure: stack-check.svg -->

![Component counts after twelve failed attempts and two tests inside the store](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/stack-check.svg?raw=true)

*The twelve pickups all happened on tick 47,238,832. The counter follows one source stack. The two internal merges below it come from separate checks of the new behaviour.*

There were twelve splits before the game intervened. Making the drone wait a little longer between jobs would have left the same problem on the next trip. Both stacks were already in the building. We decided to let the store transfer the components directly between them.

The powered store already had a check that ran every 60 ticks. We used that pass to collect its partial stacks. Different buildings run the check on different ticks. We left the game in charge of deciding whether two stacks can combine and how many items will fit.

We tried two cases with the store full. With **47 and 47**, three components moved. The result was 50 and 44. Both slots were still in use. We counted 444 components inside before and after the move, and the one loose component beside the building stayed outside.

With **44 and 6**, all six fitted. The empty stack disappeared, the count fell to 767 and the building accepted a fresh stack. We checked the list used for withdrawals as well as the figure on the front. A port needs to find the remaining stack even when the one it used to draw from has gone.

<!-- decision-figure: inventory-stacks.png -->

![A storage inventory showing separate counts for items and occupied stacks](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/inventory-stacks.png?raw=true)

*The [Items tab](inventory-by-item.md) in a separate inventory test. Combining stacks can change the number of occupied slots without changing the quantity available for a recipe.*

We kept the same restrictions on which items the store can move. It leaves forbidden items and [stacks claimed by another job](the-pickup-hand.md) alone. We cut the power during a check and restored it. The two stacks stayed separate until the powered check ran again.

We also linked two stores in a group. The game could still send a hauler to the other building. It could no longer assign a trip from one stack to another inside the same building, even when we asked for the job directly.

Across two copies of a colony we recorded 1,141 checks and 28 merges. The physical counts agreed with the inventory after every check. No worker received an internal merge job. We then saved a test with two stacks of 47 and reopened it. The first pass combined the components without waiting for a new delivery.
