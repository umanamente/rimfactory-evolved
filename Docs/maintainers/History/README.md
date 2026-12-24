# Project history

The first machine worked at an ordinary colonist’s bench. Much of the history of RimFactory follows from that idea. Once a machine could carry out a bill, it needed ingredients, somewhere to put the result and a way to move things between the two. The people who worked on those problems left their mark on the art as well as the code.

[Origins](#the-first-workbench) · [Revived](#revived) · [Thornsworth](#thornsworth-and-the-conveyors) · [Later releases](#maintaining-revived) · [Evolved](#rimfactory-evolved) · [Contributors](#people-behind-the-work) · [Sources](#reading-the-evidence)

## The first workbench

**7 April 2017.** In the [original Ludeon forum thread](https://ludeon.com/forums/index.php?topic=31570.0), spdskatr described a larger automation project inspired by early Factorio. S.A.L. stood for *Station Automation and Logistics*. It occupied the interaction cell of an ordinary workbench and ran the bench’s bills. The dependence on that single cell still matters when [a workbench is removed](../ADR/workbench-repairs.md).

| Date | What changed | Evidence |
|---|---|---|
| 10–14 May 2017 | Maintenance and energy-saving periods appeared. Models traded speed against quality, and automation gained its own research path. | S.A.L. `41f53a03`, `e2532ec9` |
| July 2017 | notfood proposed another assembler that worked directly with bench bills. | S.A.L. `c51e8409` |
| 22 October 2017 | spdskatr published a common Project RimFactory repository bringing three earlier mods together. The imported work includes earlier author dates. | Project RimFactory `f5ff2b9` |
| 1–20 November 2017 | The recipe database was completed on 1 November. A learning assembler followed on 16 November. The B18 version reached the Workshop on 20 November. | `6d81162`, `e40df9c` and the B18 listing |
| 29 January–4 February 2018 | bradleykins gave the Smart Hopper minimum and maximum stock levels. spdskatr began building input and output ports the next day. | `bbdbc3f`, `a34f447`, `bbcab8b` |
| 29 April–17 June 2018 | Drone work progressed from a prototype to job logic, applications and research. The B19 public beta appeared on 17 June. | `4f41a36`, `e920d0c`, `4d7fbc0` |
| 11 November 2018 | The RimWorld 1.0 release split the project into Core, Storage, Drones and Insanity. Core was required. | Original release 1.0 |
| 2 January 2019 | The last tagged release of the original line updated Harmony. | Original release 1.0.7 |

## Revived

**24 March 2020.** zyMex (zymex22) began Project RimFactory Revived for RimWorld 1.1. The first Revived commit, `132ed54e`, predates the archival of the original repository by three months. The two histories overlap.

| Date | What changed | Evidence |
|---|---|---|
| 3 April 2020 | zyMex credited AbnerChen for the sources incorporated into the revival. | Revived `f3b1aac4` |
| 9–10 April 2020 | Nobo (nullre), the author of NR_AutoMachineTool, ported miners, pullers and slaughter machinery. These machines shared infrastructure that could be extended to more jobs. | `71b4f130` and the [April Workshop notes](https://steamcommunity.com/sharedfiles/filedetails/changelog/2033979700?p=12) |
| May–June 2020 | Nobo and Little White Mouse worked on storage, production and performance. The June 2.2 releases added Stoneworks, metal processing and the growing-zone puller. | Revived 2.2.0–2.2.1 |
| 25 June 2020 | spdskatr archived Project RimFactory and directed readers to Revived as its successor. | Original project `9a850ab`, README |
| 22 July–6 August 2020 | Sn1p3rr3c0n’s first changes appear in the reviewed history in July. The Workshop version added RimWorld 1.2 support in August. | Revived `2a0c7fa8` and Workshop history |

## Thornsworth and the conveyors

The September changes show why a Git author list alone misses contributors. **Little White Mouse** committed the new belt implementation on **5 September 2020** (`a72cf58e`). On **15 September**, the same account committed the belt and splitter textures (`e48f56f3`). The commit specifically names **Thornsworth** as the artist.

The team also remembered Thornsworth as a developer. The [description of his art machine](../../../Modules/Industry/ArtPrinter/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml) records his enthusiasm for 3D printing and for making art with assemblers. The [original memorial text](../../../Modules/Memorials/Localization/English/Keyed.xml) pairs a Pegasus and cupcakes with a personal farewell. The December release confirms his death in 2020. The unusual spelling of the date in the game text makes it an unsuitable source for an exact calendar day.

| Date | Event | Evidence |
|---|---|---|
| 12 October 2020 | Revived 2.4.7 expanded drone jobs, work areas, range controls and emergency shutdown. | [October Workshop notes](https://steamcommunity.com/sharedfiles/filedetails/changelog/2033979700?p=6) |
| 1 November 2020 | S.A.L.-style robots returned. The team chose Nobo’s port, with help from Little White Mouse and Sn1p3rr3c0n. | Issue 126, change 223, merge `5f7227df` |
| 8 November 2020 | zyMex added a tribute to Thornsworth. | `e4ce3050` |
| 9 November 2020 | Little White Mouse committed the first special sculpture implementation for the memorial. | `2aee1e6a` |
| 16 November 2020 | The Clockwork Principle welcome text was revised to remember Thornsworth and Nobo. | `ea79a996` |
| 29 December 2020 | The team dedicated the update to Thornsworth. The release brought together his belt and splitter artwork, Little White Mouse’s conveyor code, storage changes, S.A.L. robots and a hidden tribute. | [Release announcement and credits](https://steamcommunity.com/sharedfiles/filedetails/changelog/2033979700?p=6) |

| The hidden work in the inherited implementation | The Evolved collection |
|---|---|
| [![Original art machine and Thornsworth’s Pegasus](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/historical/thornsworth/legacy.png?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/historical/thornsworth/legacy.png) | [![Five sculptures and three stone monuments during the first Evolved lighting tests](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/gameplay/thornsworth/noon.png?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/gameplay/thornsworth/noon.png) |

*Both are later test captures. The left image required a diagnostic reproduction on RimWorld 1.7. The right shows the first Evolved material pass.* [The memorial article](../ADR/thornsworth-prints.md) explains why the old work was difficult to encounter and how the two drawings of a conveyor became stories about a team. [The gold effect article](../ADR/gold-dust.md) shows the final moving effect.

## Maintaining Revived

| Date | Changes | Release or revision |
|---|---|---|
| 24 January 2021 | The I/O Pusher, specialized tier-four assemblers and a revised recipe tab appeared. The choice between speed and quality went back to early S.A.L. | [January Workshop notes](https://steamcommunity.com/sharedfiles/filedetails/changelog/2033979700?p=5) |
| 5–19 July 2021 | Sn1p3rr3c0n worked through the RimWorld 1.3 transition, from compilation to in-game behavior and language files. | Issue 463, `35d2eedd` through `0c7e74cf` |
| 21 October 2022 | Support for RimWorld 1.4 arrived alongside storage, drone and assembler changes. | 2.7.3 · `154b5f47` |
| 2 April–5 September 2023 | Drone creation, conveyor rendering, storage and job searches received further work. | 2.7.8–2.8.0 · `e4adae04`, `1fb874e5` |
| 24 February 2024 | zyMex updated the README to name Sn1p3rr3c0n as the current maintainer. This dates the written acknowledgment. The handover itself may have been gradual. | README `2d6ccae6` |
| 28 April 2024 | Version 2.8.4 added RimWorld 1.5 support. Later releases improved digital storage and integrations. | 2.8.4 · `a1a46625` |
| 5 May 2025 | Sn1p3rr3c0n merged a Russian localization correction from Umanamente, who later began Evolved. | Change 833 · `5260aeea` |
| 23 July–3 October 2025 | The 2.9 line added RimWorld 1.6, Odyssey and gravship support. Several machines moved to the game’s standard worktable model. | 2.9.0–2.9.4 · `288f21ea`, `9586fbd2` |
| 5–15 October 2026 | A change credited to Molth in the project records improved refresh performance in high-capacity digital storage. The Git author field reads Nevin. The last 1.6 release followed. | Change 940 · `8b13e1ae`, 2.9.6 · `c08ee82f` |
| 25 October 2026 | Revived 3.0.0 targeted RimWorld 1.7. This is the version from which Evolved began. | 3.0.0 · `ede0db65` |

## RimFactory Evolved

In December 2026 Umanamente submitted four changes to Revived. The first addressed a hauling crash involving the last slot of a digital storage unit. The others added tests, bounded the recurring work of farming drones and repaired localization. The proposals used AI-assisted development. After the submissions were declined, Umanamente continued the work in Evolved.

| Date | Event | Evidence |
|---|---|---|
| 13–14 December 2026 | The proposals were opened on 13 December in Pacific time, 14 December UTC. The Evolved history preserves the Revived 3.0.0 starting point and early fixes. | Revived proposals 957–960, Evolved `38dccce`, `545a087`, `d252ece` |
| 16 December | The hidden memorial became [five collectible sculptures and three steles](../ADR/thornsworth-prints.md). Illustrated letters, series navigation and [the final gold effect](../ADR/gold-dust.md) followed. | `f8ad024`, `ff1fe08`, `0423bb0`, `5069265`, `e988ecc` |
| 18 December | Conveyor rendering gained [a separate clock for the surface](../ADR/conveyor-animation-speed.md). | `9a3eec4` |
| 19–20 December | Direct belt drawing expanded to construction plans. Wagon movement and supply upgrades, seven more languages and a feature-based source layout followed. | `dae0a45`, `8703c00`, `f8fc50a`, `333b2b9`, `f2e8607` |
| 21 December | [Tunnel planning and repair](../ADR/drawing-belts.md) joined manual routing. The documentation was organized [by audience](../ADR/README.md). | `4584769`, `edf51e9` |
| 22 December | Large belt fields were measured and short clips of the demonstration colony were recorded. | `58fa14e`, `488de16` |

These are development dates. A commit can precede a player-facing release by weeks or months.

## People behind the work

The main timeline follows maintainers and major changes. Other work becomes easier to see by following a particular system across releases.

| Area | Contributions documented in the project records |
|---|---|
| Cooking and drones | Madara Uchiha worked on automated cooking, including food poisoning and quality, and on drone behavior. |
| Storage and logistics | bradleykins added hopper limits. Riderfighter’s history and gabearro’s change 287 document work on the storage tab. Sean Teague contributed conveyor, wall and transition textures. |
| Industrial artwork | Argon drew AI chips and machine frames. Madman666 contributed digital storage art. Daemon976 contributed art, recipes, aquaculture work and logistics testing. |
| Language support | Natsu_Zirok worked on the original Russian catalog in 2018. Dango998 contributed Simplified Chinese to the original project. Revived credits 十里小飞 for Simplified Chinese and AbnerChen for Traditional Chinese. Lucas559-noob contributed Brazilian Portuguese in 2020. |
| Editing and compatibility | InsanityPrelude revised help, names and compatibility patches. misos1 edited English text and historical names in change 742. feeddanoob worked on refrigeration and other integrations in change 641. |
| Testing and support | The project credits include Malkav, Extrien, AerosAtar and the Workshop volunteers. Many reports and checks left no code commit under the tester’s name. |

See the [credits](../../../CREDITS.md) for additional contributors and [third-party notices](../../../THIRD_PARTY_NOTICES.md) for licensing information.

## Reading the evidence

- Short hashes identify revisions in the project named in each section. The early S.A.L., Project RimFactory, Revived and Evolved histories have separate revision spaces. Evolved hashes refer to the development history before the source release. This repository starts from a single commit and does not contain them. The original and Revived snapshots reviewed here end at `9a850ab` and `ede0db65` respectively.
- Dates use the event being described. Release dates follow the release record, code dates follow the recorded change, and proposal dates specify the time zone where it matters.
- A commit identifies who recorded a change. Where the message or [Workshop credits](https://steamcommunity.com/sharedfiles/filedetails/?id=2033979700) name an artist, translator or earlier author, the attribution follows that evidence.
- The contemporary [machine description](../../../Modules/Industry/ArtPrinter/Data/Defs/ThingDefs_Buildings/Buildings_Industry.xml) and [memorial text](../../../Modules/Memorials/Localization/English/Keyed.xml) preserve what the team chose to say in the game. The later Evolved stories interpret those memories.

[Maintainer guide](../README.md) · [Architecture decision records](../ADR/README.md)
