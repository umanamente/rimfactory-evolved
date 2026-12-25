# Filming a game that is paused

<!-- summary: How the film about the mod was made: a script builds the colony and the game runs one step for each picture. -->

We wanted a film of a working colony, a little under two minutes long. The camera would start in a pasture, fly over workshops, a mine, a storage hall, fields and a building site, and rise until the whole map was visible. Every belt, machine and drone on that map had to work while we filmed it. A screen recording would have kept every moment in which the game fell behind.

We took the clock away from the game instead. A script builds the base, moves the camera and lets the game calculate one step. The game pauses, we save the picture, and only then does the next step begin. A picture may take a few milliseconds or a whole second. In the film it always lasts one sixtieth.

RimWorld calculates 60 ticks per second at normal speed. At 60 frames per second, every picture therefore shows a new state of the colony. During the fast flights we take three more exposures between two frames and average them, which gives the motion blur of a real camera. The finished film has 6,697 frames made from 9,562 pictures.

In the first takes the factory was strangely quiet. Belts and people moved, but a plasteel press stood open and empty in the middle of a job. The animations of our machines ran on real time, and they stopped whenever the game was paused. We were only ever taking pictures of a paused game.

<!-- decision-figure: filming-machines.mp4 -->

[![The same flight over two workshops with a motionless press above and a working press below](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/filming-machines-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/filming-machines.mp4)

*The same flight in two takes, at half speed. The press at the top left stands still in the upper one. Below, it closes on a glowing plate.*

We gave the machines the clock of the film. Grass had stopped for another reason. RimWorld’s wind can drop to nothing for hours, so the film has a steady breeze.

Then we saw the builders. They glided sideways across the site with their backs to the camera. The game turns people towards their next step in a part of its own update that our frame-by-frame clock skipped. Their positions were right and their faces were not. The same thing made sheep walk backwards.

<!-- decision-figure: filming-builders.mp4 -->

[![Two builders slide to the right while facing away from the camera](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/filming-builders-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/filming-builders.mp4)

*An early take, at half speed. The two builders on the left travel to the right without turning.*

It was hard to say where in the picture something was wrong. “The machine on the right, near the second belt” could mean four different things in one shot. We started to export the film twice. One copy is clean. The other has scene numbers, a small map and a grid of sectors five cells wide.

<!-- decision-figure: filming-grid.jpg -->

![The storage hall under a grid with sector names, a scene number, the time and a small map of the base](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/filming-grid.jpg?raw=true)

*The second copy at 63 seconds. A note about the wagon being loaded could now say “scene 6, H36, second 63”.*

In the opening shot, a claw drops into the pasture and takes a sheep, and it has to close at 3.92 seconds because the music has a beat there. In one take the ram suddenly jumped back before the claw came. It was still walking when the slaughterhouse chose it. The game ended its step early and put it back into its cell.

<!-- decision-figure: filming-ram.mp4 -->

[![The ram jumps before the claw arrives in the earlier take and stands still in the final one](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/filming-ram-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/filming-ram.mp4)

*Watch the ram two seconds into the clip. In the lower take it has reached its place before the machine chooses it.*

We changed the script so that the machine waits until the ram stands still. Many of our corrections were of this kind. Colonists walked across the machines, so we gave them walkways. We then found that the walkways had cut them off from the research benches, and the laboratory screens had gone dark. A milking machine reached for a bull because the game chooses the sex of each animal at random. We fixed that, but the bull did not like it.

A few problems belonged to the mod. A stone on a turntable jumped to another exit after it had already started to turn. Loading a wagon in front of the camera filled the error log, and following that error led us to a way in which cargo could be lost. We fixed both in the mod, and the next take used the corrected version.

The film also showed us that goods on the conveyors stuttered. They stopped for an instant at every joint, and on a long belt it was easy to see. We [reworked the way the belts are drawn](two-ticks-at-every-joint.md) so that everything on them moves smoothly from one end to the other.

Each correction meant filming again, which took about fourteen minutes. The graphics card was busy for 12% of that time. It mostly waited for pictures to be saved, one after another, at about 60 milliseconds each. We saved several at once and removed the frame rate limit. That brought a picture down to 17 milliseconds. We also let the graphics card encode the film in separate parts. The whole run now takes about six minutes, with the same number of frames.

The final shot shows the entire base in the evening while a drone brings the last part of the logo. We kept a list of everything the script arranges, from the steady wind to the extra reach of the first claw. The belts, drones and wagons work by the same rules as in any other colony.

The finished film had one more lesson for us. On a phone the long pan across the base lost frames, although the same film played smoothly on a computer. [The cause was the path of the camera](why-the-film-stuttered-on-one-phone.md), which rose and fell by a cell and a half on its way.

[![RimFactory Evolved, the finished film](https://github.com/umanamente/rfe/blob/97d9adc8287e9feff2493055163e85f5718017a4/assets/artwork/decisions/film-cover.jpg?raw=true)](https://youtu.be/GdILytK4Ta0)

*And this is the final film, 1 minute 52 seconds with music.*
