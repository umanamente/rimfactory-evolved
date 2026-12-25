# One turntable for merging and splitting belts

<!-- summary: One turntable merges, splits and sorts belts. Each side has its own direction, priority and item filter. -->

We first needed a way to feed several conveyors into one line. The reverse arrangement came up at the same time. A single line carrying mixed products had to supply several destinations.

We could have made a merger and a splitter as separate buildings. That left a third layout to account for. Two lines could bring goods to the same junction, with steel going out on one side and wood on another. All three arrangements fit in one cell if each side of the junction can have its own role.

<!-- decision-figure: rotor-studies.mp4 -->

[![Three original junction mechanisms sorting steel and wood at a four-way crossing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/rotor-studies-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/rotor-studies.mp4)

*The original design study, recorded again from the interactive prototype. From top to bottom, a turntable, side gates and an enclosed junction. In all three rows goods arrive from the left and above. Steel goes right and wood goes down.*

We chose the turntable. Its centre is a short section of belt. When a load comes in from the left and leaves at the bottom, the rollers turn through a quarter turn with the load. In the enclosed version the arrow on the lid had to explain what was happening to the goods underneath.

We separated the moving section from the housing. The base and the connections stay aligned with the neighbouring belts while the centre turns. The construction menu needs a complete picture even when there are no neighbours, so we kept a separate drawing for the button.

<!-- decision-figure: rotor-icon.png -->

![Complete turntable shown in the construction menu](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/rotor-icon.png?raw=true)
![Fixed housing with a circular recess](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/rotor-base.png?raw=true)
![Roller assembly that turns inside the housing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/rotor-top.png?raw=true)

*The menu icon, the fixed base and the rotating part, shown separately.*

The next question was how to choose an exit when more than one belt could take the same item. For example, we might want to supply two workshops with steel and send the surplus to storage. If the first workshop stops taking steel, the second can still use it. Storage should get the steel only when both workshops have enough.

We gave each output an item filter and one of four priorities. The turntable checks the open exits at the highest priority first. It skips an exit if the filter excludes the item or the next belt cannot accept it. If no exit at that level works, it tries the next level down.

<!-- decision-figure: rotor-sorting.gif -->

![A working turntable distributing goods between connected conveyors](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/conveyors/sorting.gif?raw=true)

*The junction in the game. The roller assembly turns inside the same housing for each transfer.*

We kept track of the last exit used. At each priority the turntable checks the four sides in counterclockwise order, starting one side past that exit. This puts the previous destination last among exits of the same priority. With both workshops at High and both belts clear, the workshops take turns. If one belt is full, the other can take consecutive loads.

<!-- decision-figure: rotor-setup.png -->

![Routing window with an input on the west and three outputs of different priorities](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/conveyors/turntable.png?raw=true)

*The routing window. The western belt feeds the turntable. The eastern output has first choice, followed by the northern and then the southern output.*

In the first interface studies we had to compare settings for as many as four sides. We put the priority directly on each side of the diagram. A blue down arrow means Low, a white dot means Normal, a yellow up arrow means High and two red arrows mean Very high. We also kept the numbers, so the order is visible without relying on colour.

<!-- decision-figure: rotor-filter.png -->

![The standard item filter open over the turntable diagram](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/conveyors/direction-filter.png?raw=true)

*Editing the filter for one output. The selected side remains visible behind the list.*

We used RimWorld’s standard item filter for the detailed list. It already handled categories and individual exceptions, and a second editor would have needed the same maintenance. When several turntables are selected, the player can change a common setting or pick one table to adjust. Adding a branch to an existing line only requires changing the connections and the rules for that side.
