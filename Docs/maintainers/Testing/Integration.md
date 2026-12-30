# Machine regression tests

## Run the machine regressions

Use Windows, .NET SDK 10, RimWorld 1.7 and Harmony for 1.7. Run from the repository root.

```powershell
dotnet run --project Tests/Runner -c Release
```

The runner looks for a single RimWorld installation under Steam in Program Files (x86) or a SteamLibrary at the root of a fixed drive. It looks for Harmony in the same Steam library. Set `RIMWORLD_DIR` and `HARMONY_DIR` or supply `--game` and `--harmony` after `--` for other locations. Use the folder containing RimWorld.exe and the Harmony folder containing About.

| Issue | What the game verifies | Expected ticks |
|---|---|---:|
| #938 | Four S.A.L. bills each produce 20 blocks of the matching stone. An unknown special product returns its input and leaves the order pending. | 6,500 |
| #953 | The assembler learns from its database in either build order, including power loss, duplicate notifications and relocation. | 13,200 |
| #935 | The auger uses fuel only while operating, including shutdown, breakdown, partial fuel and refilling. | 83,250 |
| #215 | Drills mark new chunks for hauling only when the button is on. Copied settings, the forbid output setting, stored chunks, a delayed product and reinstalling are included. | 120 |
| #183 | One mouse stroke crosses a wall, batteries and another belt. Undo, strokes that stop under a battery and at natural rock, and a stack that travels the whole line are included. | 1,500 |
| #729 | Bills with a target count stacks on belts once, also while a stack moves into storage. The setting, a single storage area, stone blocks, quality, tainted apparel, a removed belt and the queue of an assembler are included. | 816 |
| #464 | The slaughterhouse follows its own limits or the auto-slaughter rules of the colony. A new pregnancy, a bond, a reserved animal, an order to release, copied settings and the numbers in the tab are included. | 1,800 |
| #740 | Arms keep a number at the output, wait for a batch and split the load of a belt. Belts collect an amount or a full stack and send it by timer or when another item waits. Two kinds of items, a switched-off arm, an empty filter, saved and copied settings, a mixed line and a turntable are included. Covers #441 as well. | 9,600 |
| #890 | A colonist packs, moves or deconstructs a deep drill in front of a S.A.L. miner. There is ore left, nothing left, or only rock left and the game has forbidden the drill. A second drill without a miner shows what the game does. | 81,000 |
| #895 | The refrigerated storage unit and the fridge port freeze food without a fridge mod. Food in them stays fresh with power, warms up slowly without it, and follows the chosen temperature, also after the building moves. Plain storage does not cool. | 123,000 |
| #1 | Turntables and wall belts take the speed of the fastest belt at their chain. The number is not a reported issue. | 1,231 |
| #13 | The marker of the output cell is drawn after belts and before flying drones, for a cultivator, an assembler, an auger, a S.A.L. machine, a transfer arm and a pusher. The number is not a reported issue. | 0 |
| #2 | The archival storage unit takes deliveries only with power, access and room. Two colonists deliver at once, the limit is exact, and an older save above the limit loads. Silver in storage units and near a beacon pays together. Bills count the contents once. The number is not a reported issue. | 1,260 |
| #3 | A port sleeps while its storage unit is on another map or packed, and works again when both are together. Both storage units, the pusher, the smart port, the duplicator, a saved link, a destroyed unit, a removed map and a ship with 500 stacks are included. The number is not a reported issue. | 1,980 |
| #4 | Items in the archival storage unit live as in any container. Every tick call is compared with a plain container, with and without power. Rot before and after a save, food that rots away, hatching eggs, a corpse, a packed unit with food, the stack that a port takes and 3,000 random changes are included. A port of a digital storage unit gives out packed buildings by the building inside. The number is not a reported issue. | 17,390 |
| #7 | The archival storage unit counts once in the resource list, bills and machine limits, with the setting on and off. No power, another map, another owner, rotten food, a loaded save, wealth and the alerts for food and medicine are included. The number is not a reported issue. | 0 |
| #8 | Construction wagons take materials and fuel from the archival storage unit. A finished wall, two wagons with a reserve, a power failure, a packed archive, a port on the same archive, a gateway that returns nothing and saved links are included. The number is not a reported issue. | 16,820 |
| #9 | A digital or archival storage unit with contents waits when it should be deconstructed, packed or moved. Waiting, unloading, no room, destroying, cancelling, ports, two units at once, a save in every state, the mod setting and four other ways to lose the building are included. Every stack keeps its amount, quality and hit points. The number is not a reported issue. | 23,861 |
| #11 | A drone loses its job because the mod that added it was removed, on the way to an item and with the item in hand. A pathing error is included. The drone keeps its load, releases its reservations, delivers and returns to its station. The number is not a reported issue. | 6,000 |
| #12 | A large cultivator harvests a corn field onto a line that is slower than the harvest. All corn arrives and none lies under or beside the belt. With the belt switched off the cultivator waits. A new output cell and a removed cultivator release the waiting corn. An auger, a shearer, a milker and an animal harvester use the belt too. The number is not a reported issue. | 24,740 |
| #14 | The only way out of a drone station leads over a spike trap, an IED trap or an enemy trap, all set to spring under anyone. The drone delivers its load, and the trap stays armed. A drone also takes a trap away. The number is not a reported issue. | 8,000 |
| #19 | Couriers and caravans charge from a wire within six cells and the colony pays for it. A full wagon, a bigger battery that also reaches a wire further away, a removed wire, a colony short of power, a trip on battery and chemfuel, a trip that is cut short, wireless deliveries that leave a fifth of the battery, a dismantled wagon and an older save are included. The number is not a reported issue. | 13,320 |
| #15 | Couriers and caravans charge while they drive past a wire, and the colony pays for exactly what they take. A wire that only a better battery reaches, a wire cut during the trip, two wagons that share one generator, a loaded trip and a trip from an older save are included. The number is not a reported issue. | 14,561 |
| #16 | The Power link upgrade charges couriers and caravans from the grid of a linked archival storage unit. Parked and moving wagons, the order of two storage units, a grid that runs low, a conduit nearby, a storage that gives only materials or only power, a saved link and a link from an older save are included. The number is not a reported issue. | 4,620 |
| #17 | Couriers with little energy choose a route along conduits, stop beside the last conduit to charge, wait during a power failure, and take a new destination while they charge. A trip from an older save gets the energy for its unused part back. The number is not a reported issue. | 20,000 |
| #18 | Drones of construction wagons cut the trees on blueprints and bring steel there, also with one of three drones kept for deliveries. An empty wagon, a tree without a blueprint, wood that lands on a blueprint, a tree marked for extraction, switched-off drones, a cancelled blueprint and a wagon ordered to leave are included. The number is not a reported issue. | 16,500 |
| #20 | Machines without power wait until the game restarts them. The mod shortens the search for them. The method of the game and the patched one run from the same state and switch the same machines in the same ticks, with 3 to 40 machines, breakdowns, switched-off machines and energy that appears or ends. The number is not a reported issue. | 0 |

