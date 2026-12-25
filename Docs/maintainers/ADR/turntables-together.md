# Editing three turntables with different connections

<!-- summary: Changing the priorities and filters of several turntables at once, even when their connections differ. -->

We selected two surface turntables and an underground one. All three had a belt on the east side. The first two could send goods east. The third received goods from the east.

We wanted to raise the priority of the two exits in one operation. We also wanted to go back to the second table and change its priority again without losing the selection. Our [routing rules](one-turntable.md) already dealt with the goods. We still had to decide how to show the three connections in one window.

<!-- decision-figure: rotor-sorting.gif -->

![A turntable sending goods to different sides of the junction](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/conveyors/sorting.gif?raw=true)

*A single junction in operation. The rollers turn with each transfer. An exit setting belongs to a side of the housing and stays there when the rollers turn.*

<!-- decision-figure: ux10-forms0.png -->

![One shared diagram with the selected side on the right](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-forms0.png?raw=true)
![A separate row of controls for each compass direction](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-forms1.png?raw=true)
![Three diagrams with a choice between a single table and the whole group](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-forms2.png?raw=true)

*The original three layouts reopened with English labels. Each uses the same example with an assembly line, a smelter and a sorting line.*

In the first version we put a turntable in the middle of four direction cells. Clicking an exit opened its settings alongside the diagram. The second version used four rows. It let us compare settings in a list, but we had to read the compass directions to relate them to the map.

The third version gave every table its own diagram. It made the differences easy to see with three tables. Every additional table would need another diagram. We kept the single diagram from the first version and the choice of which table to edit from the third.

We also wanted to compare priorities without opening each exit in turn. We tried four sets of numbers, two sets of arrows and a combination of the two.

<!-- decision-figure: ux10-ranks0.png -->

![Seven alternatives for showing four priority levels](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-ranks0.png?raw=true)
![A combined design with numbered arrows on the diagram and a priority menu alongside it](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/ux10-last0.png?raw=true)

*Early priority symbols and the combined prototype. At this point the normal priority had acquired a dot, but selecting a new value still required opening a menu.*

We chose the last set and replaced the sideways arrow for Normal with a white dot. Low got a blue down arrow, High a yellow up arrow and Very high two red up arrows. We kept the numbers from 1 to 4. In the game we put the same four choices in a row of buttons.

<!-- decision-figure: bulk-01-single.png -->

![A single table with its exits shown on the diagram](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-01-single.png?raw=true)
![The four priority buttons for the eastern exit](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-02-priority.png?raw=true)
![The storage filter available to copy from a nearby shelf](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-03b-copy-menu.png?raw=true)

*The first table in the game. We copied a filter from a shelf that accepted steel and checked that the exit accepted steel and rejected wood.*

We set the first eastern exit to 4 and left the second at 2. In the group view we could see both values on the east side. Selecting 3 changed both exits to High. We switched to the second table in the same window and put its exit back to 2. The third connection remained an input throughout.

We closed the second exit and went back to the group. Now one of the two exits was open. We clicked Open for the group. The second exit reopened at 2 and the first stayed at 3.

<!-- decision-figure: bulk-04-group-mixed.png -->

![Two eastern exits at priorities 4 and 2, plus one input](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-04-group-mixed.png?raw=true)
![Only the second table selected inside the routing window](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-05-group-individual.png?raw=true)
![The group after closing the second exit](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-06-group-mixed-open.png?raw=true)
![Both exits open again at their individual priorities](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-08-group-final.png?raw=true)

*The same three tables throughout the test. The selector above the diagram changes which settings the player is editing.*

The item filter needed a different rule. We kept RimWorld’s filter window. Players already knew how to set categories and individual exceptions there, and we could avoid maintaining a second filter editor. For one exit the window edits that exit directly. For a group, clearing the list as the first step in making a new filter could erase several working filters before the player finished.

<!-- decision-figure: bulk-03-filter-single.png -->

![RimWorld’s item filter attached to a single exit](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-03-filter-single.png?raw=true)
![A draft filter for the two eligible exits with an Apply button](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/bulk-07-filter-group.png?raw=true)

*The single exit and the group. The group works on a temporary copy until the player applies it.*

We cleared the group list and checked that the first table still accepted steel. We then allowed everything except steel and applied the filter. Both eastern exits rejected steel. We saved the map and loaded it again. The two exits still had priorities 3 and 2, and the underground table still took deliveries from the east.
