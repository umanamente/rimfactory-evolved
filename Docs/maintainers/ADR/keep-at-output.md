# Keeping steel at the end of a line

<!-- summary: With "Keep at output", colonists leave items alone that a transfer arm or belt has put down, so nobody carries them back to storage. -->

In the [smart port test](two-way-smart-port.md) a transfer arm took materials from digital storage and put them on the floor. A colonist picked them up and took them back through the same port. As soon as they were back in storage, the arm could take them out again.

The same loop can occur with an ordinary stockpile and a belt. A loose stack on the floor is a candidate for hauling whenever there is a better place to store it. The colonist has no way of knowing that we put the steel there for a builder.

We already had a switch that marked the items as forbidden when the machine put them down. It stopped the trip back to storage. It also meant the builder could no longer use the steel. Changing the priority of a whole stockpile to deal with one delivery would affect the other goods stored there.

We added a third choice to the output settings. **Normal** leaves the usual hauling rules in place. **Keep at output** lets a colonist use the materials for a job or take them away on a direct order. **Forbid use** applies the usual game restriction to each new delivery. We kept the previous settings when loading existing factories.

<!-- decision-figure: hold-settings.png -->

![Transfer arm output settings with Keep at output selected](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/hold-settings.png?raw=true)

*The English interface from a repeat of the original test. The yellow square on the left is the output of the selected arm. The smart port is on its right.*

We considered what should happen if a delivery joined a stack already on the floor. Suppose the arm puts 20 steel on a cell that already contains three. Once the game merges the two stacks, we have one pile of 23. Trying to remember which 20 belonged to the arm would complicate every split and merge.

We decided to check the cell and the output filter when a hauler looks for a job. All the steel on that cell is available to the builder. If the arm only handles steel, a piece of wood left in the same place can still go back to storage. A loss of power leaves the rule in effect. Turning the arm to face another cell moves the protection with it.

For the first test we put **23 steel** through a smart port. The arm was running and the store could take the steel back. We asked the game to look for a hauling job once per tick for 400 ticks. It declined every time. We then saved the map, loaded it again and placed a blueprint for a steel wall.

A builder took five steel to the wall frame. There were 18 left on the floor. We put a separate stack of three steel nearby and paused extraction to check the next two trips. The hauler took the three without adding the other 18 to the load. When we gave a direct order, the same hauler took the remaining 18 to the same store.

We turned extraction back on and switched to normal output. We started two ordinary hauling jobs in the test. The game assigned the same stack of 18 steel to both trips, and we saw the arm put it back on the floor each time. With **Keep at output** selected again, a free hauler spent 700 ticks choosing work. All 18 stayed beside the arm.

<!-- decision-widget: widget-1 -->

We applied the same check to a surface belt and to each open exit on a turntable. Closing an exit releases its cell. A belt set to hold a load on its rollers also stops protecting the floor in front of it. While the new mode is active we suspend distribution across an entire stockpile, since that would put the deliveries outside the cell we check. Switching back restores the earlier distribution setting.

The check runs when a new hauling job is chosen. It leaves a trip already in progress alone. Another machine can still take the steel as an ingredient, just as a builder can.
