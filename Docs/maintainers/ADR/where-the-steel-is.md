# Where the CPU puts the steel and where the GPU draws it

<!-- summary: Why can a stack of steel look as if it has reached a machine that still can’t use it? Follow one load on two conveyors, fly a drone home and see what changed when we drew 5,000 belts. -->

Two processors in your computer share the work of running a game. The **CPU** is the main processor. It reads instructions, checks what’s in memory and decides what to do next. Say a machine has just finished making steel. The CPU checks whether the belt is free. If it is, the machine can send the steel out. If the belt is full, the machine has to wait.

The **GPU** is the graphics processor, usually on the graphics card. It builds the picture you see on the screen. The CPU gives it the artwork and tells it what to draw. For a moving stack of steel, it also supplies the route, the starting time and how long the trip should take. The GPU can then place the steel in each new picture.

Why split the work this way? Suppose two machines try to fill the last free space on a belt. The answer for the second depends on what the first one did. The CPU is good at following a series of decisions like that.

The GPU has many smaller units that can do similar calculations at the same time. It can work out where to draw hundreds of stacks at once, because each one already has its own route. Each of those units can then help colour the tiny dots that make up the picture.

## One stack of steel, two views

Here are three sections of a fast conveyor, labelled A, B and C. Both views show **the same stack at the same instant**. The CPU view puts it in the middle of the section that holds it. The GPU view shows where you see it moving. In the game you only see the second view.

Watch the steel cross the line between A and B. At tick 10, ten steps into the trip, it already looks as if it’s on B. Could a machine take it from B yet?

<!-- decision-widget: belt -->

| Game tick | Belt holding the steel | Centre of that belt | Centre of the picture |
| ---: | --- | ---: | ---: |
| 0 | A | 10.50 | 10.50 |
| 6 | A | 10.50 | 10.96 |
| 7 | A | 10.50 | 11.04 |
| 10 | A | 10.50 | 11.27 |
| 12 | A | 10.50 | 11.42 |
| 13 | B | 11.50 | 11.50 |
| 26 | C | 12.50 | 12.50 |

<!-- /decision-widget -->

It has to wait. A still holds the steel. B can pass it on only after it has accepted it. On this clear stretch of Mk.III conveyor that happens at step 13. If B is full when A tries to deliver, A keeps the stack. The game can slow the picture down and stop it there.

RimWorld calls each step of game time a **tick**. A **frame** is one picture sent to the screen. You can see the difference by pausing the game and moving the camera. The screen keeps showing new views of the colony while the steel stays exactly where it was.

At normal speed the game aims for 60 ticks a second. If your computer draws 120 frames in that second, you get two pictures per tick. The steel can move a little farther in the second picture without the machines having to check the delivery again.

There was a very visible problem on the first fast belts. The picture moved 0.09 of a square per tick. It covered the whole distance in just over 11 ticks, then stood still waiting for tick 13. The pause repeated at every joint. Moving the delivery forward would have let the factory deliver more steel per minute. We [kept the delivery time](two-ticks-at-every-joint.md) and made the picture reach the middle of B at the right moment.

For a stack already moving at full speed, that means covering one square in 13 ticks. At tick 10 it’s just over three quarters of the way from the middle of A to the middle of B. The centre of the picture crossed the dividing line between ticks 6 and 7. The CPU still counts one stack in A and none in B. The two views agree again at tick 13.

## What each processor does

For a clear stretch of belt, the CPU prepares the route once and gives the graphics card a clock to read for each new picture. As long as the route stays the same, the GPU can draw the next position using the information it already has. If a blockage changes the trip, the CPU gives it new instructions.

| What happens in the factory? | CPU · What the game keeps track of | GPU · What you see |
| --- | --- | --- |
| Steel travels along a belt. | Which section holds it, where it’s going and when it’s due. | The steel moves smoothly between the two centres. |
| The next section fills up. | The first section keeps its load. The CPU updates the stopping point. | The stack slows down and waits. |
| The belt turns a corner. | Which way the load comes in and which way it leaves. | The steel follows the bend. The markings move along the belt. |
| A drone flies home. | Its route, the square it’s in and how far it’s gone towards the next one. | The drone leans into the turn. Its rotors spin and its shadow moves. |
| A delivery arrives. | The receiving machine adds the goods to its stock. It can now use them. | The load disappears from the belt as the machine takes it. |

