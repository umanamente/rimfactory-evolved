# Running the slaughterhouse in a web page

<!-- summary: How the live scenes on the website run the real code of the mod in a browser. -->

We already had the mod’s shaders running on its website. They could draw a hose or a moving belt in the browser as they do in the game. A shader doesn’t know which cow is next, though, or whether there is room for another carcass on the belt. Something had to tell it where the claw was.

The guide needed more than a loop. We wanted animals walking around a pen, a slaughterhouse picking them up and a belt taking the carcasses away. A visitor should be able to cut the power or block the output and see what the machine does.

The smallest download would have been a script written for the page. We could copy the path of the claw, the timing of the hatch and the rules of the belt into it. The next time we changed the claw in the mod, the page would carry on playing the old one, and nothing would tell us.

We also considered translating the C# to JavaScript. The translator would have had to handle every language feature the mod uses, and its output would have needed its own tests.

Browsers don’t run C#, but they do run WebAssembly, and Microsoft publishes a .NET runtime built for it. That let us compile the mod’s own source files for the page. We couldn’t bring RimWorld with them. Its code and artwork aren’t ours to publish, so we wrote a small stand‑in for the parts of the game that the machines call. It has a map grid, a clock, items, animals and a way to draw a mesh.

<!-- decision-figure: live-pens.gif -->

[![Two slaughterhouses in a browser scene, each pulling an animal out of its own pen and sending carcasses along a shared belt](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/website/live-pens.gif?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/website/live-pens.gif)

*An early version of the scene, captured from the page. The mod’s code moves the claws, hatches and belts. We drew the animals, fences and floor for the site and wrote the routine that walks the animals around.*

The scene places the two buildings, opens the gates and lets the animals wander. It can change the power or the herd limits through the same settings a player has. It never moves a claw. The slaughterhouse chooses an animal, pulls it in, closes the hatch and waits for a free cell on the belt, all in the code that does this in the game.

In the first version both kinds of animal shared one pen. We gave each machine its own and kept both at their basic range, so neither claw can reach over the fence. The [armoured slaughterhouse](armoured-slaughterhouse.md) stands at the lower pen. A visitor can still send a boomalope to the ordinary one above it and watch what the explosion does.

When the mod draws something in the game, it hands over a mesh, a material and a few values. The stand‑in writes the same calls into one long list of numbers for each frame, and a short program in the page draws them. That program knows nothing about slaughterhouses or conveyors.

The drawing instructions also need a small conversion. The game uses a version of the shader language called GLSL 450. The browser accepts GLSL ES 3.00 through WebGL 2. One difference matters when we draw many copies of a part. The game can supply a list of drawing values whose length varies. For that kind of list the website sets aside space for 960 groups of four numbers.

We kept the conversion in the site build. If a shader starts using a layout the converter cannot read, the build stops and names the file. We also keep the original line numbers when we join several pieces of shader code. That lets us trace a browser error back to the line we need to change in the mod.

<!-- decision-figure: live-belts.gif -->

[![Steel, wood and blue goods passing through a turntable and two tunnels in a browser scene](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/website/live-belts.gif?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/website/live-belts.gif)

*The conveyor scene. The [turntable](one-turntable.md) picks an exit by the filters and priorities it uses in the game.*

We tried two changes to find out whether the page really followed the mod. In a copy of the mod we raised the slaughterhouse’s processing time from 120 to 900 ticks and built the site again. In 40 seconds it delivered 4 carcasses where it had delivered 15. Then we deleted a source file that the scene needed. The build stopped and named the file.

The mistakes that got through were in our own part of the work. After we added the fish farms, we saw that the water in the tanks was upside down, and so were the screens of the drone stations. The game counts the height of a picture from the bottom, and our page had been counting from the top. We changed that one rule. The glow of the batteries and the screen of the research terminal turned over as well. We had not noticed that they were wrong.

Moving between articles also made the browser freeze, for anything from 0.3 to 1.8 seconds. The page was preparing the machines and their shaders on the same thread that handled scrolling and clicks. We moved the whole scene to a separate thread. After that the longest pause we measured was 0.06 seconds, with a single pause of 0.1 seconds the first time a scene opened.

The scenes started with 52 of the mod’s source files. By the time the guide had 30 articles there were 181. When we changed how stacks pass from one belt to the next in the mod, the next build used the new code, and we didn’t have to touch the conveyor scene.

The text beside the scenes had the same weakness as a copied animation. A power figure typed by hand stays there after the machine changes. We replaced almost 800 numbers in the articles with the names of the fields they came from. If a field disappears, the build stops and says which article was using it.

Some changes still need a hand. When we moved a few shared numbers into a file of their own, we had to add that file to the site’s list. A new kind of machine needs a scene, and often another piece of the stand‑in.

There is no colony behind these pages. Nobody has to haul the meat or repair the machine after an explosion. We also hurried a few things along. The auger and pulse drills find something 40 times as often as they would in the game, and the page says so. The plasma drill beside them needed no help. It runs at the speed of the game.