The command builds the probe and Evolved in a new workspace. It copies the game runtime, Core, Harmony and mod content to a disposable installation and creates a fresh save data folder. No installed mods, saves or settings are updated. The tests share one new quick-test map in a single headless process. They use controlled power and the quarry test changes the drop probability. These scenarios do not cover normal pawn AI, graphics or save migration.

Case 5 measures the archival storage unit with 10,000 stacks and one or ten idle ports. It runs only with `--issue 5`. Compare the `MEASURE` lines in results.txt over several runs of both versions, in turns. The lines with `alone` leave out the rest of the map.

Case 10 measures the removal of a storage unit with 10,000 stacks. It runs only with `--issue 10`. Each line starting with `Timing` gives the average and the longest time that one tick spends on it. The case fails above 5 ms.

Case 6 moves an archival storage unit with 500 stacks, a digital storage unit with 200 stacks and four ports by gravship to a second map and back. Four more ports stay on the ground. The ship lands rotated, and it is saved and loaded in flight before the return. The case calls the launch and landing routines of the game and leaves out the cutscene. It runs only with `--issue 6` and needs the Odyssey expansion. Without Odyssey, the runner prints `SKIPPED`. The `MEASURE` lines give the time of each launch and landing.

### Storage and pawn logistics

```powershell
dotnet run --project Tests/Runner -c Release -- --logistics
```

