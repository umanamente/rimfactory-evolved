# Why 150 units of chemfuel stopped at a tunnel entrance

<!-- summary: How a belt warns about a gap in an underground tunnel, and how "Connect tunnel" repairs it. -->

In one colony a conveyor was delivering chemfuel to an underground entrance. There were 150 units at the entrance and none at the exit. The two buildings were in line, three cells apart. One of the two cells between them contained a wall.

We checked all four cells along the line. There was no belt under the wall. The next cell was empty underground as well. Both sections were missing in every earlier autosave we checked, so we could not tell whether they had ever been built.

<!-- decision-figure: buried-start.png -->

![Entrance to an underground conveyor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/buried-start.png?raw=true)
![An underground belt section with blue direction markings](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/buried-middle.png?raw=true)
![Exit from the underground conveyor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/buried-end.png?raw=true)

*The three parts available in the construction menu. The middle drawing represents one cell of underground belt. This particular tunnel needed two of them.*

An entrance passes a load to the next cell underground. The exit takes a load from the underground line and puts it back on the surface. In the original construction sequence, placing the two ends left the player to select the underground belt and draw the connecting sections separately. Once the underground view was closed, the two ends looked the same with or without those sections.

For a quick check we can open the Industrial panel or select a belt. Both bring the underground route into view. That was enough to see the gap under the wall. Tracing a longer delivery meant selecting other buildings along the way. We kept a switch on the map so the line and its cargo could stay visible while we checked the machine at the far end. The switch only changes the drawing. A stack partway through the tunnel keeps moving on the same schedule.

<!-- decision-widget: widget-1 -->

We had just decided to keep [surface routes under manual control](drawing-belts.md). For a tunnel, the player already gives us a starting direction when placing the entrance. If we also know the exit cell, we can show a route that goes straight ahead or makes one right-angle turn. The player can see the entire proposed run before placing the exit.

<!-- decision-figure: buried-plan.png -->

![The exit tool previewing three underground sections after an entrance is placed](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/conveyors/tunnel.png?raw=true)

*The new second step in an isolated test. The pointer is on the proposed exit. The three arrows count the sections needed between the two ends.*

We changed the construction tool to switch to the exit as soon as the entrance blueprint is placed. A second click lays out the exit and the missing underground sections. Escape leaves the entrance blueprint in place. The player can come back to it later. The direction in which the exit puts goods onto the surface can be chosen separately.

A correctly oriented section already on the route can stay. If we encounter an incompatible section, we stop before placing any part of the new run. At the time, dragging an ordinary belt into a wall stopped the surface preview, and the choice to build a tunnel stayed with the player. Later we let [the same stroke pass walls and obstacles](drawing-belts.md#through-walls-and-under-obstacles).

<!-- decision-figure: buried-map.mp4 -->

[![Drawing an underground line across a working surface conveyor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/buried-map-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/buried-map.mp4)

*Building a crossing in the workshop. The underground view shows where the new line passes beneath the existing conveyor.*

That dealt with new construction. The colony with the chemfuel already had both ends built. We added a warning at each end when there is no continuous route in the direction the belt carries goods. A blueprint or a half-built section still leaves a gap. The warning clears when the last required section has been built and points the right way.

<!-- decision-figure: buried-repair.png -->

![The Connect tunnel command for an existing entrance with an incomplete route](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/conveyors/repair.png?raw=true)

*The repair test. Selecting either end of a broken straight run offers Connect tunnel. Here the existing sections include a belt facing the wrong way.*

For a straight run we can also offer to repair it. **Connect tunnel** looks for a suitable opposite end on the same axis. If there is more than one candidate, the player chooses one. The command turns ordinary belt sections, blueprints and unfinished frames in place. This preserves the materials already delivered to a frame and the work already done on it. Only empty cells need new blueprints.

We tried the command from the exit in a save made with the earlier build. It added the two missing plans. In a separate transport test, 15 chemfuel crossed a completed tunnel in 65 ticks. We then removed a section, checked that both warnings returned and restored the connection. The warning checks the direction and continuity of the finished track. A connected conveyor can still stop for other reasons, such as a power cut or an item filter.
