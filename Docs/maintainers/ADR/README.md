# Architecture decision records

The illustrated articles record the decisions made during the development of RimFactory Evolved, the prototypes considered and the reasons for the final designs. This index lists 91 articles.

[Project history](../History/README.md) · [Illustrated website source](https://github.com/umanamente/rfe)

## Browse by subject

[Machines, production and research](#machines-production-and-research) · [Mining and power](#mining-and-power) · [Drones and field work](#drones-and-field-work) · [Storage and smart ports](#storage-and-smart-ports) · [Conveyors and transfer arms](#conveyors-and-transfer-arms) · [Memorials and collections](#memorials-and-collections) · [Construction wagons](#construction-wagons) · [Artwork, interface and licensing](#artwork-interface-and-licensing)

[Project and architecture](#project-and-architecture) · [Saves and compatibility](#saves-and-compatibility) · [Machine controls and automation](#machine-controls-and-automation) · [Testing in RimWorld](#testing-in-rimworld) · [Language, website and releases](#language-website-and-releases)

### Machines, production and research

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 01 | [Four working positions for the research terminal](the-square-terminal.md) | 16 December |
| 03 | [Keeping furnace heat continuous across orders](between-two-batches.md) | 16 December |
| 09 | [Counting repeats across a group of assemblers](shared-repeat-counts.md) | 18 December |
| 10 | [Setting the warning lights on production machines](machine-warning-signals.md) | 18 December |
| 14 | [Containing explosions in the armoured slaughterhouse](armoured-slaughterhouse.md) | 17 December |
| 15 | [Reporting exceptional items from quantum assemblers](quantum-output-summary.md) | 17–18 December |
| 16 | [Showing where a cooker sends the meal](cooker-output-direction.md) | 15–16 December |
| 18 | [Repairing a workbench while S.A.L. is using it](workbench-repairs.md) | 16 December |
| 26 | [Keeping the grinder turning between orders](grinder-discs.md) | 16 December |
| 27 | [What to put in the food processor’s kettle](recipe-in-the-kettle.md) | 16 December |
| 28 | [Keeping the beer visible in the fermenting tank](fermenter-window.md) | 16 December |
| 31 | [Showing the workbench and the job on a S.A.L.](sal-display.md) | 18 December |
| 47 | [Why two settings produced the same key](keeping-definition-defaults.md) | 19 December |

### Mining and power

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 02 | [Choosing a 304‑triangle model for the auger drill](the-304-triangle-auger.md) | 15–16 December |
| 06 | [Choosing icons for the drill menu](drill-menu-icons.md) | 16 December |
| 25 | [Fading the light around a working drill](drill-lighting.md) | 16 December |
| 49 | [Reading the charge on a one-cell battery](reading-the-battery.md) | 14–15 December |

### Drones and field work

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 05 | [Sharing field searches between drones at one station](five-drones-one-field.md) | 16–17 December |
| 07 | [Opening the hatch before a drone lands](opening-the-drone-hatch.md) | 17 December |
| 24 | [Moving a station while its drones are working](moving-drone-stations.md) | 16 December |
| 33 | [Recalling drones from one station, a group or the whole map](drone-recall.md) | 18 December |
| 50 | [Keeping a flying drone above the machine display](drones-above-displays.md) | 16 December |

### Storage and smart ports

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 08 | [Matching a storage unit to its ports by colour](storage-and-port-colors.md) | 17–18 December |
| 13 | [Counting items and stacks in the storage panel](inventory-by-item.md) | 17 December |
| 19 | [Deliveries and withdrawals through one smart port](two-way-smart-port.md) | 18–19 December |
| 21 | [Keeping steel at the end of a line](keep-at-output.md) | 19 December |
| 29 | [Why a hopper leaves 75 steel on the floor](the-pickup-hand.md) | 19 December |
| 34 | [Keeping the Storage tab open through construction](storage-under-construction.md) | 20 December |
| 35 | [Linking a port to a store that is still on the plan](links-before-construction.md) | 20 December |
| 41 | [Merging two stacks inside a full store](merging-inside-storage.md) | 16 December |
| 42 | [What happened when we gave a colonist two portals](portal-experiment.md) | 19 December |
| 43 | [The last step into a digital store](smart-port-walking-cost.md) | 19 December |
| 70 | [Taking apart a store that is not empty](taking-apart-a-full-store.md) | 24 December |
| 71 | [What a port does when its store flies away](when-the-store-flies-away.md) | 24 December |
| 72 | [The meal behind the wall](the-meal-behind-the-wall.md) | 24 December |
| 74 | [Ten thousand stacks that nobody touches](ten-thousand-idle-stacks.md) | 24 December |

### Conveyors and transfer arms

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 11 | [Rotating the platform under the transfer arm](rotating-arm-platform.md) | 18 December |
| 12 | [Keeping conveyor markings readable at high speed](conveyor-animation-speed.md) | 17–18 December |
| 17 | [One turntable for merging and splitting belts](one-turntable.md) | 17–19 December |
| 22 | [Drawing a conveyor with the mouse](drawing-belts.md) | 20 December |
| 23 | [Why 150 units of chemfuel stopped at a tunnel entrance](missing-tunnel.md) | 21 December |
| 32 | [Setting both ends of a transfer arm](editing-an-arm-route.md) | 18–20 December |
| 44 | [Stopping a transfer arm while it still has power](extraction-and-power.md) | 18 December |
| 45 | [Editing three turntables with different connections](turntables-together.md) | 18 December |
| 65 | [Drawing 5,000 conveyor sections](drawing-five-thousand-belts.md) | 17–18 December |
| 67 | [Two ticks at every joint](two-ticks-at-every-joint.md) | 22 December |

### Memorials and collections

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 20 | [Gold dust for Thornsworth’s sculptures](gold-dust.md) | 16 December |
| 36 | [From Thornsworth’s Pegasus to five sculptures and three steles](thornsworth-prints.md) | 16 December |
| 37 | [How often should the art machine make a Legendary sculpture?](legendary-masterworks.md) | 16 December |
| 38 | [One copy of each design across the whole save](one-of-each.md) | 16 December |
| 39 | [Giving the Pegasus a shadow in the shape of its wings](sculpture-shadows.md) | 16 December |
| 40 | [What a discovery letter should remember](collection-letter.md) | 16 December |

### Construction wagons

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 04 | [Pricing construction wagons and their upgrades](the-ninth-upgrade.md) | 19–21 December |
| 30 | [Steering a three-cell wagon through a doorway](wagon-steering.md) | 19–20 December |
| 51 | [A stockpile that travels to the building site](a-wagon-as-storage.md) | 18–20 December |
| 52 | [Why two levels of automation gave us three wagons](three-wagon-bodies.md) | 19–20 December |
| 53 | [Ordering materials while the wagon stays put](ordering-while-parked.md) | 19–20 December |
| 54 | [Keeping supplies on board between jobs](pinned-cargo.md) | 19–20 December |
| 55 | [Filling one order from two digital stores](two-stores-one-order.md) | 19–20 December |
| 56 | [Why we dropped service zones for construction wagons](temporary-building-sites.md) | 19 December |
| 57 | [When two wagons should make the same trip](sharing-the-hauling.md) | 19–20 December |
| 58 | [Running the wagon planner without a map](a-planner-without-a-map.md) | 19–20 December |
| 59 | [Keeping a wagon moving between map cells](between-map-cells.md) | 20 December |
| 60 | [Parking on an unfinished floor](parking-on-blueprints.md) | 20 December |
| 61 | [Choosing one wagon upgrade at a time](upgrading-one-part.md) | 19–21 December |
| 62 | [A construction job beside the wagon](a-job-beside-the-wagon.md) | 20–21 December |
| 63 | [Clearing a road, returning spare steel and refuelling](outfitting-a-network-wagon.md) | 20–21 December |
| 64 | [A drone bay for the construction wagon](the-wagon-drone-bay.md) | 20 December |

### Artwork, interface and licensing

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 46 | [How we checked the licences for the code and artwork](checking-the-licenses.md) | 14–19 December |
| 48 | [Drawing 21 floor signs for a single cell](drawing-floor-signs.md) | 16–19 December |
| 66 | [Running the slaughterhouse in a web page](the-same-code-in-the-browser.md) | 22 December |
| 68 | [Filming a game that is paused](filming-a-paused-game.md) | 22 December |
| 69 | [A licence with a year in it](a-licence-with-a-year-in-it.md) | 22 December |
| 73 | [Why the film stuttered on one phone](why-the-film-stuttered-on-one-phone.md) | 23 December |
| 75 | [Release notes that a player can read](notes-a-player-can-read.md) | 24–25 December |

### Project and architecture

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 76 | [Why we started RimFactory Evolved](why-we-started.md) | 25 December |
| 77 | [How we reorganised the factory without breaking existing saves](reorganising-the-factory.md) | 25 December |
| 91 | [Where the CPU puts the steel and where the GPU draws it](where-the-steel-is.md) | 16–22 December |

### Saves and compatibility

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 78 | [The first delivery after switching from Revived](first-delivery-after-revived.md) | 25 December |
| 79 | [When two factories are enabled together](two-factories-enabled.md) | 25 December |
| 80 | [What happens when an add-on still asks for Revived](add-ons-that-require-revived.md) | 25 December |

### Machine controls and automation

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 81 | [When a farm station should send out a drone](sending-out-farm-drones.md) | 25 December |
| 82 | [Moving a workbench with its S.A.L. attached](moving-a-bench-with-sal.md) | 25 December |
| 83 | [Copying an order once or sharing it with a whole row](copying-and-sharing-orders.md) | 25 December |
| 84 | [Choosing the middle of a machine with two outputs](choosing-the-middle-output.md) | 25 December |

### Testing in RimWorld

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 85 | [How we checked that a colonist chose the delivery](checking-a-delivery.md) | 25 December |
| 86 | [Counting the blocks after a stonecutting order](counting-stone-blocks.md) | 25 December |
| 87 | [Which old reports still needed a change?](reviewing-old-reports.md) | 25 December |

### Language, website and releases

| Article | Decision | Date (2026) |
| ---: | --- | --- |
| 88 | [What a translator needs to know about one line](translating-one-line.md) | 25 December |
| 89 | [From a stopped conveyor to a page on the website](from-conveyor-to-website.md) | 25 December |
| 90 | [How a reviewed change reaches the Steam Workshop](from-review-to-workshop.md) | 25 December |
