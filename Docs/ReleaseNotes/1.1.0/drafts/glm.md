<!-- draft {"profile": "glm", "model": "z-ai/glm-5.3:free", "date": "2026-12-25", "cost": 0.0, "commit": "d145f63f4e"} -->
*A draft of z-ai/glm-5.3:free, 2026-12-25, no charge. It knows the commits up to d145f63f4e.*

## Arms keep stock, belts pass through walls

Transfer arms keep a chosen number of items at their output, belts cross walls and machines, and storage units ask what to do with their contents before deconstruction.

> [!WARNING]
> The colony slaughter rules do not protect trained animals. Check the limits before you turn the rules on in a slaughterhouse.

*The notes with a line on the left are for developers.*

### Highlights

**Stock beside a machine**\
![Stock beside a machine](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
A transfer arm refills a stockpile to 40 of each item and stops. Choose "Keep stocked" in "Arm settings"; it can also move batches. [Live demo](https://umanamente.github.io/rfe/guide/pullers/) · [Behind the scenes](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

> `Building_ItemPuller` stores an `ArmRule` with job, keep, batch and smaller; the old `TakeSingleItems` loads as `ArmJob.Batches` with batch 1. `ArmSettingsWindow` builds on the new `DevicePanel`; `ExtractionCommand` and `ExtractionWindow` are removed. d48ab12, 642dad0

**Belts past obstacles**\
![Belts past obstacles](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Drag a belt through a wall or past a machine, and the game plans the wall belt or tunnel. The tunnel is built only when the line reaches free ground. [Live demo](https://umanamente.github.io/rfe/guide/belts/) · [Behind the scenes](https://umanamente.github.io/rfe/decisions/drawing-belts/)

> `BeltStroke` keeps the cheapest surface and underground route per cell (`BeltSpace` flags) and marks each cell with a `BeltPart`; `BeltConstruction.Place` places wall belts and tunnel parts through `TunnelConstruction`. 6b77d67

**Archives as colony stock**\
Archived items count in the resource list, in machine limits and always in "Do until you have X" bills. Construction wagons take materials and fuel from an archive. [Read more](https://umanamente.github.io/rfe/devices/storage/prf-cold-storage-unit-i/)

> `ArchiveStock` feeds the resource counter and `Building_BaseLimitation`; `ArchiveStockPatches` also patches the two bill counters that read only the counter and keeps the food and medicine alerts honest. `Wagon.SupplyLink` accepts a `Building_ColdStorage` as a source that takes nothing back. ffff07a

### Also new

- **Belts** can collect items into one stack before sending them on ("Batch"). An incomplete stack leaves after ten seconds without new items.

  > `BeltBatch` (mode, amount, timed, seconds) is saved per belt; `Building_BeltConveyor.Collecting` holds the stack and `AnotherLoadWaits` sends it early when a different item is behind. Turntables and tunnels cannot collect. d48ab12

- **Slaughterhouses** can follow the colony's auto-slaughter limits instead of their own. [Read more](https://umanamente.github.io/rfe/devices/animal-handling/prf-slaughterhouse/)

  > `Building_Slaughterhouse.UseColonyRules` is saved as `rfeColonyRules` and stays false for older saves; the machine reads `Map.autoSlaughterManager` and refreshes it every 250 ticks. `HerdCount` mirrors the herd numbers of the game. 409295c

- **Drills** that produce chunks can mark them for hauling with the "Haul chunks" button (off by default). [Read more](https://umanamente.github.io/rfe/devices/mining/prf-deep-quarry-mk-i/)

  > `CompChunkHauling` adds a `DesignationDefOf.Haul` designation in `Delivered`, called from `Building_Miner.EffectOnPlaceThing` and `PRFMapComponent.RetryCargoDrop`. It sits on the auger drill, pulse drill Mk.I and plasma drill. Chunks have no `CompForbiddable`, so the forbid setting must not skip the callback. 1cd6d8d

- **Refrigerated storage** no longer needs RimFridge or Simple Utilities: Fridge. The refrigerated digital storage unit and the fridge I/O port cool their items. [Read more](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

  > `CompStorageCooler` saves its own keys `coolerTarget` and `coolerTemperature`, because a fridge mod may have saved a target for the same building. `CooledItems` patches `Thing.AmbientTemperature`. Both defs moved into the mod's own XML. 53f0013

- **Storage units** wait with deconstruction or packing while items are inside; a pause sign offers to wait, unload around it, destroy or cancel. [Behind the scenes](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

  > `StorageClearing` follows deconstruct, uninstall and install designations; `ClearingPatches` holds the removal and install jobs. `StorageClearings` unloads four stacks per tick into cells from `ClearingCells`; `destroyContainsItems` true now means hold-and-ask, false unload at once. a0839ae

### Fixed

- **Gravships** keep their machines and cargo when you save in flight, load the game and land.

  > `CompOutputAdjustable` turned its output index during `GravshipTransfer.Landing` before `possibleOutputs` was filled; the list is now built first, so the landing completes. d18f0fd

- **Colonists** no longer go hungry because their meal waits at an advanced I/O port they cannot walk to. [Behind the scenes](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

  > `Patch_FoodUtility_SpawnedFoodSearchInnerScan` used the closest port in a straight line. `AdvancedIO_PatchHelper.CanUse` now checks reachability, forbidden and faction for the pawn that walks, once per storage unit. d0226cf

- **Bills** take ingredients from a closed storage unit through an advanced I/O port with the "Toggle the Advanced IO CanReach Patch" setting on (off by default).

  > New `RemoteBillIngredients` repeats a failed `WorkGiver_DoBill` ingredient search with the stored items added; `RemoteBillPickup` lets `JobDriver_DoBill` wait for the port instead of failing. 3da4292

- **Ports** keep their link while their storage unit is on another map or packed, and wake when both share a map. [Behind the scenes](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

  > `PortLinks` stores the ports of each unit; a link now ends only in `Destroy` or `Notify_MyMapRemoved`. `Building_StorageUnitIOBase.ReachableStorage` guards every transfer, so ports no longer pull from another map. `Building_PaperclipDuplicator` shows the same distance message. 22a57d2

- **Archival storage units** take deliveries only with power, colonist access and room, and trade only with power. Silver in powered storage pays for trades and services.

  > `Building_ColdStorage` checks `Powered`, `pawnAccess` and room in `HaulDestinationEnabled` and `Accepts`; `IHaulEnroute.SpaceRemainingFor` lets several colonists deliver at once. `Patch_TradeUtility_LaunchThingsOfType` takes silver from powered storage before the trade beacons; `AllPowered` skips unpowered archives. c7dc350

- **Products** in an assembler no longer count twice in "Do until you have X" bills and follow the bill's quality, hit points, material and tainted settings.

  > `Patch_RecipeWorkerCounter_CountProducts` skips items that the last resource counter update already included (`QueuedInCounter`) and now applies `CountValidThing`, so quality, hit points, stuff and tainted settings count. 26c5b10

- **Output ports** of a digital storage unit give out packed buildings when the filter allows them.

  > `LiveOutputCandidates` matched the def of the minified package, which no filter lists. `MayAllow` now also accepts defs that derive from `MinifiedThing`, as the archive already did. 45dfebc

- **Large archives** slow the game down less: only items that need attention, such as food that can rot, are checked. [Behind the scenes](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

  > `StoredContents` keeps lists per ticker type and a `StorageStackIndex` by def; `Building_ColdStorage` returns false from `IThingHolderTickable.ShouldTickContents`. The save format does not change. 81fb7b9

- **Drones** find work again after the mod that gave them their job is gone.

  > `Patch_EndCurrentJob_DroneJobs` invokes `CleanupCurrentJob` for a restored job without def or driver and keeps the cargo; the `Traverse` call became a cached `MethodInfo`. 85274e6

### Good to know

- **Arms with a limit** may stop earlier because items on belts and in archives count. Turn "Count items on belts" or "Count archived items" off.

  > `Building_BaseLimitation.CountFromMap` adds `ArchiveStock.Stacks` when it counts stacks and reads the resource counter otherwise; that counter now includes belts and archives. 26c5b10, ffff07a

- **Transfer arms**: the "Extraction" button is now "Arm settings". Arms from older saves keep their choice; one item at a time becomes a batch of one.

  > `ExtractionCommand` and `ExtractionWindow` are removed; the new command is `ArmSettingsCommand`. `ArmRule.Load` maps the old `takeSingleItems` flag to `ArmJob.Batches` with batch 1. d48ab12, 642dad0

- **Archived items** count toward colony wealth; the old wealth setting never worked and is gone.

  > `Patch_WealthWatcher_CalculateWealthItems` was never applied and is deleted; the game counts the contents of every container by itself, and the old wealth setting is gone. ffff07a

### Only for developers

- AGENTS.md collects the repository rules: work goes to develop, main holds released versions, and a release is a merge from develop. develop may be rewritten only when the owner asks. 00302bf, 6caba17

- Release notes are written from the commits by Claude or OpenAI, kept in Docs/ReleaseNotes and translated into the 29 other Steam languages. Workflows keep a release draft, compare models and link notes and translations. 30852f4, 2a639db, cf1a90e, 4e66420, bf1fb6a, 867a6cd, 4096899, 15629fc, 1e93552, a94c385, d90d78e

- InternalsVisibleTo now also grants MachineTests and InterfaceTests.

- The fridge compatibility folder no longer loads conditionally; the ordinals of the other compatibility modules moved up by one.

- Game scenarios cover the new features, among them a gravship flight that needs Odyssey and runs only on request; the setup of each case clears zones and blueprints of earlier cases. 81ccf0a, 484fb94, c7dc350, d18f0fd

- Five new decision records (70 to 74) describe the full store, the port whose store flies away, the meal behind the wall, the film pan and the archive ticker. 6c322a3, 04ea796

### For translators

- "Keep stocked": Job of a transfer arm: it refills the output up to the chosen number of each item and then stops.
- "move batches": A batch is a chosen number of items that travel together. The job of the arm is called "Batches", the button of a belt "Batch".
- "wall belt or tunnel": A wall belt runs inside a wall. A tunnel is the pair of underground entrance and exit that passes under a machine.
- "free ground": A map cell with nothing on it, where a building fits. "Free" means unoccupied, not free of charge.
- "the resource list": The list of items in the top left corner of the screen (the game calls it resource readout).
- "machine limits": The "Activate limit" option of a machine, used with "No zone": it stops the machine at a number of items counted over the whole map.
- ""Do until you have X" bills": A bill type of the game that stops working when the colony has a target number of the product.
- "trained animals": Animals that have learned a skill, such as Obedience. The machine's own rules can spare them; the colony rules cannot.
- "Haul chunks": Chunks are stone chunks and steel slag chunks. The button marks new ones for hauling, like the "Haul things" order of the game.
- "Archived items": "Archived" means inside an archival storage unit, a building that holds thousands of stacks.
- "Count archived items": A mod option. It turns the counting of archived items off, except in bills, which always count them.
- "unload around it": The storage unit puts its contents on free cells nearby, one stack in each cell, little by little.
- "closed storage unit": A storage unit the colonist cannot walk to, for example behind a wall. Not a powered-off unit.
- "packed buildings": Buildings that were uninstalled and are carried as items.
- "when both share a map": "Both" means the port and its storage unit. The port works again when the two are on the same map.
