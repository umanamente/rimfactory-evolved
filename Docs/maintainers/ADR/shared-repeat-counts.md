# Counting repeats across a group of assemblers

<!-- summary: Assemblers of one type can form a group that shares one production queue. A repeat count is divided between them, and a running job stays with its machine. -->

We wanted to be able to edit a production queue from any assembler in a workshop. Copying the settings from one machine to the others saved time when setting up the line. After that, changing the order of two recipes meant making the same edit on every machine or copying the queue again.

We added groups for machines of the same type. A change to the queue on any member applies to the whole group. The player chooses which machines to include, so a second line using the same model of assembler can keep its own orders.

We could put the same recipe on the list twice, with different ingredients allowed each time. The name alone would give a machine two possible matches. The row number would change as soon as someone moved a bill up the list. We gave each order a number that stays with it and used that number to find the corresponding bill on each assembler.

<!-- decision-figure: group-overlay.png -->

![Two selected group members connected by an outline on the workshop floor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/group-overlay.png?raw=true)

*Selecting a member highlights the machines that will be affected by an edit.*

Sharing the list of recipes left one question about quantities. Suppose four assemblers have the same bill to make a component ten times. With a separate counter on each machine, the workshop will make forty components. That is useful when each machine supplies its own production line. If the player needs ten components for a building, adding three assemblers should simply help finish those ten sooner.

We made **Shared repeats** the default and kept the option to count repeats separately. Both modes use the same recipe list. The difference is how much work remains when one machine finishes a cycle.

| Four assemblers | Shared | Separate |
|---|---:|---:|
| Repeats ordered per counter | 10 | 10 |
| Total cycles to complete | 10 | 40 |
| Left after one cycle on each machine | 6 | 36 |

The shared counter decreases when a cycle finishes. That creates a problem near the end of an order. With one repeat left and four machines free, all four could see the same remaining repeat before any of them finished it.

We count the cycles already in progress as reservations. A machine can start only if the remaining count is greater than the number of running cycles on that bill. With five repeats left and two underway, three more can start. With one left and one underway, the other machines have to look for another job.

<!-- decision-figure: groups.png -->

![The Main group with five repeats left and two assemblers already working](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/groups.png?raw=true)

*The group editor shows five remaining repeats of Make component. The two running cycles are included in those five.*

We checked the counting rule by joining two groups while their machines were working. Main had five repeats left, including two in progress. Reserve had four left, including one in progress. The component bills used the same settings. The two advanced component bills differed, so we kept those as separate entries.

To decide which rows could share a counter, we compared the instructions for each bill. Two quantities can be added. Two different ingredient filters raise a question the game cannot answer for the player. Should the combined order accept a material that one workshop had ruled out? We kept both rows whenever combining them would lose such a choice.

<!-- decision-figure: compare-bills.png -->

![Comparing five and four outstanding repeats and the two advanced component orders](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/compare-bills.png?raw=true)
![Preview of the combined queue with nine component repeats and three running cycles](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/merge-preview.png?raw=true)

*The comparison and the resulting queue. The nine remaining components include three in progress, leaving six that have yet to start.*

After saving and reloading, we moved one of the three assemblers into a new group. It took the cycle it was working on with it. We then assigned two of the six unstarted repeats to the new group.

<!-- decision-figure: allocate.png -->

![Allocating two of the six unstarted component cycles to the new group](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/allocate.png?raw=true)
![One running cycle and three remaining repeats in the new group](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/production/split-preview.png?raw=true)

*The new group has three repeats left, including the one already running. The original group keeps six, including its two running cycles.*

The total was still nine. We kept the recipe, ingredients and progress of each running cycle with the machine that had started it. Only the six unstarted repeats were available to divide between the two groups.

We tried removing an order altogether while an assembler was working on it, then saved and reloaded the colony. The order was gone from the list of jobs a machine could start. The assembler still had its own record of the recipe and the materials it had taken. It finished that last cycle once.
