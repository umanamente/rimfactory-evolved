# Setting the warning lights on production machines

<!-- summary: The pulsing lights on production machines: which symbol means missing ingredients, which means a full output, and how to turn one off. -->

After we removed some of the text above the machines, it became difficult to tell why an assembler had stopped. It could be waiting for ingredients, or it could have a finished product that it was unable to put down. The first case called for a delivery. In the second, we needed to clear a space at the output.

We drew a separate symbol for each condition. Our first tests used a small sign above the machine. That gave us room for the symbol, but in a row of machines the sign could cover part of the building behind it. We compared moving the sign inside the building with placing it across the top edge.

<!-- decision-figure: placements.gif -->

![Early comparison of built-in lights and separate signs on the same small machines](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/comparisons/signals/placements.gif?raw=true)

*The same devices appear twice. The upper rows use the existing lights. The lower rows add a sign centred on the top edge. This early test uses the original fast blink.*

We used the screen on machines that already had one, including the assembly machines and furnaces. On smaller devices we tried the existing lights first. For example, a drone station has a narrow strip that can change colour when it has no drone modules. We stopped flashing the strip in normal operation so that the change would be meaningful.

<!-- decision-figure: station-signals.gif -->

![Drone stations with a built-in strip and optional signs at the top edge](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/signals/station-signals.gif?raw=true)

*The station on the left uses its strip alone. The two on the right also show the missing-module symbol. This recording predates the change in pulse speed.*

Where there was no suitable display, we kept the sign on the upper edge. We also kept an option to add that sign to a machine with a small light. This makes it possible to see the symbol on a particular station without adding signs to all the others.

We originally made the lights blink quickly so a stopped machine would be easy to find. During play, the blinking was distracting even when the equipment was working as expected. A meat grinder, for example, can spend most of the day waiting for something to process. A light that flashes throughout that interval gives the player very little useful information.

We went through the conditions for each type of machine and assigned one of three settings to each one. **Off** hides the signal. **Steady** keeps the light on. **Pulse** slowly varies its brightness.

| Condition | Assembler | Meat grinder |
|---|---|---|
| Waiting for ingredients | Steady | Off |
| Unable to place a product | Steady | Steady |
| Internal storage full | Pulse | Pulse |

A failed delivery and a full machine can look similar from outside. The difference is whether production can continue. If a finished stack cannot be placed, the assembler can still start another cycle while it has room to store the result. When the last space fills, the assembler has to stop. That is when the output warning starts to pulse.

<!-- decision-figure: signal-Ingredients.png -->

![An arrow entering a tray for missing ingredients](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/signal-Ingredients.png?raw=true)
![An arrow stopped by a bar for a blocked output](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/signal-Output.png?raw=true)
![A stack and an exclamation mark for full storage](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/signal-Full.png?raw=true)
![A crossed rotor for missing drone modules](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/signal-Modules.png?raw=true)

*The symbols for missing ingredients, blocked output, full storage and missing drone modules. The game applies the colour when it draws each symbol.*

We set one complete pulse to **three seconds**. Its brightness rises gradually from 30% to 80% and falls back to 30%, so the symbol remains visible throughout the cycle. Each building starts at a different point in the cycle. Increasing the game speed leaves the pulse rate unchanged.

If a belt stops at the end of a row, several machines can fill up together. Starting every pulse at that instant would make the whole row brighten at once. We use each building’s identifier to choose where its light starts in the three-second cycle. Restarting the same warning on two machines keeps the difference between them.

![Three consecutive building identifiers, all showing a full store](https://github.com/umanamente/rfe/blob/278f4dad45dddbe95664fe266132fb09aeaaa477/assets/animations/comparisons/signals/three-signals.svg?raw=true)

*Three consecutive building identifiers, all showing a full store. The vertical line follows one cycle. The three lights on the left show the brightness at that instant.*

<!-- decision-widget: widget-1 -->

The settings table lets players change one condition for a whole type of machine. Individual buildings can override a single entry. For example, a player can turn off the ingredient light on an assembler that processes occasional deliveries and still see its full-storage warning. Returning the ingredient setting to its default makes it follow the group again.
