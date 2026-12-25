<!-- draft {"profile": "openai-economy", "model": "gpt-6.2-sol", "date": "2026-12-25", "cost": 1.36, "commit": "10a5aebb69"} -->
*A draft of gpt-6.2-sol, 2026-12-25, $1.36. It knows the commits up to 10a5aebb69.*

## Arms keep stock, belts cross walls

Keep ingredients beside a machine without piling up stacks. Empty storage safely before taking it apart.

> [!WARNING]
> Check colony auto-slaughter limits: trained animals aren't protected. "Destroy contents" is permanent. Preview unloading to spot stacks that could deteriorate outdoors.

*The notes with a line on the left are for developers.*

### Highlights

**Stock beside a machine**\
In "Arm settings", use "Keep stocked" to keep, for example, 20 of each ingredient at the output. "Batches" moves a set amount; old one-item settings become batches of one. [Read more](https://umanamente.github.io/rfe/devices/logistics/transfer-arms/)

> `ArmRule` replaces the single-item switch; `TakeSingleItems` stays public. `ArmSettingsCommand` replaces `ExtractionCommand`, with a gripper-and-gear icon and a status line in the window. `AcceptsThing` now refuses loads when the arm is inactive. 642dad0, d48ab12

**Belts past obstacles**\
Drag surface belts through walls or under buildings and other belts, but not natural rock. Tunnels need a free exit and power beyond it. "Batch" collects a set amount or full stack; partial stacks leave when a different item waits or after 10 idle seconds by default. [Read more](https://umanamente.github.io/rfe/devices/logistics/conveyors/)

> `BeltStroke` places only the line before an unfinished tunnel. `BeltBatch` defaults to pass-through; collecting belts can change or disable the timer. The settings are saved and copied on surface and wall belts, not on turntables or tunnels. 6b77d67, d48ab12

**Empty storage before removal**\
Digital, archival and refrigerated units wait until empty before deconstruction, packing or moving. Use the yellow pause sign to wait, unload nearby, destroy the contents or cancel. [Read more](https://umanamente.github.io/rfe/devices/storage/)

> `StorageClearing` stops new intake while the order is pending. If unloading runs out of room, the rest stays inside and is retried later. When a unit is destroyed, the map saves its stacks in `rfeClearingPiles` and unloads them gradually. a0839ae

### Also new

- **The refrigerated digital storage unit** and fridge I/O port cool without a fridge mod, with a default target of -10°C.

  > `PRFCoolDSU` and `PRF_IOPort_IFridge` are now base definitions with `CompStorageCooler`. RimFridge and Simple Utilities: Fridge still supply their own cooling when installed. Built-in cooling needs power; stored items warm gradually during an outage. 53f0013

- **Slaughterhouses** show animal counts and pictures in "Slaughter" and can follow colony limits instead of their own default rules.

  > `ISlaughterhouse.UseColonyRules` is saved as `rfeColonyRules` and included in copied settings. The colony table is read-only; Edit colony rules opens RimWorld's own editor. 409295c

- **Construction couriers and caravans** can link to powered archives in "Links" for materials and, with "Network refueling", fuel, but cannot return cargo to them.

  > `SupplyLink.Store` now accepts a `Building` instead of only `Building_MassStorageUnit`, retaining the same save reference. `SupplyOnly` prevents the two-way gateway from returning cargo to an archive. ffff07a

- "Haul chunks" marks new chunks for hauling on the auger drill, pulse drill Mk.I and plasma drill, and is off by default.

  > `CompChunkHauling` applies the vanilla hauling designation after placement. The choice is saved as `rfeHaulChunks` and included in copied settings. 1cd6d8d

- **The Vanilla Nutrient Paste Expanded grinder** takes food from adjacent smart hoppers and standard or fridge I/O ports set to "From storage".

  > `VNPE.CompProperties_RegisterToGrinder` is added to the smart hopper and both ports, not the advanced port or pusher. The hopper's description now reflects its existing support for the vanilla dispenser. b295405, 53f0013

### Fixed

- **Gravships** keep their storage units and cargo when you reload a save made in flight and land.

  > `CompOutputAdjustable.PostSpawnSetup` now fills the output cell list before rotating the output on landing. After loading in flight, the empty list could interrupt landing. d18f0fd

- **Colonists** fetch meals and other items only through advanced I/O ports they can reach and use, linked to the right unit.

  > The food search previously picked a port by distance without checking the route to it. `AdvancedIO_PatchHelper.CanUse` checks a physical path and permission whether or not the optional reachability patch is enabled. d0226cf

- **Bills** can draw ingredients from walled-off digital storage through a reachable advanced I/O port. "Toggle the Advanced IO CanReach Patch" must be on; it defaults to off.

  > `RemoteBillIngredients` adds eligible stored items after the normal search fails. `RemoteBillPickup` lets the colonist wait for ingredients in turn and ends the job if they cannot be delivered. 3da4292

- **Ports** keep links to packed or off-map storage and work again on the same map. Digital storage ports hand out packed buildings if the filter allows the building inside.

  > `PortLinks` retains links and `ReachableStorage` blocks cross-map transfers. The port panel gives a shorter distance message, and the paperclip duplicator also checks the map. `MayAllow` lets packed buildings through to the full filter check. 22a57d2, 45dfebc, d18f0fd

- **Archives** accept simultaneous deliveries with power, colonist access and room. They hold 10,000 stacks, top up partial stacks when full and keep excess from old saves.

  > `IHaulEnroute` lets several colonists deliver at once. The stack limit is enforced on the `ThingOwner` itself. c7dc350

- **Silver** in powered digital or archival storage now pays for services. Unpowered archives no longer trade or act as trade beacons.

  > A prefix on `TradeUtility.LaunchThingsOfType` takes payment from powered storage before the original method takes the remainder from beacon cells. c7dc350

- "Do until you have X" bills count queued assembler products once. Filters apply to these products and archived items.

  > `QueuedInCounter` tracks products already included by the resource counter. `CountValidThing` applies the bill's quality, hit point, material and tainted restrictions when counting separately. 26c5b10

- **Large archives** slow the game down less by checking fewer stacks and finding items for ports faster.

  > `StoredContents` schedules visits by ticker type and indexes stacks by definition. Rot, hatching and nested containers keep their timing; the save format is unchanged. 81fb7b9

### Good to know

- "Count items on belts" is on by default for the resource list, item limits with "No zone" and map-wide target bills.

  > `CountBeltCargo` is saved as `RFE_CountBeltCargo`. The resource counter adds player-owned belt cargo. Bills for one storage area ignore belts; machine limits using Count stacks do not use the resource counter. 26c5b10

- "Count archived items" is on by default for the resource list and "No zone" limits. Bills count archives either way; food and medicine alerts don't.

  > `CountArchive` is saved as `RFE_CountArchive`. The resource tooltip shows the archived share even when storage is unpowered. Meat and stone block bills add archived stock separately when the option is off. Blueprints can look affordable before materials are brought out. ffff07a

- "Unload storage units before deconstruction" unloads on removal orders. It's already on if you enabled the old keep-items option.

  > The `turn.off.dsu.destroy` setting key is retained. The enabled setting still sets `destroyContainsItems` to false, which now selects automatic unloading instead of waiting for a choice. Changing the setting requires a restart. a0839ae

### Only for developers

- Removed the unused `Patch_WealthWatcher_CalculateWealthItems`, its translation keys and `Building_ColdStorage.GetItemWealth`. RimWorld already counts container contents toward colony wealth. ffff07a

- `AdvancedIO_PatchHelper.GetClosestPort` now takes a pawn in the item-specific overload. `Patch_Reachability_CanReach.CanReachThing` was removed; `NeedsPort` tests whether the pawn lacks a physical route to the stored item. d0226cf, 3da4292

- The refrigerated devices moved into the main definitions. The `Compatibility/Fridges` load folder entry was removed, shifting later compatibility load ordinals down by one. 53f0013

- Release automation saves editable English notes and translations for 29 other Steam languages. If no writer succeeds, it uses commit titles. OpenAI uses the Responses API and can be tried first or as a fallback. 30852f4, cf1a90e, fdeff25

- The release workflow keeps a draft pull request from develop to main with links to notes, translations and build checks. It syncs main back into develop without forcing a push. 2a639db, cf1a90e, 867a6cd

- AGENTS.md documents the branch and release rules: work goes to develop, main holds releases, and only the owner can authorize rewriting develop. 00302bf, 6caba17

- Regression coverage now includes port jobs, archive stock and unloading, and built-in refrigeration. The opt-in gravship round trip requires Odyssey. The shared machine test map clears earlier zones and blueprints between cases. c7dc350, 3da4292, d18f0fd, a0839ae, 53f0013

### For translators

- "at the output": Where the transfer arm puts items down, such as a cell, stockpile or belt. It is not a product made by the arm.
- "after 10 idle seconds": Ten seconds with no new items added to the stack on that belt, not ten seconds since the belt was switched off.
- "yellow pause sign": A marker above the storage building showing that the removal order is waiting. The game itself does not pause.
- "walled-off digital storage": A digital storage unit that the colonist cannot walk to. It can still be powered and linked to a port.
- "packed buildings": Uninstalled buildings that can be carried and stored as items. An output filter checks the building, not its package.
- "No zone": The machine-limit option that counts stock across the map instead of in one storage area.
- "pays for services": The game deducts stored silver for paid services, such as a request to a faction.
