# Mod settings

Open **Options**, then **Mod options**, and choose RimFactory Evolved. Changes to the options in the second table need a restart.

## Report a problem

Every machine has a small bug icon at the top of its panel, next to the "i". It opens a short form about this machine. The icon turns amber while the machine shows a warning. For other problems use the button **Report a problem** at the top of the mod settings. Write what went wrong and press **Send report**. You need no account.

The report contains the game log, the list of mods, the settings of RimFactory Evolved and data about up to three selected machines. The names of your account and computer are removed from the log. You can also attach a screenshot, the latest saved game, your Steam profile or another address. Nothing is sent until you press a button. If the developer answers, the answer appears in the main menu of the game.

If direct sending does not work, the form offers GitHub and Steam. Reports there are public.

If the mod Tell the Modder is active, it shows its own bug icon and sends the report. RimFactory Evolved then hides its icon and its button in the settings.

## General

| Setting | Effect |
|---|---|
| PRF Lite Mode | Disables machines and keeps logistics and storage |
| Toggle the Advanced IO CanReach Patch | Lets colonists use stored items through an [advanced I/O port](Devices/Storage/Ports/PRF_IOPort_II.md) even when the way to the storage unit is blocked. It is off by default |
| Fuzzy item search | Shows similar names when no item matches the search exactly |
| Auto place cable with conveyor belt | Places a cable while you build surface belts |
| Count items on belts | Counts items on [belts](Devices/Logistics/Conveyors/README.md) as stock in **Do until you have X** bills, in the resource list and in machine limits without a zone. Bills that count a single storage area ignore belts. It is on by default |
| Count archived items | Counts items in the [archival storage unit](Devices/Storage/PRF_ColdStorageUnit_I.md) as stock in the resource list and in machine limits without a zone. **Do until you have X** bills count them in any case. It is on by default |
| Device warnings | Chooses how each kind of problem is shown |

Archived items always count as colony wealth, and more wealth makes raids stronger. No setting changes that.

## Options that need a restart

| Setting | Effect |
|---|---|
| Disable "Help" button | Hides the help command of machines |
| Disable texture swap effect | Keeps the idle picture while a machine works |
| Disable working status label | Hides the text above working machines |
| Disable audiovisual effects for recipes | Turns off sounds and small effects of recipes |
| Override recipe range | Changes the recipe range of the [portable recipe database](Devices/Production/PRF_RecipeDatabase.md) and the assemblers |
| Disable default storage settings | Lets new storage accept every item by default |
| Unload storage units before deconstruction | Starts to put the contents on the ground as soon as you order to deconstruct or pack a [digital](Devices/Storage/PRF_DigitalStorageUnit_I.md), [archival](Devices/Storage/PRF_ColdStorageUnit_I.md) or [refrigerated](Devices/Storage/PRFCoolDSU.md) storage unit. Without it, the unit waits for [your choice](Devices/Storage/README.md#before-you-deconstruct-storage) |
| Override DSU storage limit | Changes the number of stacks in a digital storage unit |
| Disable infestation for T1/T2 miners | Stops the first two drills from attracting insects |
| Miners can mine all ore types | Removes the ore limits of all drills |
| Disable some of the menu grouping/dropdown | Shows some grouped devices as separate buttons |
| Disable fuel use on the industrial furnace | Lets the [industrial furnace](Devices/Industry/PRF_FurnaceII.md) work on electricity alone |
| Disable natural coal generation | Stops coal from appearing on new maps |

A very high storage limit makes the game track more items on one cell. Increase it only when you need the space.

## Settings of a single device

Machine settings belong to the device and are stored in the save. Select the device and use its tabs. **Copy settings** and **Paste settings** transfer them to similar devices.
