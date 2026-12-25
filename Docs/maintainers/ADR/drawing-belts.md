# Drawing a conveyor with the mouse

<!-- summary: Drawing a belt with the mouse, turning it with arrows, and dragging it through walls and under machines and other belts. -->

To turn a short line around a machine, we had to set the direction of several individual belts. We started with the simplest part of that problem. If a belt is already on the map and points the wrong way, how many actions should it take to turn it?

We tried a rotation button, arrows on the map and a tool for drawing several sections in one gesture. There was also a proposal to select the two ends of a line and let the tool suggest a connection. We combined the controls in one prototype to see how much of the route the player still needed to specify.

<!-- decision-figure: draw-proposal.png -->

![An early connection tool offering a route above or below two obstacles](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/conveyors/alternatives/route-study.png?raw=true)

*The proposed connection tool. The upper route would use six sections and twelve steel. The dashed line shows the other way around the two obstacles.*

The two routes use the same workshop and the same store. One leaves room above the obstacles, the other below. That space might be needed for a second belt or for a turntable. A suggested connection would also have to decide what to do when it encountered another line along the way.

We kept the parts that let the player turn a section and draw a route directly. That covered both of the operations we used most often. We set aside the automatic connection tool because of the extra work involved in choosing and maintaining routes through existing layouts.

When one belt is selected, its marking already tells us which way the goods travel. We put arrows on the other three sides. Clicking an arrow changes the output immediately. A red arrow warns that the belt would face another belt coming towards it. We use the same controls on a blueprint, so a mistake can be corrected before construction starts.

<!-- decision-figure: draw-controls.png -->

![The three direction arrows and the extension handle at the free end of a belt](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/conveyors/directions.png?raw=true)

*The selected section points right. The three arrows turn it. The turquoise plus sign extends the line without changing the selected section.*

For an extension we needed a starting point that would be easy to distinguish from a turn. We put a **+** at a free output. Holding the left mouse button there starts the next section in front of the selected belt. For a new line, the player can choose a belt in the construction menu and start on an empty cell.

<!-- decision-widget: widget-1 -->

<!-- decision-figure: draw-turns.png -->

![A five-section extension around a wall with its total steel cost](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/conveyors/drag.png?raw=true)

*The existing belt runs to the right. The extension goes up past the wall and turns right again. The five new sections cost ten steel.*

The direction of each new section follows the next cell the pointer visits. Going back over the last few cells removes them from the preview. If the pointer runs into an obstacle, the preview stops. (Since then, a surface belt [passes walls and obstacles](#through-walls-and-under-obstacles).) Returning to the last valid cell lets the player continue around it without redrawing the first part of the line.

We made one distinction when the pointer reaches another conveyor. If the player draws right up to that belt, the last new section points into it. The existing belt keeps its direction. Dragging past a nearby belt leaves it alone.

<!-- decision-figure: draw-stroke.mp4 -->

[![Drawing a line around stone chunks and building the new conveyor in the workshop](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/draw-stroke-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/draw-stroke.mp4)

*Starting from the construction menu. The arrows and steel cost change with the stroke. After the blueprints are placed, the recording shows construction and the first loads on the new line.*

Releasing the button places the blueprints. After an extension, the last blueprint is selected so the player can continue from the new end. After drawing from an empty cell, the construction tool stays active for the next line.

We also needed two ways to correct a mistake. Escape or a right click cancels the current drag. After release, **Ctrl+Z** removes the last stroke as long as all its sections are still blueprints. Once a colonist starts building one of them, undoing the whole stroke would involve a partially built section and materials already delivered to it.

We checked rotation with a load on the belt, changes to blueprints and reloading a saved line. A loaded section kept its cargo when turned. The same gesture works on the three ordinary belt speeds, wall belts and underground belts. Turntables and tunnel entrances have their own controls.

## Through walls and under obstacles

Players of the original mod had [asked for belts that turn into wall belts](https://github.com/zymex22/Project-RimFactory-Revived/issues/183) when they are dragged through a wall. We added this later, together with tunnels under other obstacles. The player still draws every cell of the route. The tool only chooses which part to build in each cell.

A wall belt is used where only walls are in the way. Any other obstacle needs a tunnel with an entrance in front and an exit behind. One free cell between two obstacles cannot hold both an exit and an entrance, so the tunnel continues under it. A wall that touches another obstacle is passed in the same tunnel.

A tunnel needs a free cell on the far side. Until the pointer gets there, the cells under the obstacle are marked as unfinished. Releasing the button then places the line up to the obstacle. Stopping on an existing belt still joins it, while dragging across it now leads under it.

The game does not allow an underground belt in natural rock, and colonists could not reach the middle of a long tunnel to build it. The line therefore ends in front of rock.

Wall belts and underground belts chosen from the menu keep the old behavior.
