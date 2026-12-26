# Drawing 5,000 conveyor sections

<!-- summary: How thousands of moving belts are drawn by the graphics card, with measurements in a large factory. -->

When we looked at the cost of animating the conveyors, we already had an example of a moving object that the game could draw between positions. A drone had a location the simulation used for its work and a position we could show on the screen as it flew. We wanted to know how much of the same work the graphics card could do for a belt carrying steel.

The belt itself was a good place to start. Most of the surface repeats. The rails stay in place, the ribs pass between them and the small coloured marks tell us which way the belt runs. We had been keeping a large texture with pictures of successive stages of that movement.

We replaced those pictures with a shader. It uses the distance along and across the belt to draw the rails, rubber and markings. Moving the repeating part of the pattern gives us the next frame. We kept a different marking for each of the three speeds and made the arrows faint enough to see the cargo over them.

For a load of steel we gave the shader the directions of the track entering and leaving the cell, the next section of track and the timing of the transfer. From those values it could draw the steel coming round a bend and continuing onto the next belt. The CPU could prepare that description once and let the graphics card work out the position at each frame.

<!-- decision-figure: gpu14-loops.mp4 -->

[![The test layout running with wood and steel on the three belt speeds and the underground network briefly visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/gpu14-loops-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/gpu14-loops.mp4)

*The small test layout. We switched the underground view on for the middle of the recording. The items continue along their routes while the view changes.*

The game still has to decide whether the next section can accept a stack. A blocked output gave us a useful check. We could leave the belt powered and hold one load in place. When the way opened again, that same load had to continue. We also disconnected a section, changed a bend and restored power to check that the picture followed the new state of the line.

We compared the original build with one that used the new shaders and grouped sections for drawing. That let one draw call cover many copies of the same shape. We measured the two changes together.

We laid out loops of all three speeds on the same test map and kept the whole layout in view. With 100 sections there were 28 loads on the belts. With 1,000 there were 280. At 5,000 sections we had 1,343 moving loads.

<!-- decision-figure: gpu14-100.png -->

![The small test layout with 100 visible conveyor sections](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/gpu14-100.png?raw=true)
![The intermediate test with 1,000 visible sections](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/gpu14-1000.png?raw=true)
![The complete layout of 5,000 sections in view at once](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/gpu14-5000.png?raw=true)

*We used the same camera position for all three sizes. Each build had two runs. We allowed 100 frames to warm up at each size and measured the next 300.*

At 100 sections both builds were already close to 240 frames per second. At 1,000 the difference was less than one frame per second. The large layout was where we could see the effect of doing less drawing work on the CPU. Median CPU time in the measured drawing routines fell from 3.980 to 1.314 milliseconds per frame. Average frame rate rose from 122.3 to 230.3.

We checked what the change cost elsewhere. Mean GPU time on the large layout rose from 0.141 to 0.194 milliseconds per frame. Temporary allocations in the measured drawing routines also grew, from about 5,700 to 13,500 bytes per frame. That gave us another reason to look at how often we were preparing fresh drawing data.

A gap between two loads of steel gave us one place to look. When the last stack leaves a section, the drawing group for that cargo becomes empty. A moment later the next stack may need exactly the same space. We let each map keep up to 4 MiB of these empty groups and discard the oldest ones when we need room.

A matching load can continue using the group’s buffers in the same order. Before lending that memory to a different group we allow time for the graphics card to finish its earlier drawings. We tested those reuse rules separately. Measuring how much of the 13,500 bytes they save would require another run of the same drawing test.

Finally we ran the simulation in groups of 240 ticks with no drawing between them. Median tick time was 0.998 milliseconds in the earlier build and 0.987 in the newer one. The difference was smaller than the variation between runs.

We kept the shader. The gain we could demonstrate was in drawing a large visible factory. The frame rates here belong to a controlled scene on a laptop RTX 5090 running Vulkan. How much time a working colony spends on construction, hauling and other jobs is a separate question.
