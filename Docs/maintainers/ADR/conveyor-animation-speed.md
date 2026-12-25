# Keeping conveyor markings readable at high speed

<!-- summary: The arrows on conveyor belts stay readable at every game speed and show the direction also when the game is paused. -->

We drew a different pattern for each of the three conveyor speeds. A single yellow chevron marks the slowest belt, two red chevrons mark the middle tier and three blue ones mark the fastest. We wanted players to be able to identify the tier and the direction of a line while the game was paused.

<!-- decision-figure: Belt1.png -->

![One yellow chevron on a Mk.I conveyor tile](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/Belt1.png?raw=true)
![Two red chevrons on a Mk.II conveyor tile](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/Belt2.png?raw=true)
![Three blue chevrons on a Mk.III conveyor tile](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/Belt3.png?raw=true)

*The three surface textures. The number of chevrons gives the same information as their colour.*

In the first version, the movement of the belt surface depended on the number of game ticks that had passed. At normal speed the markings were easy to follow. When we switched to ×6, the stacks continued to move to the right, but the arrows seemed to jump from one position to the next. On the fastest belt they could even appear to move backwards.

<!-- decision-figure: belt-comparison.mp4 -->

[![Three conveyor tiers in the earlier build above the same test in the revised build](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/belt-comparison-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/belt-comparison.mp4)

*We recorded the same test again in RimWorld using archived builds from before and after the change. At ×6, compare the blue chevrons on the two Mk.III belts. Both recordings run at 60 frames per second. [Watch the earlier build on its own](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/belt-before.mp4).*

The blue pattern repeats once per cell. In the earlier version it moved 0.09 cells per game tick. At ×6, the game was advancing about 360 ticks per second. That gave us **32.4 cells of movement per second**, or just over half a cell between consecutive frames in this recording.

An arrow that moves 0.54 cells to the right leaves the identical arrow behind it only 0.46 cells to the left of its old position. Following the nearest arrow makes the belt appear to run backwards. At 30 frames per second the pattern advances 1.08 cells per frame, so it can look as if it is barely moving. Both effects can occur even when every frame is displayed.

<!-- decision-figure: belt-overview.png -->

![Three long test belts with additional bends and shorter runs underneath](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/gameplay/conveyors/overview.png?raw=true)

*The test layout. The straight runs let us compare the three tiers over the same distance. A change in the spacing of the chevrons is particularly easy to see at a joint between two tiles.*

We decided to allow a stack to move faster than the markings under it. The position of the stack still has to agree with the simulation. At the end of a belt, for example, the next machine can take the item as soon as it arrives. Slowing the drawing of the item would have made it disappear before it reached that machine.

We adjusted the surface speed separately. We started with the fastest belt at the highest game speed and worked back to the slower settings. We wanted a visible change each time the player increased the speed, while keeping the three conveyor tiers in the same proportions.

| Game speed | Mk.I | Mk.II | Mk.III |
|---|---:|---:|---:|
| Normal ×1 | 0.60 | 0.90 | 1.20 |
| Fast ×3 | 0.75 | 1.125 | 1.50 |
| Superfast ×6 | 0.90 | 1.35 | 1.80 |
| Paused | 0 | 0 | 0 |

These figures measure complete repeats of the surface pattern per real second at a steady frame rate. For example, the fastest belt goes from 1.2 repeats per second to 1.8. The simulation can advance six times as quickly while the markings move only **50% faster**. Higher game speeds use the same upper limit for the markings.

<!-- decision-figure: belt-speed.gif -->

![Three parallel conveyor lines carrying wood and steel through the speed changes and a pause](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/comparisons/conveyors/belt-speed.gif?raw=true)

*The original recording after the change. Follow a stack of wood through the speed changes and compare its movement with the chevrons directly underneath it.*

We gave the running sections a common clock. On each frame we advance it once, then use the same value to position the pattern on every belt of a given tier. Starting a new section therefore puts its markings in step with the rest of the line.

Changing speed adjusts the rate of the clock gradually. We keep its current position so the pattern continues from the same point. A pause holds that position. We also limit each update to 50 milliseconds of movement so that a long frame cannot make the pattern jump several tiles.

We checked ten seconds of movement at 20, 30, 60, 144 and 240 frames per second. A separate test held the game on pause for 300 frames and introduced a five-second interruption. These checks measure the motion of the texture. To measure the capacity of a line we still count the items delivered at the far end.
