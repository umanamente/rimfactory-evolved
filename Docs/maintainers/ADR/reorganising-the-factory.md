# How we reorganised the factory without breaking existing saves

<!-- summary: A bend in a conveyor led us through seven parts of the project. We moved the files together and checked that an existing colony could still find the belt, its picture and its settings. -->

We drew a conveyor two cells north and three east. Counting the starting cell, the line had six sections. The first two pointed north and the other four pointed east. A small test could check those directions without launching RimWorld. We still had to open the game to see where the arrow turned under the pointer and whether the instruction beside it described the right gesture.

[![An early build of the placement tool](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/draw-stroke-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/draw-stroke.mp4)

*An early build of the placement tool. Watch the arrow in the cell where the pointer changes direction.*

To change that one gesture we had to follow the pointer through the code, look at the drawing, read the English instruction and find the tests. The project kept those files in different places. Opening the folder with the belt pictures also gave us the pictures of transfer arms. Opening the folder with the belt code told us very little about which picture a player would see.

We considered giving each building a folder. That left us with a question about the three belt speeds. Which of them would own the tool for drawing a corner? All three used the same gesture, instruction and test.

We chose the conveyor system as the unit. The surface belts, wall sections, tunnels and turntables went together. The transfer arm beside a belt has different placement rules and went into a neighbouring module.

![The belt and turntable share a source folder · 1](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/Belt1.png?raw=true)
![The belt and turntable share a source folder · 2](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/rotor-icon.png?raw=true)
![The belt and turntable share a source folder · 3](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/Arm1.png?raw=true)

*The belt and turntable share a source folder. The arm has its own. The installed pictures still go to the same place in the game.*

<details>
<summary>The seven paths we followed for one conveyor</summary>

The right column starts in `Modules/Logistics/Conveyors`. The two tests cover different parts of the change. One checks a turn without opening the game. The other runs a line in RimWorld.

| File | Before the move | Inside Conveyors |
| --- | --- | --- |
| Placement | Source/ProjectRimFactory/AutoMachineTool/BeltStroke.cs | Code/Construction/BeltStroke.cs |
| Unit test | Source/ProjectRimFactory.Tests/BeltStrokeTests.cs | Tests/Unit/BeltStrokeTests.cs |
| In-game test | Tests/MachineTests/ConveyorTiming.cs | Tests/Integration/ConveyorTiming.cs |
| Definition | Defs/ThingDefs_Buildings/Buildings_Logistics.xml | Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml |
| Texture | Textures/Transit/Belt1.png | Graphics/Textures/Belt1.png |
| Vertex shader | Shaders/Map/RFE_TransitBelt.vert.glsl | Graphics/Shaders/Map/RFE_TransitBelt.vert.glsl |
| Instructions | Languages/English/Keyed/BeltControls.xml | Localization/English/Keyed.xml |

The file that defined the buildings had 26 entries. Sixteen belonged to conveyors, seven to transfer devices and one each to ports, refuelling equipment and hoppers. We separated the entries for editing and had the build put them back in their original order. That let us compare the list the game received before and after the move. An add-on looking for an entry in the old list could still find it.

</details>

The next decision concerned the map itself. A conveyor needs to know which section comes next. A farm drone needs to know which growing zone covers a cell. Both answers were kept in a file called `PRFMapComponent.cs`. RimWorld also calls this component on each tick, one step of the simulation.

We wanted to see what happened on a tick in one place. We also wanted to find the belt connections beside the code that changes them. Putting the whole file in **Core** would have brought the details of farming and storage with it. Giving every family of machines its own map component would have changed the objects the game created.

<!-- decision-widget: route -->

| Before | What it does | After |
| --- | --- | --- |
| PRFMapComponent.cs | Update the map each tick | Core/Runtime/Map |
| PRFMapComponent.cs | Find the next belt section | Modules/Logistics/Conveyors |
| PRFMapComponent.cs | Look up a growing zone | Modules/Drones |
| AutoMachineTool | Draw freight on belts and arms | Modules/Logistics/Shared |
| Patches/RT_Fuse.xml | Add the two optional breakers | Compatibility/Mods/RTFuse |

<!-- /decision-widget -->

We kept the entry point in Core and moved the declarations for the machines into **Modules**. C# lets us write several parts of a class in different files. The compiler reads the parts together. A saved map still has one `PRFMapComponent` handling this work.

The grid used by farm drones illustrates the distinction. The Drones module declares `DroneFarms`. Core still creates the grid with the map and releases it when that map goes away. The move changed where we find the declaration. It left the lifetime of the grid alone.

<!-- decision-widget: class -->

On 20 December, the 324-line file became nine partial declarations. The entry point stayed in Core. The other eight went to Conveyors, Drones, Memorials, Assemblers, RecipeDatabase, Ports, Storage/Shared and StorageUnits. The compiler still produces one type.

| Member | Before the move | After the move |
| --- | --- | --- |
| MapComponentTick() | PRFMapComponent.cs, line 280 | PRFMapComponent.cs, line 159 |
| NextBeltCache | PRFMapComponent.cs, line 38 | PRFMapComponent.Conveyors.cs, line 12 |
| DroneFarms | PRFMapComponent.cs, line 14 | PRFMapComponent.Drones.cs, line 12 |

<!-- /decision-widget -->

There was a smaller question about sharing. A transfer arm and a belt both draw moving freight. They can collect the visible loads in a section of the map and draw them together. A research terminal has no use for that operation. We put the drawing code in `Modules/Logistics/Shared`, where another device that moves freight can use it.

<details>
<summary>How a belt and an arm share the same drawing code</summary>

[![Two generations of transfer arms moving cargo around a corner](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/arm-corner-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/arm-corner.mp4)

*The arms and belts have separate controls. The same drawing code accepts both kinds of equipment when it prepares a section of the map.*

</details>

We tried the same rule on two circuit breakers. They appear in the Power menu when RT Fuse is active. In the old tree we could find the sparks in the compatibility folder, but the file that added the breakers lived under `Patches`. The code that moved their copper blades was under `Source`.

We brought the patch, drawings and tests together in **Compatibility**, under the name of the other mod. Then we followed the sparks back to the two shader programs that draw them. Ordinary industrial machines use those programs too. We left the programs in `Modules/Industry/Shared`. The RT Fuse folder contains the instructions that give the breakers their particular effect.

<details>
<summary>The two breakers, their sparks and a translation shared by two mods</summary>

![Construction icon for the 30k breaker](../../../Compatibility/Mods/RTFuse/Graphics/Textures/Breaker30kIcon.png)
![Construction icon for the 300k breaker](../../../Compatibility/Mods/RTFuse/Graphics/Textures/Breaker300kIcon.png)

*The two Power menu icons. We check them separately from the pictures of the switches on the map.*

We kept the two ways the game finds those files. RimWorld reads the XML patch from the ordinary Patches folder. The patch looks for RT Fuse before adding the two building definitions. A separate rule makes the folder with the graphics and translations available when the mod with the ID `ratys.rtfuse` is active. Moving the patch into the same source folder as the drawings left both checks in place.

<!-- decision-figure: breakers -->

[![Trip and reset](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/rt-fuse/RT-Fuse-in-game-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/rt-fuse/RT-Fuse-in-game.mp4)

[![Spark test](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/rt-fuse/RT-Fuse-sparks-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/rt-fuse/RT-Fuse-sparks.mp4)

*The earlier trip and reset test and the later spark test. The 30k breaker is on the left. The two gaps on the 300k breaker can spark independently.*

Then we came to a set of recipe translations for stone. One catalogue was needed when either Cupro’s Stones or Extra Stone was active. Putting a copy in each folder would give us two copies of the same translation when both mods were enabled. We kept one copy under `Compatibility/Shared/Stone`. The patch specific to Cupro’s Stones stayed with that mod.

| Active mods | RT Fuse graphics | CuproOrExtraStone catalogue |
| --- | --- | --- |
| None | Off | Off |
| RT Fuse | On | Off |
| Cupro’s Stones | Off | On |
| Extra Stone | Off | On |
| Both stone mods | Off | One copy |
| All three | On | One copy |

*Two independent load rules for RimWorld 1.7. The examples assume Revived and Lite are disabled.*

</details>

We could now find the picture of the first belt beside its code. Its definition still asked the game for `Transit/Belt1`. We could change our own references with a search through the project. We had no way to make the same edit in every add-on using that drawing.

We gave each module a short file called `Module.xml`. We had considered keeping a list of modules in the build project, but then every move would also require an edit to that list. The build finds the files by walking the source folders. In the conveyor module the file gives its name, `Logistics.Conveyors`, requires `Logistics.Shared` and sends everything in `Graphics/Textures` to `Textures/Transit`. A new picture in that folder travels with the others. RimWorld still opens `Textures/Transit/Belt1.png`.

<details>
<summary>How the build checks a module and places its pictures</summary>

The two parts of `Logistics.Conveyors` correspond to the folders `Logistics/Conveyors`. The build checks the name against the directory, checks that the required module exists and follows the dependencies to make sure they never lead back to the starting point. It can then collect the C# files in `Code` without listing them individually.

A rule that moves a whole directory works for the belts. The auger drill needs a more precise rule.

The drill housing has an opening for the rotating screw. The build embeds the moving part as `AugerMkI.mesh`. The construction button needs the whole machine before it has started moving. A second, smaller picture appears in the expanded list.

![The opening in the housing and the assembled preview · 1](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-case.png?raw=true)
![The opening in the housing and the assembled preview · 2](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-final.png?raw=true)

*The opening in the housing and the assembled preview. The [auger study](the-304-triangle-auger.md) shows how the blade moves inside that space.*

The artist edits `Graphics/Art/Sources/AugerMkI.svg`. We keep the exporter and the finished pictures with that source so a change to the rim can be checked against the moving screw and both menu pictures. Someone building the mod can use the finished images without installing the drawing tools.

![Two more examples · 1](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-final.png?raw=true)
![Two more examples · 2](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/drill-PlasmaPreview.png?raw=true)

*Two more examples. The previews belong to the mining module in the source tree. The game has always looked for these Evolved pictures under Industry/Drills.*

| Source under Graphics/Textures | Path in the installed mod |
| --- | --- |
| Drill.png | Textures/Industry/Drill.png |
| AugerMkIPreview.png | Textures/Industry/Drills/AugerMkIPreview.png |

The two images start in the same directory and finish at different depths. We listed their destinations separately. The smaller menu image is `AugerMkIIcon.png`.

</details>

On 20 December the build found 50 gameplay modules and 54 compatibility modules. We considered compiling each into its own library. Our survey found 43 areas with dependencies in both directions. The belt could refer to the map component while a field of the map component referred to a belt. Splitting them into different projects would have required changes to those interfaces at the same time as the move.

We kept the factory in `ProjectRimFactory.dll`. During the move the compiler could read the remaining files in their old locations alongside the ones we had moved. One small library did have a reason to load separately. If the player enabled Revived as well, the [conflict warning](two-factories-enabled.md) had to work while the Evolved machinery stayed out of the game.

A belt marked as the end of the line shows why keeping the old names mattered. The game still looks for `PRF_Conveyor_Simple_I` and the XML still names `ProjectRimFactory.AutoMachineTool.Building_BeltConveyor`. Inside the class the setting is called `isEndOfLine`. A save records it as `isEOL`. Losing that key would silently give the setting its default value of false. A test using an ordinary middle section could pass every time. Checking the last section with the switch on would reveal the loss. We also kept the public method names used by add-ons and the names of models stored inside the library.

A different error could survive a successful compilation. The drill could have an older screw inside the library even though its new model was on disk. We included the model names and contents in the decision to recompile. The packager then opens the finished library and compares the bytes of `RFE.AugerMkI.mesh` with the source model.

<details>
<summary>Four possible screws and the checks on the finished package</summary>

![Four versions of the screw considered during development](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-meshes.png?raw=true)

*Four versions of the screw considered during development. Several different meshes could have occupied the same named resource.*

A valid picture can still collide with a picture from another module. A difference in capitalisation can work on Windows and fail on a case-sensitive installation. An optional folder can have all the right files and no rule that loads them. The packager checks these conditions in a temporary directory before replacing the previous package. Its list of files records the source and checksum for each entry.

</details>

We built the package from a fresh checkout using the .NET 10 SDK and reference assemblies for the game. The first build compiled the factory once. The second build reused the library because its inputs were unchanged. The two file manifests matched byte for byte.

Comparing that clean copy with the development machine gave us 419 text files with different bytes. We checked the differences. One copy used two characters to end a line and the other used one. The paths and owners of all 2,405 entries agreed.

<details>
<summary>What the final checks covered</summary>

The last two builds of the packaging change had identical method bodies for all 8,308 methods in the main library and 99 in the warning library. This comparison covers those two builds only.

| Check on 20 December | What we compared |
| --- | --- |
| Clean checkout | Built without the local planning directory |
| Second package | Compared its file manifest with the first |
| Offline tests | 982 unit tests and 119 performance tests |
| Artwork tools | 21 Node tests |

The clean checkout did not need the local planning directory or a running copy of RimWorld. We tested the art tools separately, including an exporter with two destinations. The [colony migration test](first-delivery-after-revived.md) checks what an existing workshop actually does after loading.

</details>

We could now change the tool that draws a corner and see its test, artwork and instructions together. The player loading a line built before the move could still find its last section under the same name, with its original setting.
