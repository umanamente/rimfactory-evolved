# Choosing icons for the drill menu

<!-- summary: The construction menu shows whole drills on the main button and only their tools in the list, so that the four models are easy to tell apart. -->

The construction menu shows each drill at two sizes. The main button has room for a picture of the building. In the dropdown, the same picture has to fit beside a single line of text.

We initially used a reduced image of each drill in both places. The four models have a similar frame around a circular opening. At the size of the dropdown icons, we could still see the frame, but it was difficult to tell which tool was inside it. The two pulse drills were particularly easy to confuse.

<!-- decision-figure: lineup.png -->

![The four drill models side by side with their lights on](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/devices/mining/lineup.png?raw=true)

*From left to right, the auger drill, pulse drill Mk.I, pulse drill Mk.II and plasma drill. The tool and its lighting are easiest to see in the centre of each housing.*

We kept the colour of each drill and drew three sets of icons for the dropdown. For the first set, we removed the frame and enlarged the working part of each machine.

<!-- decision-figure: drill-A1.png -->

![Yellow auger and shaft](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-A1.png?raw=true)
![Orange impact head and point](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-A2.png?raw=true)
![Violet twin bands on the second pulse head](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-A3.png?raw=true)
![Cyan nozzle and plasma discharge](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-A4.png?raw=true)

*The first set. The yellow spiral, orange point, two violet bands and cyan discharge each take up most of the available space.*

In the second set, we simplified each tool to a single flat symbol. This left more space between the strokes. The two violet bands became a pair of chevrons and the plasma discharge became a lightning bolt.

<!-- decision-figure: drill-B1.png -->

![Flat yellow screw](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-B1.png?raw=true)
![Orange impact symbol](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-B2.png?raw=true)
![Two violet chevrons](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-B3.png?raw=true)
![Cyan lightning bolt](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-B4.png?raw=true)

*The second set, drawn in one colour per drill.*

For the third set, we put the symbols inside coloured badges. This gave each drill a different outer shape. It also reduced the space available for the symbol inside the border.

<!-- decision-figure: drill-C1.png -->

![Yellow hexagonal badge](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-C1.png?raw=true)
![Orange diamond badge](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-C2.png?raw=true)
![Violet square badge](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-C3.png?raw=true)
![Cyan circular badge](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-C4.png?raw=true)

*The third set. The four outlines remain distinct even when the colours are difficult to tell apart.*

<!-- decision-widget: widget-1 -->

We compared the sets at 16, 23 and 32 pixels and chose the first one. The tool heads were still recognisable at the smaller sizes. The point on the Mk.I and the two horizontal bands on the Mk.II gave the two pulse drills different outlines as well as different colours.

On the main button we wanted players to see the building they were about to place. We kept the whole model there. In the earlier previews the lights were off, which made the metal frames look very similar. We switched on the lights in all four previews so that each button shows the same colour as its entry in the dropdown.

<!-- decision-figure: auger-final.png -->

![Lit auger drill preview](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/auger-final.png?raw=true)
![Lit pulse drill Mk.I preview](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-PulseMkIPreview.png?raw=true)
![Lit pulse drill Mk.II preview](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-PulseMkIIPreview.png?raw=true)
![Lit plasma drill preview](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/drill-PlasmaPreview.png?raw=true)

*The four images used on the main construction button.*

RimWorld normally takes both images from the same building definition. We kept the full preview there. When the drill dropdown opens, we replace the image on each of its four rows with the corresponding tool icon. Selecting a row still gives the main button the full preview of that drill.
