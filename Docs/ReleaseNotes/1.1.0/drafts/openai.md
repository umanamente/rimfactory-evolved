<!-- draft {"profile": "openai", "model": "gpt-6.3-astra", "date": "2026-12-25", "cost": 4.89, "commit": "10a5aebb69"} -->
*A draft of gpt-6.3-astra, 2026-12-25, $4.89. It knows the commits up to 10a5aebb69.*

## Arms keep stock and belts cross walls

Keep 20 rice beside the cooker. A transfer arm replaces only what the cooker uses.

> [!WARNING]
> Check limits before choosing "Colony auto-slaughter rules": they do not protect trained animals. To keep stored items, never confirm "Destroy contents".

*The notes with a line on the left are for developers.*

### Highlights

**Transfer arm jobs**\
Choose "Keep stocked" in "Arm settings", formerly "Extraction", to set a target per item. "Move everything" takes whole stacks. "Batches" waits for one large enough stack unless you select "Smaller stacks too". [Read more](https://umanamente.github.io/rfe/devices/logistics/transfer-arms/)

> `ArmRule` defaults to `MoveEverything`. Old saves with `takeSingleItems` enabled load as batches of one. `ArmSettingsWindow` shows what the arm is waiting for, and its button shows a gripper holding a gear. 642dad0, d48ab12

**Belts past obstacles**\
Drag a surface belt through walls or under buildings. Stop on another belt to join it or drag across to free ground to finish a tunnel. Power the far side separately and mine natural rock first. [Read more](https://umanamente.github.io/rfe/devices/logistics/conveyors/)

> `BeltStroke` tracks possible routes above and below ground. `BeltConstruction` checks each section separately and omits unfinished tunnels. The preview totals the materials for the actual mix of sections. 6b77d67

**Empty storage safely**\
Digital, refrigerated and archival units stop accepting items and wait until empty before packing, moving or deconstruction. Click the yellow pause sign to wait, unload nearby or cancel. Items on yellow cells in the unloading preview may deteriorate. [Read more](https://umanamente.github.io/rfe/devices/storage/)

> `StorageClearing` tracks removal orders and saves the chosen action. `ClearingHoldsRemoval` and `ClearingHoldsMove` block work until the unit is empty. `ClearingPile` preserves contents after other removal methods. a0839ae

### Also new

- **Belts** can collect a chosen amount or a full stack with "Batch", sending early when a different item waits or, by default, after 10 seconds without new items.

  > `BeltBatch` defaults to pass-through. The timer is optional and adjustable from 1 to 999 seconds. Surface and wall belts can collect, but tunnels and turntables cannot. Collecting belts show progress rather than a jam warning. d48ab12

- **Slaughterhouses** keep their own rules by default; open "Slaughter" to see herd counts or switch to colony rules.

  > `UseColonyRules` is saved as `rfeColonyRules` and included in copied settings. The colony table is read-only. Its "Edit colony rules" button opens `Dialog_AutoSlaughter`. `HerdCount` follows the counting rules of each mode. 409295c

- Turn on "Haul chunks" on an auger drill, pulse drill Mk.I or plasma drill to mark new chunks for hauling.

  > `CompChunkHauling` defaults to off and applies the game's haul designation after placement, including delayed deliveries. It skips forbidden items and items already in valid storage. Copied routing settings include the toggle. 1cd6d8d

- **Construction couriers and caravans** can take materials and fuel from linked archives but cannot return cargo to them.

  > `SupplyLink.Store` now holds a `Building` rather than a `Building_MassStorageUnit`. Existing references keep the same save key. Archives supply powered links in one direction only. Refueling requires the network refueling upgrade. ffff07a

- **Refrigerated digital storage units** and fridge I/O ports now work without a fridge mod.

  > `PRFCoolDSU` and `PRF_IOPort_IFridge` are now regular definitions. Their built-in `CompStorageCooler` targets −10°C by default and warms gradually without power. RimFridge and Simple Utilities: Fridge replace it with their own cooling and controls. 53f0013

- Feed the Vanilla Nutrient Paste Expanded grinder with an adjacent smart hopper or a regular or fridge I/O port set to "From storage".

  > The compatibility patch adds `VNPE.CompProperties_RegisterToGrinder` to all three definitions. Advanced ports and pushers are excluded. The smart hopper description now explains its existing support for the game's paste dispenser. b295405, 53f0013

### Fixed

- **Gravships** keep their cargo when you save in flight, reload and land.

  > `CompOutputAdjustable.PostSpawnSetup` now fills `possibleOutputs` before rotating the output index. After loading in flight, the empty list previously caused landing to fail. d18f0fd

- **Colonists** no longer lose meals to advanced I/O ports they cannot reach or use.

  > `AdvancedIO_PatchHelper.CanUse` checks the fetching pawn's physical route and permissions. Searches choose ports linked to the correct storage unit. Other pickup jobs share these checks, even with remote access disabled. d0226cf

- With "Toggle the Advanced IO CanReach Patch" on (off by default), one advanced I/O port can supply several bill ingredients from sealed digital storage.

  > `RemoteBillIngredients` retries failed ingredient searches with eligible items from inaccessible digital storage. `RemoteBillPickup` waits for successive deliveries and ends the job safely if the port stops working. 3da4292

- **Ports** keep their links while storage is packed or on another map and resume work when reunited.

  > `PortLinks` separates saved links from current reachability. `ReachableStorage` guards transfers and the items tab. EMC duplicators also check the map. Destroying the unit or removing its map releases the links. 22a57d2, d18f0fd

- **Digital storage** now releases packed buildings through ports whose filters allow them.

  > `LiveOutputCandidates` previously rejected the package definition before testing its contents. `MayAllow` lets packed buildings reach the full filter check, including quality restrictions. 45dfebc

- **Archives** accept simultaneous deliveries with power, colonist access and room. At 10,000 stacks they still fill partial stacks.

  > `Building_ColdStorage` implements `IHaulEnroute` and enforces the stack limit on its `ThingOwner`. Saves above the limit retain all items. Disabling colonist access does not disable ports. c7dc350

- **Unpowered archives** no longer trade. Services now deduct silver from powered digital and archival storage.

  > `TradePatchHelper.AllPowered` now excludes unpowered archives from trade beacons. A prefix on `TradeUtility.LaunchThingsOfType` takes payment from powered storage before the game collects the balance from beacons. c7dc350

- **Bills** count products in assemblers and archives once and respect quality, hit points, material and taint filters.

  > `QueuedInCounter` records assembler products already counted. Other searches use `CountValidThing`. Separate counters cover archived stone blocks and meat when archive stock reporting is disabled. 26c5b10, ffff07a

- **Large archives** slow the game down less, and ports find stored items faster.

  > `StoredContents` schedules items at their original intervals and keeps nested containers active. A `StorageStackIndex` groups stacks by definition without changing ownership, output order or the saved container format. 81fb7b9

### Good to know

- **Machine limits** without a zone may stop work sooner. "Count items on belts" and "Count archived items" start on and also affect the resource list.

  > `CountBeltCargo` and `CountArchive` are independent settings. Map-wide item limits use the resource counter. Stack-based limits separately add archived stacks, not belt cargo. 26c5b10, ffff07a

- "Do until you have X" bills count belts unless restricted to one storage area. They count archives even with "Count archived items" off.

  > `ReadsResourceCounter` distinguishes bills that already include the additional stock. Bills that count a specific slot group bypass the additional map-wide search. 26c5b10, ffff07a

- Hover over a resource to see the archived amount. Colonists need a port to use it, so food and medicine alerts ignore it.

  > `ArchivedInCounter` tracks the archive share of each resource, even during outages. Nutrition calculations, including baby food, and low medicine alerts subtract that share. ffff07a

- "Unload storage units before deconstruction" replaces the old option to keep items. If enabled, unloading starts automatically.

  > The existing `turn.off.dsu.destroy` key is retained. `StorageClearing.StartMode` interprets `destroyContainsItems` as wait when true and unload when false. Changing the option requires a restart. a0839ae

### Only for developers

- Removed the unused `Patch_WealthWatcher_CalculateWealthItems` and `Building_ColdStorage.GetItemWealth`. RimWorld already counts container contents toward colony wealth. The old localization keys did not correspond to a working option. ffff07a

- `DevicePanel` supplies shared controls for arm jobs and belt batches. `ArmSettingsWindow` replaces `ExtractionWindow`. The old `RFE_Extraction_` localization keys were replaced with `RFE_ArmSettings_` keys. d48ab12

- `MachineSettingsSnapshot` now copies drill hauling, arm jobs, supported belt batch settings and the slaughterhouse rule source. `PlaceThingUtility.TryPlaceNear` accepts an optional callback for the item actually placed. 1cd6d8d, 409295c, d48ab12

- The public `AdvancedIO_PatchHelper.GetClosestPort` overload for a specific item now takes a pawn rather than a map and pawn position. The former map-only lookup has been replaced by an internal storage-specific search. d0226cf

- `StorageClearings` shares budgets of four unloaded stacks, 40 destroyed stacks and 250 search steps per map per tick. `ClearingCells` avoids zones, planned buildings and machine work cells. Unloading retries after 600 ticks if no suitable space remains. a0839ae

- Fridge compatibility patches now modify existing definitions rather than creating them. The specialized wastepack and must filters no longer depend on a fridge mod being loaded. 53f0013

- `MachineTests` and `InterfaceTests` can now access internal members alongside `ProjectRimFactory.PerformanceTests`.

### For translators

- "Keep 20 rice beside the cooker": Rice is counted in individual units, not stacks or meals. The transfer arm replenishes the supply beside the cooker.
- "trained animals": Animals that have learned obedience. Colony auto-slaughter rules do not give them special protection.
- "a target per item": The arm keeps the chosen quantity of each kind of item at its destination, not that quantity in total.
- "one large enough stack": The transfer arm takes a batch from a single stack. It cannot combine several smaller stacks to reach the requested amount.
- "Power the far side separately": The underground conveyor does not transmit electricity. Connect the surface belts beyond the tunnel to the power grid.
- "yellow cells": Map squares without a roof where unloaded items may deteriorate from exposure to the weather.
- "10 seconds without new items": The timer starts again whenever more items join the stack on the belt.
- "chunks": Large pieces of rock or steel slag that colonists can carry to suitable storage.
- "Construction couriers and caravans": Two types of construction wagon. The caravan here is a machine, not a travelling group of colonists.
- "archives": Archival storage units, buildings that hold large quantities of physical items. They are not refrigerators or collections of documents.
- "bill ingredients": Materials required by a production order at a workbench, not a payment.
- "sealed digital storage": A digital storage unit that colonists cannot physically walk to. A linked advanced I/O port can hand them its contents.
- "packed buildings": Buildings that have been uninstalled and can be carried as items, then installed again.
- "taint filters": Restrictions on apparel previously worn by a corpse.
- "without a zone": The machine counts stock across the entire map instead of one selected storage area.
