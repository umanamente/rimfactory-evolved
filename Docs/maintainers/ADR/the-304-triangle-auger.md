# Choosing a 304‑triangle model for the auger drill

<!-- summary: How the auger drill got a turning 3D auger that is simple enough to draw in large numbers. -->

The first design for the Mk I drill used a flat drawing of the housing and the auger. Most of the building stays in place during operation. Only the auger needs to rotate and move vertically, so we separated it from the housing before working on the animation.

<!-- decision-figure: auger-study.png -->

![Original drill concept with the whole screw drawn in place](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/auger-study.png?raw=true)
![The supporting frame with an empty shaft opening](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/auger-case.png?raw=true)
![Final drill artwork with the lit rim of the bore](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/auger-final.png?raw=true)

*The original concept, the fixed housing and the finished preview used in the construction menu.*

In the first animation, the auger barely entered the ground. We increased its vertical travel, hid the lower turns behind the rim of the bore and moved the point where rock fragments appeared closer to the ground.

The longer stroke made a problem with the rotation easier to see. As the spiral turned, parts of the blade that should have passed behind the shaft remained visible in front of it. We built a 3D version in Blender to check whether a rotating mesh would give the correct overlap throughout the cycle.

<!-- decision-figure: auger-comparison.mp4 -->

[![Earlier animated drawing on the left and a rotating mesh on the right](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/auger-comparison-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/auger-comparison.mp4)

*The flat animation is on the left. The 3D version on the right uses the same housing. The blade passes behind the shaft and the lower turns disappear below the rim.*

We also considered storing a sequence of rendered angles in a single texture. With 64 frames at 128 × 256 pixels, two pixels of padding and smaller copies for use at lower zoom levels, the rotating part alone would need about 2.8 MiB in BC7 format. All drills could share that texture. We chose a mesh because it let us set the angle and depth independently and draw the blade at any intermediate angle.

The first mesh contained **2,544 triangles**. At normal map zoom the auger occupies only a small part of an already small building. Much of the detail around the shaft and along the blade was too fine to see. We wanted to reduce the amount of geometry the game had to draw when many drills were visible together, while preserving the outline of the spiral.

<!-- decision-figure: auger-meshes.png -->

![Four mesh studies ranging from the detailed screw to a very thin simplified ribbon](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/auger-meshes.png?raw=true)

*From left to right, the original mesh, the 304‑triangle model, a 21‑triangle model with a triangular shaft and a 14‑triangle model with a flat shaft shaded to look round.*

Both of the simplest versions used twelve triangles for the spiral. This gave the blade no thickness, so it almost disappeared when viewed edge-on. The 304‑triangle version kept both faces and the outer edge of the blade. We used 26 segments for 2.18 turns of the spiral and eight sides for the shaft. Smoothing the lighting across those sides was enough to make the shaft look round at game scale.

We compared three versions with 100 drills running at normal game speed. Each row shows the median of six measurements on an RTX 5090 Laptop GPU.

| Moving tool | Geometry | Game GPU usage |
|---|---|---:|
| 2,544 triangles | Separate copies | 14.81% |
| 304 triangles | Shared | 14.48% |
| 14 triangles | Shared | 14.06% |

All three reached the 120 fps cap. The original version also drew particles differently, so the measurements cover the complete rendering setups. The two shared versions differed by 0.42 percentage points in GPU usage and had the same measured frame time at the 95th percentile, 8.71 ms.

We kept **304 triangles**. That reduced the triangle count by 88% from the first model and preserved the blade edge throughout the turn. All drills share the mesh, with separate rotation and height values for each drill.

<!-- decision-figure: auger-restart.gif -->

![The chosen screw turning as the drill comes back down during retraction](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/comparisons/mining/restart.gif?raw=true)

*Restart test. When power returns during retraction, the auger slows its upward movement and descends from its current height without resetting its rotation.*
