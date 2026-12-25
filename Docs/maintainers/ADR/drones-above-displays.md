# Keeping a flying drone above the machine display

<!-- summary: Flying drones are now drawn above the screens and labels of machines and batteries. -->

In the first screenshot the drone was crossing a meat grinder. We could see the upper half of its body against the metal case. Lower down, the picture of the meat and the blue progress bar covered the drone.

<!-- decision-figure: fly-report.png -->

![The first report, with the lower half of the drone behind the grinder display](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-report.png?raw=true)

*The original screenshot. The bottom two rotor guards disappear exactly where the display starts.*

We set up a working grinder on a test map and held a drone in several positions above it. We took each picture again without the drone. That gave us the colour of the screen, the cutting chamber and the floor at the exact points where the drone should have been visible.

The drone was at a height of about 8.4 in the game. The grinder body was at 5.49 and its moving parts were only 0.06 above that. The two objects were already at the heights we wanted.

We checked the order in which the graphics card drew them. The drone came first, at 2960 in the render queue. Map lighting came at 3100. The grinder’s animated layer came at 3160. The drone drew its colours without writing its distance from the camera into the depth buffer. When the grinder drew over it, the card had no record of the closer surface.

<!-- decision-figure: fly-Original0.png -->

![Rotor guards crossing the old progress bar](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Original0.png?raw=true)
![Rotor guards over the progress bar with depth enabled](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Depth0.png?raw=true)
![The cutting chamber obscuring the drone](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Original1.png?raw=true)
![The drone above the cutting chamber](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Depth1.png?raw=true)
![The suspended load behind the display](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Original2.png?raw=true)
![The same load above the display](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Depth2.png?raw=true)
![Night test before the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Original3.png?raw=true)
![Night test after the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Depth3.png?raw=true)
![The load over the machine at night before the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Original4.png?raw=true)
![The load over the machine at night after the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/fly-Depth4.png?raw=true)

*The two test builds at the same camera position. Move the divider across a rotor guard. The machine should remain visible through the opening in the ring.*

We kept the drone in its existing place in the queue so that the same lighting would still reach it. We made the solid parts of the drone, its cable and its load write their depth. We discarded transparent pixels. A solid rectangle around the aircraft would have hidden the machine through the gaps between the rotors.

The shadow needed its own height. We took that value from the game’s shadow layer and passed it to the same drawing code. On an empty floor the shadow could still darken the ground. It could no longer cover a machine as though it were flying beside the drone.

In the first check we sampled small squares five pixels across. Before the change the centre of one rotor guard matched the picture of the bare grinder exactly. Afterwards the largest colour difference there was 113 levels on a scale of 255. The centre of the hole still matched the grinder exactly.

We then tried a battery and a parts assembler. A few digits and letters could still appear over the drone. Those labels were drawn with the interface after the game had finished drawing the map. Changing the depth of the aircraft could have no effect on them.

<!-- decision-figure: check-4k_Battery-flight.png -->

![The charge readout on a 4k battery](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-4k_Battery-flight.png?raw=true)
![A component label on a parts assembler](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-PartAssembler-flight.png?raw=true)
![The material name on the stoneworks](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-StoneWorks-flight.png?raw=true)
![A granite chunk passing above the cooker](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-SelfCookerIII-load.png?raw=true)
![The load over the fermenter](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-FermentingBarrel-load.png?raw=true)
![The cable, load and shadow above the floor](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-Floor-load.png?raw=true)

*The wider check, repeated in English. The labels belong to the device underneath the drone. Ordinary game messages still appear over the map.*

We moved the charge readouts and the labels on five industrial machines onto the machines themselves. We used the game’s font and kept the shapes of the letters until the text, font or font texture changed. We also checked a [4k battery](reading-the-battery.md) at five charge levels. The digits for 2,000 came back in the same place after we removed the battery and installed it again.

<!-- decision-figure: check-charge0.png -->

![Empty battery with its zero still visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-charge0.png?raw=true)
![The four digits of a charge of 1,234](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-charge1.png?raw=true)
![The halfway reading used for the reinstallation test](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-charge2.png?raw=true)
![The readout just short of full](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-charge3.png?raw=true)
![The same display at full charge](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/check-charge4.png?raw=true)

*We used these readings to check the placement of the digits independently of the rotor guards.*

<!-- decision-figure: cross-grinder.mp4 -->

[![A drone flying across the display of a working grinder](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cross-grinder-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/cross-grinder.mp4)
[![The same drone passing over the cooker later on its route](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cross-cooker-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/cross-cooker.mp4)

*Two recorded sections of the same flight, played at 25 frames per second for inspection. The test recorded the crossings separately and skipped the stretch of floor between them.*

For the wider test we took 3,700 sample pixels from the dark parts of the rotor guards over an empty floor. On the original grinder 560 of those pixels picked up bright colours from underneath. The same check found 52 on the battery and 257 on the parts assembler. After both changes we repeated it over twenty machine layouts in daylight and at night. None of those samples crossed the brightness threshold.
