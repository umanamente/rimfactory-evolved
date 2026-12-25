# How we checked the licences for the code and artwork

<!-- summary: How the origin and licenses of the code and pictures from Project RimFactory Revived were checked. -->

When we started RimFactory Evolved, we wanted to keep the machines in existing colonies working. We also wanted to know which parts of Project RimFactory Revived we could carry into a new distribution. We started with the [licence in the Revived repository](https://github.com/zymex22/Project-RimFactory-Revived/blob/ede0db655d1f97120a6b42da265716919537ccf2/LICENSE).

The [MIT licence](https://opensource.org/license/mit) let us modify and redistribute the software it covered. That gave us room to keep the factory code, change how it worked and replace the artwork. We had to keep the copyright and permission notices with copies or substantial portions of that software. We kept the full notice for Revived from 2020 and the one for the original Project RimFactory from 2017.

We fixed the revision we were comparing against and made an inventory. For each file we recorded the path, a checksum and the revision that supplied those particular bytes. We then looked for a credit in the file itself, a reference in the project documentation or an earlier copy in another project. Sometimes a short comment at the top of a class told us more than the history of the whole folder.

One example was the component that draws a second layer on a building. Its header pointed to two files in RimFridge and credited vendan. We followed the links back to [the RimFridge revision they came from](https://github.com/KiameV/rimworld-rimfridge/blob/09e15aeef1c702dd729f267e4b51016edbb6f63f/LICENSE). That version had an MIT licence with a 2017 copyright notice for Travis Offtermatt. We kept the code, the source references and a separate copy of that notice.

The class that remembered original settings pointed to [Little White Mouse’s Deep Storage](https://github.com/lilwhitemouse/RimWorld-LWM.DeepStorage/blob/abad0836d3c9764e52ecff1d6efe9f680bd7eb1a/README.md). The project listed GPL 3.0 and also offered the relevant authors’ code under the LGPL. We wanted to keep the implementation in Evolved under MIT terms. We [wrote a replacement](keeping-definition-defaults.md) and tested it against the calls that the settings code already made.

<!-- decision-figure: audit-mini.png -->

![The redrawn miniature drone station with the split hatch and service panel](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/audit-mini.png?raw=true)

*The Evolved mini station. Its earlier counterpart gave us a useful test of how much we could establish from a PNG and its history.*

We took one of the small drone stations and tried to identify its artist. We found [the commit that added the drawing](https://github.com/zymex22/Project-RimFactory-Revived/commit/cbdc6017efbb2a41b8399ddf68be7c6672fe79fc) on 2 August 2020. The 300 × 300 PNG in our starting revision was still identical, down to the last byte. The repository already had the MIT licence at the time.

The commit told us who added the file. The credits named Scythe for earlier station textures, but those credits predated the mini station. We even found a 65 × 21 pixel section of the [original station’s control panel](https://github.com/zymex22/Project-RimFactory-Revived/blob/cbdc6017efbb2a41b8399ddf68be7c6672fe79fc/Textures/Drones/MiniDroneStation.png) on an [older smelter](https://github.com/zymex22/Project-RimFactory-Revived/blob/c0ce926d348fc4ef0095db30d793e485c4c934d9/Textures/Industry/smelter_t2.png). All 1,365 pixels matched. That established that the drawings shared a part. We still could not say who drew this particular station.

The [floor signs](drawing-floor-signs.md) gave us another reason to check the images separately. An old Photoshop file contained nineteen embedded illustrations. We could match two to individual catalogue entries. For the other seventeen we could not establish the individual authors and licence terms. The repository licence alone could not settle what rights had come with those illustrations.

We could have kept investigating the pictures one by one. We had already spent time tracing a single panel and still had gaps in the credits. We chose to make our own set of graphics for Evolved. That was a decision about which files we were comfortable distributing. MIT allowed us to make those changes without requiring us to redraw the artwork.

We kept the dimensions and connection points that mattered in the game. We used the old drawings as visual references and kept a record of that work. For some designs we supplied the original images to OpenAI ImageGen, then refined the results for use in the mod.

<!-- decision-figure: audit-drone.png -->

![The Evolved drone module](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/audit-drone.png?raw=true)
![The robotic arm on its component box](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/audit-arm.png?raw=true)
![The advanced AI core on its component box](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/audit-core.png?raw=true)

*The drone and two component boxes. We checked the design references as well as the files that went into the mod. A drawing could have influenced a small part of a box even after the original file had gone.*

In the December artwork review we traced 467 PNGs from that build. For 445 we could match the file bytes to the recorded output. For another 22 we compared the decoded pixels. Two programs can save the same picture with different compression. These checks told us which drawing had reached the game. We still needed the source records to explain where the drawing came from.

We kept the names of the artists and contributors in **Credits**, including people whose work we used as a reference. We put the terms, the sources we could identify and the remaining gaps in **Third-party notices**. Both travel with the mod alongside the licence texts. That way someone looking at the new station can find the earlier work without mistaking a credit for a claim that the same artist drew both versions.
