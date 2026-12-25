# Why the film stuttered on one phone

<!-- summary: The finished film lost frames on a phone during the long pan across the base. The cause was the path of the camera, which moved along two axes at once. A long pan now moves along one. -->

We had [filmed the base while the game was paused](filming-a-paused-game.md) and uploaded the result. On a computer it played smoothly. On a Pixel 8 Pro, in the YouTube app at 1080p and 60 frames per second, the long pan across the base stuttered. The playback statistics said that 351 of 2,300 frames had been dropped by the 38th second. At 720p the same phone showed every frame.

Our first guess was fine detail. The base is full of small sharp things, and a pan moves all of them at once. We made a test clip in three versions. The original lost 56 of 1,162 frames, a version with motion blur lost 2 and a slightly softened one lost none. We softened the pan in the film by 0.9 of a pixel and the pull-out from the laboratory by 1.3. The pull-out became smooth. The pan still lost about 200 frames.

We measured the stream that the phone receives. During the pan it carried 1.2 to 1.4 megabits per second. The laboratory scene carried 2 to 3 and lost nothing, so the amount of data was not the cause. Neither was the still shot before the pan. When we started playback at the 22nd second, 118 frames were lost all the same.

We connected the phone by cable and recorded what it did during playback. At 60 frames per second a frame has 16.7 milliseconds. The phone’s decoder ran at 310 megahertz of a possible 711, and we could not change that from outside. A frame of a still scene took it 5 milliseconds. A frame of the pan took 13 to 15, with about 3 more around the decoding.

Then we looked at the pan and not at the phone. The camera did not travel in a straight line. In 20 seconds it moved 55 cells to the right, and on the way it drifted between 1.5 cells up and 1.5 cells down.

<!-- decision-figure: pan-path.svg -->

![The path of the camera during the pan, a slow wave between 1.5 cells up and 1.5 cells down over 55 cells, and the straight path that replaced it](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/diagrams/decisions/pan-path.svg?raw=true)

*The path of the camera before and after. The vertical scale is stretched, or the wave would hardly show.*

We made five clips of 15 seconds and played them in the phone’s browser over the cable. One was the pan from the film. In the others a still picture of the map slid past, with nothing moving in it.

| Clip | Decoding one frame |
| --- | ---: |
| The pan from the film | about 10 ms |
| A still map along the same wave | about 10 ms |
| The still map, strictly horizontal | 4.2 ms |
| The still map in whole steps of 2 or 3 pixels | 4.1 to 4.2 ms |

The working machines cost nothing that mattered, and the wave cost everything. In the wave clips the time even fell at the moments when the camera stopped moving up or down for an instant. This decoder handles a picture that slides along one axis easily, and it struggles when the picture slides along two.

We made the pan strictly horizontal. It played smoothly, and the stutter moved to the 20th second. There the camera went to the right and pulled back by about 20% at once. We filmed the food workshop at the scale of the pan, so that this move needed no zoom, and it went from 9 milliseconds per frame to 4.7.

By then we suspected everything that moved. A still shot of the pasture took 5.2 milliseconds and a workshop with little grass 4.5. The grass and the animals cost less than one millisecond, where a diagonal move or a zoom adds 4 to 5. We let the grass sway only until the camera starts to move, at 4.6 seconds, and saw no stutter at all. To tell the two changes apart, we put the wave back into that version. It stuttered badly. It had been the wave and not the grass.

A straight pan cannot dip to keep a machine in the picture, and some machines were now cut off at the edge. We moved the camera back for the workshop and the pan, from a zoom of 10.5 to 12.5.

<!-- decision-figure: pan-wider.jpg -->

![The same moment of the pan at both scales. The lower frame shows more of the workshop, the dining room and the kitchen](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/artwork/decisions/pan-wider.jpg?raw=true)

*The same moment at the earlier scale and at the final one. The frame now holds 25 cells from top to bottom, where it held 21.*

That version is [the film as it stands](https://youtu.be/GdILytK4Ta0). Since then a long pan in our scripts moves along one axis.
