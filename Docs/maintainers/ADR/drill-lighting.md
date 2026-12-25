# Fading the light around a working drill

<!-- summary: Working drills light up the ground around them in their own color, without extra work for the game's light system. -->

We had already made the lights on the drill housings brighten as the machines started. At night the indicators came on gradually, but the floor around the drills stayed dark. We wanted each model to cast its own colour onto the surrounding cells and for that light to come up at the same rate as the lights on the machine.

<!-- decision-figure: glow-AugerMkI.png -->

![Amber light elements for the auger drill](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-AugerMkI.png?raw=true)
![Orange light elements for the first pulse drill](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-PulseMkI.png?raw=true)
![Violet light elements for the second pulse drill](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-PulseMkII.png?raw=true)
![Blue light elements for the plasma drill](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-Plasma.png?raw=true)

*The four original textures for the illuminated parts of the machines. The separate pieces fit over the housings. The light falling on the ground is calculated in the game.*

Our first version changed the actual brightness of the light source in several steps. With a single drill this gave us the transition we wanted. Every step also made RimWorld update the light levels of the surrounding cells. Starting a row of drills together repeated that work for overlapping areas.

<!-- decision-figure: glow-start.mp4 -->

[![The four drills switching their lights on and off at night](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-start-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/glow-start.mp4)

*The early lighting test, repeated in English at normal speed. From left to right, the auger, the two pulse drills and the plasma drill.*

We tried giving the game the final light level at its next lighting update and drawing the intermediate brightness on the graphics card. A colonist standing beside a drill gets the new light level immediately. On screen the light still comes up gradually.

<!-- decision-figure: glow-compare.mp4 -->

[![The stepped lighting calculation above the first graphics card prototype](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-compare-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/glow-compare.mp4)

*The first three drills at quarter speed. The upper row changes the game’s lighting grid in steps. The lower row changes it once and draws the transition in the shader.*

We compared both versions on the same 250 by 250 map. For each group of augers we measured 120 transitions, half switching on and half switching off. The figures below are median CPU times for a whole transition at one game tick per frame.

| Augers | Stepped light | Shader fade |
| --- | --- | --- |
| 1 | 1.40 ms | 0.22 ms |
| 10 | 5.34 ms | 0.65 ms |
| 100 | 23.69 ms | 2.09 ms |

At four ticks per frame, several of the old steps already fell within a single frame. For 100 augers the difference narrowed to 5.60 versus 2.13 milliseconds. We kept the shader approach and looked more closely at how neighbouring lights mixed.

If a red drill stops while a violet one next to it keeps working, some cells still receive violet light. Fading the whole patch to darkness would remove both contributions. We kept a separate record of the cells each drill lit, including the effect of walls. When a drill switches off, we keep its last pattern long enough to fade that contribution out. If it starts again halfway through, we continue from the brightness already on screen.

<!-- decision-figure: glow-mix.mp4 -->

[![Drills starting together and then starting three ticks apart beside a wall](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-mix-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/glow-mix.mp4)

*The upper row switches together. In the lower row each drill starts three ticks after its neighbour. The wall below the auger blocks part of the light. Both recordings run at quarter speed.*

In the night tests the first two drills lit the ground too strongly, particularly the red pulse drill. We reduced the strength of the amber source by about 25% and the red one by about 45%. We kept the six-cell radius, the indicators on the machines and the other two colours.

<!-- decision-figure: glow-colour.mp4 -->

[![Original and reduced ground lighting under the amber and red drills](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/glow-colour-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/glow-colour.mp4)

*The original settings above and the softer settings below. The percentages describe the light sources. The brightness of any one cell also depends on distance and other nearby lights.*

One result made us repeat the performance test. With 100 drills switching at different times, the first reading for overall GPU use rose from 9.8% to 14.3%. We could not reproduce that increase consistently. We could reproduce a difference in how much of the map needed a transition on each frame.

RimWorld draws the map in sections of 17 by 17 cells. When all 100 drills switched together, the fade ran in about half the frames. With staggered starts there was almost always a transition somewhere in each of the nine sections. We timed the drawing of those sections separately.

To calculate the brightness at the centre of a cell, the shader averaged four corners. Each corner used four neighbouring cell values. That gave us sixteen reads, but only nine different cells. We changed the shader to read each of the nine once and reuse the values for the corners that shared them.

On the test machine the median time for that lighting pass fell from **9.60 to 8.16 microseconds**. The 15% saving applies to drawing the light in those nine sections. The CPU measurements stayed within the variation between runs, and we had no evidence of a comparable change in the frame rate of the game.