This separate suite uses the same installation, profile and DLL checks as the default command. It accepts the same game, Harmony, package, hash and timeout options. A fresh process creates a disposable quick-test map. Each case clears the test area, replaces the stock and colonists, and starts fuelled generators on a wired grid. Power must come on normally before the first test item is added. No player saves are used.

| Case | Setup and required evidence |
|---|---|
| S01a | Two haulers reserve distinct destination cells while competing for the 768th DSU slot. Deliver one full stack out, retry the rejected load, and reconcile 8 jade, 9 uranium and all filler steel. |
| S01b | Ordinary and physical reservations, a forbidden stack and a switched-off DSU each block merging. Restore power and observe scheduled merges of 47 + 47 and 44 + 6. Keep the removed components on the map. |
| S02a | Two haulers deliver 14 steel and 18 wood. Two arms must deliver both while another pawn carries 5 silver and a fourth has 5 components reserved on the tray. |
| S02b | Disconnect during carrying and verify direct delivery. Reject a load by filter. At the observed port intake, issue another withdrawal before the tick advances. Cancel before pickup and verify the unclaimed stack returns once. |
| S02c | A partial reservation and a physical claim each protect 11 gold from a port and an arm. Release the claim, verify the pawn delivers 4 and the arm delivers 7. |
| S02d | Two free haulers choose different loads and reserve separate DSU cells. Disconnect their port in transit. Verify both keep their original jobs and claims, deliver directly, then use the restored port for new stock. |
| S03 | A free hauler delivers 5 of 23 steel to a wall frame. Keep 18 protected for 700 ticks, deliver nearby wood, turn protection off to observe a return and reissue, then protect the output again and haul 3 adjacent steel. |
| S04 | Two free haulers, two ports, one DSU and a cooker. No order may start with 6 rice for 600 ticks. Add 7, observe a 10-rice order and delivery to a separate meal stockpile. After 600 more ticks expect 3 rice and one meal. |

S01 and S02a–c use controlled job starts or reservations to reproduce contention. RimWorld executes the hauling jobs. In S02d, S03 and S04 the test configures work, schedules and allowed areas. The game must choose the job and the worker. The tests require actual cargo in transit and delivery, including a non-forced work giver. Tick deadlines allow for different colonists and paths.

The report links to a trace per case in `profile/S*.txt`. It records changes in ownership, counts, job targets, reservations, port events, power, DSU index and pending intake. The audit counts physical items on the map, in hands and inventories, the frame, arms, recipe, product buffer and map retry queue. Each tracked ID has one physical owner. DSU entries and port requests are references. Stable checkpoints compare DSU contents and cached quantities against the occupied cells. The only recipe conversion permitted here is 10 rice into one meal. A missing checkpoint, incomplete trace, timeout, capacity violation or quantity mismatch prevents a pass.

The [video runner](Video.md) uses the same S02a steps and assertions for its headless control, overview and close-up.

### Repair and field drone retries

```powershell
dotnet run --project Tests/Runner -c Release -- --recovery
```

Append `R01` or `D01` directly after `--recovery` to run just one group including its cold load. The default runs both on separate fresh 101 × 101 maps, then loads copies of the two checkpoints. Each of the four processes uses a separate profile. They share the same staged package. The timeout applies per process. The package, DLL hash, game and Harmony options also apply here.

