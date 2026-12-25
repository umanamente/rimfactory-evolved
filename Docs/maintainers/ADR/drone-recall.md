# Recalling drones from one station, a group or the whole map

<!-- summary: Calling drones home from one station, from a group of stations or from the whole map, and allowing flights again. -->

The original drone controls let us stop launches at a station or bring the drones home across the map. The red and green power symbols on the action bar looked much the same. To recall the drones from a workshop, the player had to check which button affected the workshop and which would also stop work on the farm.

We tried three arrangements with the same four stations. We selected the workshop and the farm together. One allowed flights and the other was already blocked.

<!-- decision-figure: fleet-option0.png -->

![One Drones button opening the two sets of commands](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-option0.png?raw=true)
![The same panel with a second button to recall every drone on the map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-option1.png?raw=true)
![A direct action on the selection and an expandable list of commands](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-option2.png?raw=true)

*Three early layouts, shown with English labels. The mine has a drone at work. The reserve station has no power, although it still permits launches.*

The separate emergency button saved a click when we needed every drone back. For routine work we usually wanted a smaller set of stations. If three hauling stations supplied the same workshop, we would have to select all three again each time we wanted to stop that part of the factory.

We added named groups to the same window. A station can belong to a group and still take a command of its own. That mattered when we wanted to let one station resume work while the other members of the group stayed blocked.

The order of the controls changed once the list could grow. We put **This station** at the bottom, close to the button that opens the window. The command for the entire map sits above it. Groups occupy the remaining space at the top. We also put the station’s own group next to its assignment, so the player can recall that group without finding its name in a long list.

<!-- decision-figure: fleet-a.png -->

![First drawing with green at the upper right](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-a.png?raw=true)
![Red at the upper right](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-b.png?raw=true)
![Green at the upper left](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-c.png?raw=true)
![Red at the upper left, the version chosen for the action bar](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-d.png?raw=true)

*We kept the shape and the two colours of the old controls. We tried both diagonals and reversed the colours on each one. We chose the fourth drawing, with red at the upper left.*

The two colours identify the command. The window shows which stations currently permit launches. We needed that distinction for a selection containing stations in different states.

<!-- decision-figure: fleet-open.png -->

![One selected station with the Logistics shortcut and all three groups in view](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-open.png?raw=true)
![The same station after a map recall followed by permission for Logistics](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-group.png?raw=true)
![Two stations with different assignments and launch permissions](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-mixed.png?raw=true)
![The same two stations assigned to New team with their original permissions](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-both.png?raw=true)
![A long list scrolled down while the selection and map actions remain visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fleet-scroll.png?raw=true)

*The four-station test in RimWorld. For the last view we added sixteen groups. Only the list at the top scrolls.*

We checked what happened to a drone that was already flying. Recall interrupted its task and gave it a job to return home. We then recalled its entire group. Giving the drone a second return job would have made it start the same trip again. We kept a reference to the first job and checked that it survived the group command.

We permitted launches at the individual station while the drone was still on its way back. It continued home. Permission lets a station send a drone out when it has power, an available drone and a job. The returning drone still has to finish its trip.

For the last check we recalled the whole map and then permitted launches for Logistics. Two stations could launch again. The other two stayed blocked. We took one station from each pair and assigned them to a new group. After saving and loading, both belonged to the new group and only one could launch. Changing the assignment had left each station’s orders intact.