A modern CPU has several parts called cores that can work at the same time. RimWorld already uses more than one for jobs such as [finding paths and calculating lighting](https://ludeon.com/blog/2025/06/announcing-odyssey-and-update-1-6/). Many decisions that change the colony, including these handovers, still happen one after another. That sequence of work is called the **main thread**.

This is why even a small extra check can matter in a large colony. At normal speed there’s about a sixtieth of a second, or 16.7 milliseconds, between ticks. Imagine adding a check that takes just one hundredth of a millisecond to each of 1,000 machines every tick. Together the checks would take 10 milliseconds. The rest of the colony would have very little time left. These figures are just an example of how the cost adds up. We’ll look at the actual measurements below.

## What changes when a drone turns

A flying drone moves differently from steel on a belt. A belt can hold the stack inside it. A drone occupies a square on the map, and the game also remembers how far it has travelled towards the next square.

Here an empty drone is returning to its station. It has flown down one square to get around a wall. It’s now three quarters of the way to the right. Try removing the wall by choosing the direct route. Watch how many steps the drone needs to reach the same station.

<!-- decision-widget: flight -->

| Current cell | Next cell | Step completed | Point under the drone |
| --- | --- | ---: | --- |
| (3, 1) | (4, 1) | 0% | (3.50, 1.50) |
| (3, 1) | (4, 1) | 75% | (4.25, 1.50) |
| (4, 1) | (5, 1) | 0% | (4.50, 1.50) |

<!-- /decision-widget -->

With the wall in place it takes four steps to get home. With the path clear it takes two. In both cases the station is just two squares to the right of the starting point. Measuring the straight-line distance alone would tell the station to open too early on the longer trip.

We had a second problem near the station. The game usually softens the movement of a walking character by letting the picture follow a little behind. The gap can be as much as a square. In an early version the final approach could also take a drone straight through a wall, even though its route went around it.

For this part of the return flight the CPU gives the graphics card the current square, the next one and the distance already covered between them. The GPU places the drone along that short stretch and draws the turn. With two steps left on that route, the station starts to [open the hatch](opening-the-drone-hatch.md). On the direct route it can start straight away. With the wall in place it waits until the drone has made the first two moves.

## What does a higher frame rate buy you?

Try switching from 30 to 120 pictures per second. The gaps between successive pictures of the steel get smaller. It still takes the same amount of game time to reach the next belt. **FPS** stands for frames per second.

<!-- decision-widget: clocks -->

On the largest test map we could see 1,343 loads at once. At 60 frames per second, that’s 80,580 individual pictures of a load in one second. At 120 it’s 161,160. Recalculating every one of those positions on the CPU would take time away from other work.

We grouped loads that can be drawn the same way. The CPU can ask the graphics card to draw a whole group at once. It still checks which parts of the map are visible and sends changes as loads move from one section to another. Some items with special artwork need separate instructions.

On the graphics card, a small program called a **shader** works out where to put each image and how to colour the tiny dots, or pixels, that make up the picture. Much of that work can happen [at the same time](https://docs.vulkan.org/tutorial/latest/03_Drawing_a_triangle/02_Graphics_pipeline_basics/00_Introduction.html). That makes animation a good use of spare capacity on the graphics card.

There’s a limit. A higher screen resolution means more pixels to colour. Overlapping transparent images can make the card work on the same pixel several times. If it’s already busy, giving it more work can slow the picture down. We needed to measure what happened on both processors.

## What happened on the test map

We built loops with all three belt speeds, put wood and steel on them and kept the whole layout in view. We compared two versions of the mod. The second changed both how the CPU grouped the loads and how the graphics card drew them. You can see each of the three test layouts below.

<!-- decision-widget: timings -->

| Visible belts | Loads | CPU drawing, ms | GPU frame, ms | Frames per second |
| ---: | ---: | ---: | ---: | ---: |
| 100 | 28 | 0.589 → 0.493 | 0.082 → 0.086 | 240.4 → 240.0 |
| 1,000 | 280 | 0.983 → 0.782 | 0.092 → 0.096 | 232.9 → 233.7 |
| 5,000 | 1,343 | 3.980 → 1.314 | 0.141 → 0.194 | 122.3 → 230.3 |

<!-- /decision-widget -->

With 100 belts both versions were already close to the test limit of 240 frames per second. At 1,000 belts the difference was still less than one frame a second.

At **5,000 belts**, the part of the CPU’s work we timed fell from about 4 milliseconds per picture to 1.3. The GPU spent about 0.05 milliseconds more. On this computer the graphics card had time to spare. The test went from **122 to 230 frames per second**.

Did the factory actually deliver more steel per second of game time? The rules still gave it the same 13 ticks per transfer. We also wanted to know whether the computer could now run those ticks any faster. We kept the 5,000 belts and ran groups of 240 ticks **without drawing any pictures between them**. A typical tick took 0.998 milliseconds before the change and 0.987 afterwards. The difference was smaller than the variation between runs.

So the improvement we could measure was in drawing the factory. On the first conveyor you can see exactly what that buys you. A trip from A to B can take 13 pictures at 60 FPS or 26 pictures at 120 FPS. Either way, B gets one stack of steel on tick 13.

## How we measured it

We ran each version twice at each size. We let the first 100 frames settle, then timed the next 300 on each run. To give both versions comparable work, we advanced the belts once per measured frame. This was a controlled drawing test in RimWorld 1.7 at 1,601 × 1,025, using Vulkan and a GeForce RTX 5090 Laptop GPU. A different computer or a busy colony can give different results.

The CPU time covers two parts of drawing the map, including other objects in view. We used the middle result, with half the samples on either side. The GPU time is the average for drawing a whole frame. The two processors can work at the same time, so adding those times together won’t tell you how long you wait for a picture.

There was a cost we went back to fix. On the largest map those two CPU drawing routines asked for about 13,500 bytes of temporary memory per frame, up from 5,700. We later [changed how that memory is reused](drawing-five-thousand-belts.md). These figures come from before that follow-up change.