| Case | Required evidence |
|---|---|
| R01a | Break the electric tailoring bench after S.A.L. has started one cloth tuque. The machine must release its claim immediately and keep the same unfinished item, 20 cloth and progress. Withhold the component for 600 ticks, then let a construction worker find the repair without a player order. Save while the worker owns the bench and carries the component. Require a successful repair by +6,000. |
| R01b | Give a player order through the repair work giver. Check actual delivery, consumption, repair and resumed production. |
| R01c | Simulate the repair notification under a controlled competing reservation. Hold the claim for 70 ticks. The machine must wait, then reacquire exactly one claim within 31 ticks after release. |
| R01d | Cold load R01a. Before the first tick verify the original bench, order, workpiece, cloth, progress, repair job, worker, carried part and claims. All repair branches require one cloth tuque, a completed bill and no repeat over 600 more ticks. |
| D01a | Four cultivators face a 3,660-cell field with sowing disabled. Observe paused indexing, then two waves of four designated oaks. Save after a drone has moved away from its station. Require four distinct completed cuts by +3,275, empty probes and retry waits between waves, then eight completed cuts by +5,400. |
| D01b | Deliver 7 gold at +210 and another 7 at +1,980. Check the physical balance in transit. Enable sowing at +3,920 without changing the single-cell plot. Require a drone sowing job, a potato plant and 14 stored gold. |
| D01c | Observe a sleeping station, work after waking, then a designated oak outside its allowed area. Add the distant cell without replacing the order and require a successful cut. |
| D01d | Cold load the flight, check active drone and target identities, station links and reservations before ticking. Complete both waves under the same deadlines. |

The scenarios use a live generator grid. The test sets time of day before setup, disables storyteller events and fixes field temperature at 21 °C. The repair worker has construction level 15 and must meet the game's 100% repair chance. D01 sets up test areas directly. The first station starts without an area restriction, the other three have assigned areas. On reload the Mk.I rebuilds its built-in 11 × 11 coverage. The trace records this separately. The checkpoint compares the three assigned area IDs and sizes. The game searches, reserves and dispatches drones. The observer never removes an unfinished tree to make room for another.

The report links the per-case traces, save hashes and game logs. `result.json` contains the initial result under `Actual` and subsequent processes under `AdditionalRuns`. Each case must reach its ordered milestones and complete a continuous tick audit after grid startup. The field traces distinguish search slices, empty probes, retry waits, launch admissions, jobs, work and actual collection. A missing save reference in the game log fails the run even if all outcomes match.

### Save and restart twice

```powershell
dotnet run --project Tests/Runner -c Release -- --restart
```

This runs one combined scenario with three sequential headless processes and three fresh profiles. It uses the same staged package throughout. The timeout applies to each process separately. You can select a package and pin its DLL as below. Run without `--issue` because all three machine types must share the same checkpoints.

| Process | Action |
|---|---|
| `control` | Create the map and issue the initial orders once. Save at +500, then continue without reloading through +10,000. |
| `resume1` | Load a byte-for-byte copy of the +500 save. Check the loaded state and the first tick. Save the continuation at +750 under a new name. |
| `resume2` | Load a copy of the +750 save, check the state and first tick again, sample the machines at +1,000 and continue through +10,000. |

Only the control uses `-quicktest`. Each new process loads its own `Saves/autostart.rws` via RimWorld's developer autostart. The observer pauses in `LoadedGame`. Even a one-tick offset at entry fails the comparison. The test component is omitted during the synchronous save. The test package is still listed in save metadata. These are private test saves for the same build.

* Four S.A.L. machines hold individual granite and marble chunks for generic and named recipes. The runner checks IDs, bill bindings, reservations, elapsed work and changes in repeat count. The original four orders must each finish once at the same tick as the control, producing 20 matching blocks per lane by +3,000. At +5,000 there must still be 80 blocks. Each full branch issues one new granite order then. Its input ID and start time can differ. It must finish once by +8,000 with 100 blocks on the map, still 100 at +10,000.
* Two database and assembler pairs use opposite construction orders. Check the active recipe, remaining work, queue, one subscription per pair and both imported recipes by +5,000.
* Compare two augers starting with 70 and zero fuel. The active one uses 10 units per 60,000 ticks within a tolerance of 0.001, with one guaranteed drop per 2,000 ticks. The empty one must stay idle. Power is unlimited and random machine breakdowns are disabled.

The scenario disables the storyteller. On the new map only, the probe removes hostile faction pawns before clearing the test area, which can expose ancient dangers. Starting colonists wait away from the machines so their references survive saving. A hostile faction pawn near the machines at a checkpoint invalidates the run.

The summary links to both original saves, both copies, per-process logs and JSON snapshots. The runner verifies distinct process IDs, file hashes, save metadata and ticks. It compares snapshots against the control and also checks expected outcomes independently. Missing references in the game log fail the run even when the game reports a warning. This scenario does not test migration between versions, ordinary pawn AI or a launch without the test package.

