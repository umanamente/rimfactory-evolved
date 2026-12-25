# Four working positions for the research terminal

<!-- summary: The research terminal shows a different side in each of its four rotations, and its screen draws a live graph while research is running. -->

We kept the research terminal at its original size of 2 × 2 cells. The first design used a single view. Rotating a square building leaves its footprint unchanged, so we initially planned to use the same drawing in every orientation.

We compared four designs at several zoom levels. The first retained the general layout of the original terminal, with a keyboard and a wide screen. The other three used a sample scanner, a holographic display and two smaller monitors.

<!-- decision-figure: terminal-graph.png -->

![Graph terminal with a low keyboard](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-graph.png?raw=true)
![Circular sample scanner](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-scanner.png?raw=true)
![Blue hologram above a keyboard](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-hologram.png?raw=true)
![Twin displays in a green industrial housing](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-pair.png?raw=true)

*The four initial concepts at full detail. We selected the first design, with a single graph across the screen.*

We tried three ways to animate the graph. In one version a point moved along a fixed line. In another the entire line changed shape as the readings updated. We chose the third version, where new samples appear at the right edge and the existing graph scrolls to the left.

The terminal can serve as a research bench on its own. When we checked how a colonist uses it, we found that the working position depends on the building’s orientation. With a single drawing, a colonist could stand at the side or behind the monitor while the keyboard remained at the front.

We added a separate view for each position. In every view the keyboard sits next to the cell where the researcher stands. When the researcher is on the far side, the player sees the monitor’s rear panel and mounting bracket.

<!-- decision-figure: terminal-early.gif -->

![An early game test with four researchers approaching their terminals from different sides](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/decisions/terminal-early.gif?raw=true)

*Early in-game test of the four positions. The upper right terminal shows the rear of the monitor. The two lower terminals show how little screen area was visible from the sides.*

We tilted the side displays to expose more of the graph. At normal zoom another problem became apparent. The keys and the ventilation grilles were similar in size and colour. Both looked like groups of short dark lines, making it difficult to tell which side of the terminal the colonist would use.

<!-- decision-figure: terminal-side.png -->

![Early side view with two wide grilles opposite the keyboard](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-side.png?raw=true)
![Study with two circular fans](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-fan.png?raw=true)
![Side view with two narrow rectangular vents](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-vent.png?raw=true)

*Side-view studies with wide grilles, circular fans and narrow rectangular vents. The keyboard is on the right in the first study and on the left in the other two.*

We kept the rectangular vents and reduced their width. This gave the keyboard and screen more space and made the two sides easier to distinguish. We then adjusted the rear view to make the graph visible above the bracket.

<!-- decision-figure: terminal-back.png -->

![Earlier and later views of the back of the terminal, with the graph growing from a sliver to a readable band](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/terminal-back.png?raw=true)

*Rear view before and after the final tilt adjustment. In the 1,254‑pixel source drawing, the visible graph area increased from 54 to 254 pixels in height.*

All four views use the same shader. Each drawing specifies the position and dimensions of its screen. The game updates the display when power, research activity or a connection to another bench changes. While research is active, the GPU scrolls the graph using the game clock. This avoids a separate CPU update for every terminal on every frame.

<!-- decision-figure: terminal-final.gif -->

![All four finished terminals running with researchers at their keyboards](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/decisions/terminal-final.gif?raw=true)

*The finished terminal in all four orientations. The building still occupies the same four cells. The keyboard indicates the adjacent cell that needs to remain accessible.*
