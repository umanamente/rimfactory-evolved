# Copying an order once or sharing it with a whole row

<!-- summary: The same paste can affect a single drill or a group outside the selection. We needed the player to be able to see which machines would change. -->

The first time we set up a row of identical machines, we usually want to copy everything the next machine can use. Later the same shortcut becomes inconvenient. A drill may already have its power adjusted to suit the local supply and its output aimed at a particular belt. A change to the mining order should be possible without checking all those settings again.

![A plasma drill](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/drill-PlasmaPreview.png?raw=true)

*A plasma drill. Its choice of recipe, power settings and destination for the product can be copied separately.*

We left the full operation on the left mouse button. Right-clicking either command offers shortcuts for individual sections and **Choose settings...** for a combination. We built the menu from what the source actually provides. An assembler can supply bills. A storage device can supply a filter or display choices. Each destination also checks which parts it can accept.

Choosing **Bill queue** at the source puts just the orders on the clipboard. We can then paste normally down the row. Choosing it at the destination has a different use. We can keep a full copy and still paste **Production and power** on the next machine. **Append bills to existing queue** keeps the work already on the list ahead of the incoming orders.

We made the same distinction between settings and places on the map. Two machines can have the same production limits and count stock in different zones. A change to a storage display can leave its pickup filter alone.

We tried changing a copied bill after the paste. Suppose two assemblers can make the same product from several materials. We restrict the second one to steel. If the two bills still refer to the same ingredient list, that one edit can change what the first assembler is willing to take. We gave the copy its own filter and checked that the original choices stayed put.

There are also workshops where the player wants every subsequent change to reach all the machines. That is the purpose of a [group with a shared queue](shared-repeat-counts.md). It gives a paste a consequence that the usual selection outline can miss.

<!-- decision-widget: group -->

| Action | Drill A | Drill B | Drill C |
| --- | --- | --- | --- |
| Paste A’s queue into independent B | Original | Copy | Own queue |
| Edit the copy on B | Original | Edited | Own queue |
| Edit B when it shares a queue with C | Original | Edited | Same edit |

<!-- /decision-widget -->

We ask for confirmation when replacing a queue would affect group members outside the selection. We checked the simpler case in game by copying only the queue with the right mouse button, pasting with the left and editing the two orders independently.

This made the way a machine joins a group important. Our first window could collect all free machines of one type. It could also include future machines of that type as soon as the player built them. A new drill picked up the existing orders immediately.

That was convenient while every drill supplied the same workshop. It also meant that a decision made when setting up the first workshop could decide what a drill built much later would produce. Even the option to collect all free drills could pick up a machine on the other side of the map with a queue of its own.

We removed both switches. Creating a group now uses the machines we explicitly choose. A newly built machine starts independently. We still wanted a short way to extend a line by one device, so we used the position of the new building to suggest a group.

We check the cells along the full length of each side. A compatible machine in the player’s colony can suggest its group once, even if the two buildings share several cells along the edge. Touching at a corner gives the player the ordinary command. A drill between two rows can offer both group names. Choosing one leaves the other row alone.

<details>
<summary>How the group command acquired its own icon</summary>

The first button we used for this was the red and green power symbol from the drone controls. On a drill it looked like another switch. We drew six alternatives and checked how much detail survived on a 75-pixel button.

![The first two drawings put the machines inside a selection · 1](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/machine-groups/command-study-01.png?raw=true)
![The first two drawings put the machines inside a selection · 2](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/machine-groups/command-study-02.png?raw=true)
![The first two drawings put the machines inside a selection · 3](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/machine-groups/command-study-03.png?raw=true)

*The first two drawings put the machines inside a selection. The third joined them like devices on a local network.*

![We also tried a bracket, two converging arrows and a shared outline · 1](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/machine-groups/command-study-04.png?raw=true)
![We also tried a bracket, two converging arrows and a shared outline · 2](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/machine-groups/command-study-05.png?raw=true)
![We also tried a bracket, two converging arrows and a shared outline · 3](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/machine-groups/command-study-06.png?raw=true)

*We also tried a bracket, two converging arrows and a shared outline. We kept the network drawing from the first row. Its three machines were still easy to distinguish at button size.*

![The grouping command](../../../Core/Graphics/Textures/MachineGroup.png)

*The grouping command. A free machine along the edge of a compatible group gets an extra invitation to join.*

</details>

We checked that the command showed the chosen name afterwards and that the other free machines still had their own orders. A name helps with one drill. To check a row before pasting, the player needs to see all the members at once.

Once we had chosen a group, we needed to see which other drills would receive an edit. Selecting a member outlines the others and draws short lines between them. Connecting every pair of ten drills would take 45 lines. Nine are enough to connect the same ten drills. We choose the connections with the shortest total length and reuse the drawing until the membership or the occupied cells change.

![The workshop after selecting a group member](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/screenshots/interfaces/production/group-overlay.png?raw=true)

*The workshop after selecting a group member. The blue lines identify machines that share orders. Material can travel by a different route.*