### Compare two builds on one save

The first paired scenario covers #938. Use two trusted Evolved package directories or ZIPs. The runner requires different main DLLs and identical staged content outside the main and conflict DLLs. The two game copies use the same runtime, Harmony and probe. Pin the main DLLs with `--before-sha256` and `--after-sha256` when their hashes are known.

```powershell
$packages = @('--pair', '938', '--before', 'C:\Builds\Before.zip', '--after', 'C:\Builds\After.zip')
dotnet run --project Tests/Runner -c Release -- @packages --repeat 3
```

1. A separate process running the before build creates four stonecutting lanes. It saves the map as `baseline/Saves/baseline.rws` before advancing the machines. A vanilla haul designation preserves each loose chunk ID across RimWorld save compression. Colonists wait away from the machines.
2. Each pair starts two new processes. Each loads its own copy of those same bytes using a fresh profile. The runner checks the map, entry tick, tables, S.A.L. machines, orders, inputs and initial state. The probe seeds the initial machine scheduling and the simulation in both branches. Each branch verifies the Core product for all four recipes.
3. The probe observes every tick. It writes the initial state, changes and mandatory checkpoints to each profile's `game-result.json`. A state persists until the next recorded change. During work, elapsed ticks equal the current offset minus `StartedAt`. The runner compares both timelines at the union of their change ticks, including the output buffer before placement.
4. The runner requires both generic bills on the before build to consume their inputs, reach zero repeats and yield no blocks. The named recipes must still produce 20 each. The after build must produce 20 per lane. The deadline is +3,000, followed by observation through +5,000 to catch delayed or duplicate output. A pending bill, a different first discrepancy or a broken control cannot confirm the fix.

Open `summary.md` for the per-branch outcomes. Each `comparison-N.json` records the first divergent tick and lane, the last shared state, both new states, and any drift from the first replay of that build. `inputs.json` and both manifests identify the builds. An overall `PASS` requires the expected old failure and the corrected behavior on every requested pair. Divergent repeats return `FLAKY`. Both `FAIL` and `FLAKY` return exit code 1. Invalid evidence returns 2.

To replay a retained original, add `--baseline <run-id>` using the 32-character ID of the run that created it under `artifacts/machine-tests/`. An imported run keeps its own copy and points back to the original run. This option accepts only a matching fixture, before package, game runtime, Harmony and probe. Each invocation writes a new report. No personal save is needed.

### Choose a build

To test a trusted prebuilt mod, use `--package` with a complete package directory or ZIP. The ZIP can have one enclosing directory. The probe is built from this checkout. The runner takes the two mod DLLs and runtime content from the selected package. Use `--dll-sha256` to pin ProjectRimFactory.dll to a known hash. Omit `--issue` to run all three cases.

```powershell
dotnet run --project Tests/Runner -c Release -- --package "C:\Builds\Evolved.zip" --issue 938 --dll-sha256 $expectedHash
```

For a before/after comparison, run the same probe against each package and compare the four S.A.L. rows. A consumed input and a zero repeat count can still yield zero blocks. The runner checks the output even if RimWorld exits normally.

### Read the result

Each invocation prints its unique `artifacts/machine-tests/<run-id>/summary.md` path. The report includes individual observations and links to `result.json`, the package file hashes, probe results, and build and game logs. The game verifies its actual profile, version, active mod order, assembly path and both the Evolved and probe hashes before preparing the map. The runner checks these again, along with the process ID, case list, check and tick counts, end marker, error log and staged files. It removes the scratch game and build directories after the process exits. Keep all artifacts private.

The exit code is 0 for success, 1 for a failed assertion or game log error, and 2 for a setup failure, invalid evidence, crash or timeout. The game timeout defaults to 180 seconds. Use `--timeout 300` for a slower machine. A timeout stops only the process tree launched by that step. Warnings remain in the raw log for review.

## Run the extended suite manually

Run these tests in RimWorld 1.7 with a disposable game copy and a fresh save data directory. The suite clears part of a newly generated quick-test map, removes pawns and advances the simulation. Leave this test mod out of distribution builds.

