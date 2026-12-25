# Keeping the beer visible in the fermenting tank

<!-- summary: The fermenting tank shows its beer through a window on top. Bubbles, a hatch and a tap tell a running batch from one that waits for collection. -->

Our first four drawings of the fermenting tank were all side views. We had used the same materials and colours as on the cookers and the meat grinder. The copper tank had a domed lid and a pressure gauge. The steel one had a small display. On the last version nearly the entire front was glass.

<!-- decision-figure: vat-side-A-idle.svg -->

![A · Copper dome at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-A-idle.svg?raw=true)
![A · Copper dome in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-A-active.svg?raw=true)
![B · Enamel tank with an airlock at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-B-idle.svg?raw=true)
![B · Enamel tank with an airlock in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-B-active.svg?raw=true)
![C · Steel cone with a display at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-C-idle.svg?raw=true)
![C · Steel cone with a display in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-C-active.svg?raw=true)
![D · Glass front at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-D-idle.svg?raw=true)
![D · Glass front in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-side-D-active.svg?raw=true)

*The first set of drawings. We tried a gauge on A, an airlock on B, a progress display on C and a large window on D.*

The tank occupies a single cell. Even with the drawing extending across 1.8 cells, the gauge, bolts and marks on the display were difficult to read at normal zoom. The original tank was drawn from slightly above. We could see its top, which gave us a much larger surface on which to show the contents.

<!-- decision-figure: vat-old.png -->

![The original grey fermenting tank viewed from above and to one side](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-old.png?raw=true)
![The final steel body with a viewing hatch and two indicator lenses](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-case.png?raw=true)

*The original tank and the final housing. The window, lamps and tap on the new drawing are all visible from the same angle.*

We redrew the four proposals from that angle. We removed the separate gauges and screens. On the copper version we tried a transparent band around the tank. The mint green one had a progress ring around the lid. On the steel tank we kept a small viewing hatch and two lamps. The cream version had a larger lid with a horizontal progress bar.

<!-- decision-figure: vat-angle-A-idle.svg -->

![A · Copper tank with a clear band at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-A-idle.svg?raw=true)
![A · Copper tank with a clear band in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-A-brew.svg?raw=true)
![B · Enamel tank with a progress ring at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-B-idle.svg?raw=true)
![B · Enamel tank with a progress ring in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-B-brew.svg?raw=true)
![C · Steel tank with two lamps at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-C-idle.svg?raw=true)
![C · Steel tank with two lamps in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-C-brew.svg?raw=true)
![D · Cream tank with a progress bar at rest](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-D-idle.svg?raw=true)
![D · Cream tank with a progress bar in operation](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/vat-angle-D-brew.svg?raw=true)

*The second set. Each tank is shown empty and fermenting. We kept the steel body in C.*

We checked the recipes before deciding what the player should see through the hatch. The tank takes a whole batch of 10, 25 or 50 wort at the start. Each recipe requires the same amount of work. A tank at zero per cent progress already contains the wort. Filling the window in proportion to the work completed would make a newly loaded tank look empty.

We used the colour of the liquid to show progress. The wort starts dark amber and gradually turns golden. Bubbles rise through it while the machine is working. In the first animation we took the liquid out of the window as soon as the recipe finished and lit the tap green.

That looked as though the beer had already been collected. The machine could still have the entire batch waiting inside. The same problem appeared when the output buffer filled up. The tap turned red, but the window showed an empty tank.

<!-- decision-figure: vat-first-ready.png -->

![First ready state with an empty window and a green tap](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-first-ready.png?raw=true)
![Revised ready state with golden beer still visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-new-ready.png?raw=true)
![First full buffer state with a red tap and an empty window](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-first-full.png?raw=true)
![Revised full buffer state with the beer still visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-new-full.png?raw=true)

*The two corrections. The first pair shows beer ready for collection. The second shows a full buffer. In each pair the earlier design is on the left.*

We kept the beer visible until it actually left the machine. We also needed a way to show that a new batch was fermenting while the previous batch waited for collection. We let the hatch show the current batch and the tap show the output queue. The tank can now have bubbles in the window and a green tap at the same time.

<!-- decision-figure: vat-versions.mp4 -->

[![Early and revised animations of the steel tank including an interruption and a finished batch](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-versions-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/vat-versions.mp4)

*The two prototype animations. On the right the revised tank has a light around the hatch. Compare the windows when each tap turns green.*

For a power cut we considered a red lamp. We were already using red to tell the player that the buffer was full. We turned off the illuminated rim and both lamps instead. The liquid darkens and the bubbles stop. When power returns, the colour continues from the saved progress.

<!-- decision-figure: vat-run.mp4 -->

[![Seven fermenting tanks in the game with different combinations of production, power and stored output](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-run-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/vat-run.mp4)

*Seven states prepared on a test map. From left to right, idle, waiting for wort, fermenting, paused without power, beer ready, a new batch with beer waiting, and a full buffer.*

<!-- decision-figure: vat-mid.png -->

![The seven tanks at the middle camera distance](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-mid.png?raw=true)
![The same tanks during the power check with the game’s lightning symbols](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/vat-power.png?raw=true)

*The scale and power checks. The lightning symbol comes from RimWorld. The contents of the tank are still visible after the powered parts go dark.*
