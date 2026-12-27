<!-- draft {"profile": "claude-subscription", "model": "claude-opus-5-6", "date": "2026-12-27", "cost": 0.0, "commit": "b6209fe337"} -->
*A draft of claude-opus-5-6, 2026-12-27, no charge. It knows the commits up to b6209fe337.*

## Combat Extended support, and drones that fly over traps

If you play with Combat Extended, a fueling dispenser can now keep your turrets and mortars loaded. And your drones no longer set off the traps they fly over.

*The notes with a line on the left are for developers.*

### Highlights

**Ammunition for Combat Extended**\
Your colonists no longer have to carry ammunition to every turret of Combat Extended. A fueling dispenser loads the turret, mortar or automatic loader on its yellow cell with the ammunition you selected there. It takes rounds from the cells around it and unloads the old ones if you select another kind. [Read more](https://umanamente.github.io/rfe/help/compatibility/)

> The handler of Combat Extended only runs next to Revived, so `CombatExtendedReload` registers `Building_TurretGunCE` and `Building_AutoloaderCE` through `Building_FuelingMachine.RegisterRefuelable`. It uses reflection. If a member is missing, the log shows a warning and nothing is loaded. b6209fe

### Also new

- **Smart recyclers** leave the ammunition of Combat Extended alone when they recycle weapons.

  > Ammunition is a kind of weapon in Combat Extended. The patch adds `Ammo` and `WeaponsTurrets` to the `disallowedCategories` of `PRF_Recycle_Weapon`. b6209fe

- **Drones** have armor and melee values that fit the rules of Combat Extended.

  > The patch changes the armor and `tools` of `PRFDrone`, and adds `RacePropertiesExtensionCE` and the body part group `CoveredByNaturalArmor`. b6209fe

- **Machine frames**, robotic arms and drone modules take up more room in a backpack than other machine parts when Combat Extended is active.

  > `Bulk` is 10, 20 and 40 for `PRF_MachineFrame_I`, `PRF_MachineFrame_II` and `PRF_MachineFrame_III`. It is 3 for `PRF_RoboticArm` and `PRF_DroneModule`. Other parts keep the usual value of 1. b6209fe

### Fixed

- **Drones** fly over traps without setting them off. [Read more](https://umanamente.github.io/rfe/devices/drones/)

  > `PRFDroneKind` now sets `immuneToTraps`. The flight of birds in the game was no option, because it ends after a time limit and with most jobs. 80dd7f8

- **Mortars** get shells from a fueling dispenser while a colonist mans them, also without Combat Extended. Before, the dispenser waited until the colonist left.

  > The gunner reserves the mortar all the time, and `StockReservations.Busy` made the dispenser skip it. `Building_FuelingMachine.Claimed` now ignores the reservation of the gunner, but still respects those of others. b6209fe

### Good to know

- If the mod Tell the Modder is active, use its bug icon for reports. RimFactory Evolved then hides its own bug icon and the button "Report a problem" in the mod settings.

  > `ReportMod.HasButtons` is false if `umanamente.tellthemodder` is active. Answers to earlier reports still arrive. That mod reads `About/TellTheModder.xml`, which names `ReportSetup.Facts` and `MachineOverlay.Warns`. 5d79b27

### Only for developers

- The release process now also sends new versions to Nexus Mods. 4703275, 6546aee

- Fifteen illustrated decision records were added to the documentation, with a subject index and readable examples for the interactive diagrams. 3dfd88b

### For translators

- "Combat Extended": The name of another mod that changes weapons, ammunition and armor. Keep it as it is.
- "Tell the Modder": The name of another mod that sends problem reports to the authors of mods. Do not translate it.
- "fueling dispenser": A small machine of this mod that stands next to one building and fills it with fuel or ammunition. Use its name from the game.
- "automatic loader": A building of Combat Extended that holds ammunition and reloads turrets. It is not a colonist or a vehicle.
- "on its yellow cell": The dispenser marks the cell in front of it in yellow when selected. The building that it fills must stand on this cell.
- "the ammunition you selected there": "There" is the turret, mortar or automatic loader. The player chooses the kind of ammunition on that building, not on the dispenser.
- "unloads the old ones": "The old ones" are the rounds of the earlier kind that are still in the turret, mortar or loader. The dispenser takes them out.
- "Machine frames": Items used to build the machines of this mod. They are not buildings under construction.
- "room in a backpack": Combat Extended limits how much space the things carried by a colonist may take, not only their weight.
- "mans them": A colonist stands at the mortar and operates it.
- "bug icon": A small picture of an insect on the panel of a selected machine. It opens the form for reporting a problem.