1. Build Evolved as described in the root README. Copy the development package into the disposable game's Mods folder.
2. Run `dotnet build Tests/Projects/Integration -c Release` in the repository root.
3. Create a separate test mod in the same Mods folder. Copy this project's `About` directory into it and put just `bin/Release/net10.0/MachineTests.dll` in its `Assemblies` directory.
4. Enable Harmony, Core, Evolved and `umanamente.rfe.machinetests` in that order in the test profile, with DLC disabled.
5. Launch the disposable RimWorld executable with `-headless -quicktest -rfe-machine-tests -savedatafolder=<absolute-test-profile-path>`.

The game exits after the run. Check that a new `results.txt` in the profile ends with `PASS` and review the game log for errors. The process exit code alone does not indicate success.

### Architect menu grouping

Append `-rfe-menu-grouping` in a fresh profile to verify the default dropdowns.
In a second profile enable the setting to disable some menu grouping and
restart with both `-rfe-menu-grouping` and `-rfe-expect-separate`. This checks
the ten individual build commands and the neighboring entries that stay grouped.

### Construction patch order

Append `-rfe-construction-regression` to the manual quick-test command instead of the menu flag. The observer verifies both the Harmony registration order and sorted execution order for the three construction patch groups. It then exercises a wagon service order, insufficient materials, a failed order, a missing target, storage filters and splitter selection and output state across failed construction. A loaded wagon then drives a short way, and its cargo must arrive stack by stack. Check the new results.txt and the game log.

### Packed machines

Append `-rfe-packed-machines` to inspect a basic assembler, S.A.L. and learning
assembler as trader stock, after installation, after uninstalling and once
reinstalled. The last machine also goes through this cycle with a bill in progress.

### Assembler styles

Enable Royalty and Ideology after Core and append `-rfe-assembler-styles`.
The scenario runs 12 cataphract helmet orders and 12 charge rifle orders.
It checks global, explicit and basic styles on delivered products, shortening
only the work countdown after the assembler takes the required materials.

### Vanilla Social Interactions Expanded

Enable Vanilla Social Interactions Expanded with trait acquisition on in the isolated profile.
Replace `-rfe-machine-tests` with `-rfe-social-traits`. The scenario exercises the family death
thought for a colonist and the hidden factory worker. Both retain the memory, but only the
colonist should gain a trait and generate a letter. Check `results.txt` for `PASS`.

### Loading Progress

Enable Harmony, Loading Progress 0.21.3, Core, Evolved and the test mod in that order.
Turn on startup impact tracking and enable the five Evolved options that disable default
storage restrictions, storage destruction, furnace fuel, infestations and miner penalties.
In the Evolved settings XML the five boolean keys are `turn.off.storage.default`,
`turn.off.dsu.destroy`, `turn.off.furnacefueluse`, `turn.off.infestation` and `turn.off.minersnerf`.
Restart into a fresh quick-test map with the same settings and add `-rfe-loading-progress`.
The test checks attribution for all eight operations, startup errors and runtime definitions.

### Conveyor timing

Add `-rfe-time-belts` to run a separate timing scenario instead of the regression suite.
Ten loops carry 260 stacks on 780 powered belts. The test warms up for 12,000 ticks,
then records 16,000 full simulation ticks and checks that cargo moved. Compare multiple
fresh processes in alternating order. Map generation and background work affect the
result. This headless scenario does not measure frame rate. Run the normal suite separately.

### Corpse equipment

Add `-rfe-corpse-equipment` to run the butchery regression on a fresh map.
The scenario compares a pawn, S.A.L. and programmable assembler using equipped human corpses.
It checks completion, delivered recipe products and the original clothing, weapon and inventory IDs,
including their stack sizes, hit points, quality, taint and ownership.

### Digital storage quantity limits

Run the same test mod with `-quicktest -rfe-dsu-limits` (in place of
`-rfe-machine-tests`) and a fresh profile. The test uses S.A.L. and assembler
orders to take 20 cloth from each 40-cloth warehouse, directly and through smart
ports. It checks the immediate and 60-tick limits against physical stock, with
7 gold left in each warehouse to prevent an empty-store refresh from hiding
a stale cloth count. Check `dsu-results.txt` for `PASS`.

