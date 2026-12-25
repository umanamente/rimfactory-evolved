# From Thornsworth’s Pegasus to five sculptures and three steles

<!-- summary: The memorial to Thornsworth, an artist and developer of the earlier mod: five sculptures that the art machine can print and three steles that anyone can build. -->

The art machine in Project RimFactory Revived had a sculpture of its own. We found the drawing, its title and the dedication in the mod. We then tried to get the machine to produce it.

We ran 2,500 large sculpture orders through the production code, skipping the time it took to work on each piece. Fifty came out as Masterworks. None of them showed the Pegasus.

The game packed each finished sculpture into a crate for hauling. By the time the memorial code checked the product, the object it received was the crate. It was looking for a large sculpture. Even when the machine had just made one, the two types could never match.

<!-- decision-figure: tribute-old.png -->

![The original art machine next to the blue Pegasus and its trail of cupcakes](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/historical/thornsworth/legacy.png?raw=true)
![The original sculpture selected, with its title and artist visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/historical/thornsworth/legacy-card.png?raw=true)

*The inherited artwork in RimWorld 1.7.5041. For these two pictures we passed the sculpture inside the crate to the original memorial code. The title appeared as Thornsworth’s Pegasus and the artist as Thornsworth.*

That explained why we could find the picture in the files and still miss it in the game. We could have stopped after correcting the check. While looking through the original descriptions we found several quite different subjects for a memorial.

Thornsworth was an artist and developer on Project RimFactory Revived. His work included the conveyors and splitters. The description of his art machine mentions how much he enjoyed 3D printing. The original dedication describes a Pegasus surrounded by friends, with cupcakes falling behind it.

We started with a list of 64 ideas. Some were different ways of drawing the same object. Others were short descriptions of scenes we could turn into sculptures.

<!-- decision-figure: tribute-heart.png -->

![An early idea with a heart taking shape under a print head](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/concepts/heart.png?raw=true)
![An early figure-eight conveyor carrying a single cube](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/concepts/loop.png?raw=true)
![An early winged cupcake on a small base](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/concepts/cupcake.png?raw=true)

*Three early drawings. We kept the loop and the little cube. The heart and the winged cupcake did not go into the collection.*

For the printer we decided to show the whole machine, including the spool and the carriage. The machine could then make a small copy of itself. In the description of **3D printing** a little [gray goo](https://en.wikipedia.org/wiki/Gray_goo) collects on the copy’s print bed and doubles overnight.

We kept the horse from the original dedication. Fine lines run across the neck and flanks of **Pegasus** so that the player can count the layers of a 3D print. We added those lines to the new drawing to connect the two subjects.

<!-- decision-figure: tribute-sheet.png -->

![The first layout of five portable sculptures above three stone monuments](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/tribute-sheet.png?raw=true)

*The first sheet with all eight designs together. We used it as the reference when drawing the pieces separately on transparent backgrounds.*

The plan on the table in **A shared drawing** is a conveyor. Three people have left different notes in the margins. In **From hand to hand** the plan passes between two mechanical arms. We drew the moment when the second arm has taken the weight and the first is still holding on. The description explains how Thornsworth’s teammates continued the work after he died.

<!-- decision-figure: folio-Printer.png -->

![3D printing, with the spool feeding the print head](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/Printer.png?raw=true)
![One more circuit, with a single cube on the near bend](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/InfinityBelt.png?raw=true)
![From hand to hand, with both grippers holding the plan](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/Handover.png?raw=true)
![A shared drawing, with three people at the table](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/SharedPlan.png?raw=true)
![Pegasus, with the print layers visible along its flanks](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/Pegasus.png?raw=true)

*The five separate illustrations before material colours, shadows and [gold dust](gold-dust.md). Open a drawing to see the original line work.*

<!-- decision-figure: dust-approved.mp4 -->

[![The five finished sculptures with gold particles rising around the bases](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/dust-approved-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/dust-approved.mp4)

*A full cycle of the finished effect. The five pieces here appear in a different order from the original sheet.*

We also wanted the old conveyor to be recognisable on its own. A tall stone stele gave us room to show how the links spread out at the bend. The other two monuments use the outline of a wing and the two branches of a splitter.

<!-- decision-figure: folio-AncientConveyor.png -->

![Ancient conveyor, with the links spreading apart at the bend](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/AncientConveyor.png?raw=true)
![Pegasus’s wing, cut to the outline of the feathers](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/PegasusWing.png?raw=true)
![Splitter, with two branches above one feed](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/memorials/thornsworth/approved/Splitter.png?raw=true)

*Ancient conveyor and Splitter each take 125 stone blocks and occupy two by two cells. Pegasus’s wing takes 250 blocks and occupies three by three.*

That left us with two ways to put the memorials in a colony. After researching Complex furniture, any builder can put up the three steles as often as needed. The builder gets the credit. The five smaller works come from [Thornsworth’s art machine](legendary-masterworks.md) and each can be printed only once in a save.

<!-- decision-figure: cast-menu.png -->

![The construction menu with Ancient conveyor, Pegasus’s wing and Splitter](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/cast-menu.png?raw=true)

*The three buildable monuments share a button in the Misc menu. We used the ancient conveyor for the main button and the drawing of each stele for its own entry.*