To repeat the partial-consumption test on identical input, copy
`Saves/initial.rws` to `Saves/autostart.rws` in a different fresh developer
profile and launch without `-quicktest`, using `-rfe-dsu-limits -rfe-dsu-first`.
For two cold restarts, copy `Saves/checkpoint.rws` to `Saves/autostart.rws`
in another fresh developer profile and run `-rfe-dsu-limits`. This stage
consumes the remaining cloth and writes another checkpoint. Copy that
checkpoint to a third fresh profile as `Saves/autostart.rws` and run
`-rfe-dsu-limits -rfe-dsu-final` to verify the empty cloth stock and products.
Use separate disposable game copies and compare the save hashes.

### Remote port reachability

Replace `-rfe-machine-tests` with `-ports-probe` to test the optional CanReach mode
on a colony with one isolated digital storage unit. The test checks powered,
unpowered and occupied ports, construction material discovery when the pawn is
enclosed with the port, and selection of the accessible port when another linked
port is sealed off. A successful job must reserve the actual stack and return it
intact after cancellation.

The test then lets hungry colonists eat meals from a storage unit behind walls and
from an open one, with the mode on and off. The game searches for the food and runs
the job. The nearest port can be walled in or belong to another unit. An unpowered,
occupied or forbidden port must not give access. Meals are counted after each case.

Bills with one and two ingredients follow the same setups. Each bill must finish in one
job. Other cases cover two ports, a bench beside the port, two stacks of one kind and a
ready job without the ingredient search. An interrupted job, or a port that loses power
during one, must not lose stock.

Add `-ports-case=<group>` to run only some groups, separated by commas: `reach`, `food`,
`near`, `denied`, `bill1`, `bill2`, `ports`, `interrupted` or `bypass`. `ports-jobs.txt`
in the profile records jobs and deliveries.

### Storage repair menu

Use a fresh quick-test profile and `-rfe-storage-menu-test` in place of
`-rfe-machine-tests`. The test checks that a damaged DSU containing 280 full
stacks offers an enabled repair command without item orders, while a crate
with menu hiding disabled retains its item targets. It also selects the DSU
repair and checks the resulting pawn job and stock balance. Check `results.txt`
for the final `PASS`.

### Mass storage placement

Replace `-rfe-machine-tests` with `-rfe-storage-placement` to run the placement regression.
The scenario checks each cell of the small and large wooden crates and digital storage unit
in both output modes, full capacity, partial-stack conservation, filter rejection and an ordinary stockpile.

### Sushi recipe integration

Use `-quicktest -rfe-sushi-recipes` with the same disposable game and test mod.
Enable the official Vanilla Expanded Framework, Vanilla Fishing Expanded,
Vanilla Cooking Expanded, and Vanilla Cooking Expanded - Sushi before Evolved.
Run once with Core alone and once with Odyssey enabled. The test checks that the
manual sushi table has its current recipes, cooker II offers four recipes and
cooker III offers seven, with each recipe available exactly once. It also checks
surimi in the food processor and executes the offered recipes to verify output.
Check `sushi-results.txt` for `PASS` and the game log for recipe cross-reference errors.
For a profile without the Sushi dependencies, pass `-rfe-sushi-absent` as well.

### Interrupted S.A.L. refunds

Replace `-rfe-machine-tests` with `-rfe-refund`. A machining table makes one shell
and starts a second while the first travels to the target stockpile. The second
job must return both stacks intact without sending ingredients down the belt.
The test writes `transit.rws` before delivery. Add `-rfe-refund-full` to fill
nearby cells and exercise deferred placement. In a fresh profile, load a copy
of `blocked.rws` with both flags and without `-quicktest` to verify that both
stacks wait for space across a restart and return exactly once.

### Puller delivery to a full belt

Replace `-rfe-machine-tests` with `-rfe-puller` to test a full belt, a partial
stack merge and an ordinary ground output. The test counts steel on every tick
and checks both deliveries after the exit opens. For a cold restart, load a
copy of `blocked.rws` in a fresh profile with `-rfe-puller -rfe-puller-restart`
and without `-quicktest`. The two pullers must retain 37 and 32 steel until
the belts can accept them.
