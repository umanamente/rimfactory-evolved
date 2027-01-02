# RimWorld 1.7 compatibility matrix

From the repository root on Windows, use .NET 10, the game and Harmony for 1.7. Each invocation builds a private copy of the mod and two observers. Run the baseline alone, select several profiles, or omit `--profile` to request the full matrix.

Use `--compat-language` with any compatibility profile to check the selected language in the isolated game. Supported values are `English`, `Russian`, `ChineseSimplified`, `ChineseTraditional`, `Korean`, `PortugueseBrazilian`, `Ukrainian`, `Italian`, `Finnish`, `French`, `German`, `Spanish`, and `SpanishLatin`. The observer verifies loaded English-source keys in the active Evolved folders and records applied DefInjected paths, including unresolved and inactive fields, in `localization.json`.

```powershell
dotnet run --project Tests/Runner -c Release -- --compatibility --profile core
dotnet run --project Tests/Runner -c Release -- --compatibility --mod-dir $revived --profile revived-first --profile revived-last --profile switch
dotnet run --project Tests/Runner -c Release -- --compatibility --mod-dir $revived --mod-dir $drones --profile drones --profile migrate-drones
dotnet run --project Tests/Runner -c Release -- --compatibility --mod-dir $revived --mod-dir $drones --mod-dir $materials --mod-dir $insanity --mod-dir $fridge --mod-dir $lite
dotnet run --project Tests/Runner -c Release -- --help
```

Each variable represents the path to **one trusted runtime mod folder** containing `About/About.xml`. External code runs locally with the game's permissions. Supply only the packages you want to test. The runner never synchronizes subscriptions, fetches packages, edits installed mods or searches personal saves. It reads the explicitly named packages, Core, the requested local expansions and Harmony. Use `--game`, `--harmony`, `--timeout` (per process), `--package` and `--dll-sha256` as for the [other machine tests](Integration.md). A supplied Revived folder must match the [pinned runtime](Migration.md). Use unmodified add-ons and clean copies without Git metadata.

The runner stages one private game per invocation. Each trial uses a fresh data folder and a new headless process, except that a requested switch reuses the same data folder in a second process. Installed inactive providers remain visible to the manager. The game saves and reloads only generated test colonies. Game copies are disposable. All evidence stays under `artifacts/machine-tests/<run-id>/`.

## Update the tested mods list

Edit [mods.json](../../Gamers/Compatibility/mods.json) against [its schema](../../Gamers/Compatibility/mods.schema.json). Keep one entry per Steam Workshop ID. Copy the exact package ID and Steam URL. Both category and relationship are optional. Category describes the part of the game. For relationship, use `addon` for extra content, `integration` for a bridge to another mod, `patch` for a behavior fix, `retexture` for a visual replacement and `independent` for a standalone mod. Omit a field when its value is uncertain.

Append test results in UTC date order. Keep older entries, including failures. The last run wins on the same date. An empty history means untested. Record the exact game build, Evolved version and Workshop manifest ID as strings. Use `null` for an unknown mod version. A newer build on Steam calls for a retest.

Record the load order used, DLC, dependencies, method, features exercised and limits of the result. Mark a mod compatible only after exercising its main feature in the game and reloading the save. Use `limited` for partial support, `patch_required` for a known fix that is still needed and `incompatible` when the mod cannot be used. Set `featureIncluded` separately if Evolved already covers its purpose.

Run `dotnet run --project Tests/Runner -c Release -- --docs --write` and then `--docs`. Commit the data and the generated [table](../../Gamers/Compatibility.md) together. Review any guidance around the table when updating the results. The website uses the same data for search and history.

## Mods that changed after their test

[compat-watch.yml](../../../.github/workflows/compat-watch.yml) asks Steam once a day for the present build of every tested mod. [mod_watch.py](../../../Build/Compatibility/mod_watch.py) compares it with the `workshopManifestId` of the last test. It saves nothing in the repository.

- When a build differs, or a mod is hidden or removed, the workflow opens one issue with the label `compat-retest`. The issue lists these mods in a table.
- Each later run renews the table and the time of the last check. A comment announces every further mod or build once, so GitHub sends one mail for it.
- A mod leaves the table when `develop` has a test of its present build. The workflow closes the issue when the table is empty.

The date of a Workshop page also moves when the author edits the description. Only the build counts.

To check less often, set the repository variable `COMPAT_CHECK_DAYS` to the number of days. A run from the **Run workflow** button always checks. `python3 Build/Compatibility/mod_watch.py show` prints the table and changes nothing.

## Test the changed mods again

[retest.py](../../../Build/Compatibility/retest.py) does the whole retest on a computer with RimWorld 1.7, [steamcmd](https://developer.valvesoftware.com/wiki/SteamCMD), dotnet and git. Name steamcmd with `--steamcmd` or the variable `STEAMCMD`. It needs no Steam account.

```powershell
python Build/Compatibility/retest.py                # the mods whose build on Steam differs from their last test
python Build/Compatibility/retest.py --all          # every mod, after a release of Evolved or an update of RimWorld
python Build/Compatibility/retest.py 2037491557     # these mods
python Build/Compatibility/retest.py --add 1234567  # a mod that the list does not have yet
```

1. steamcmd downloads the present builds of the mods, of the mods they require, of Harmony and of the released Evolved into `artifacts/compat-retest/`. `--checkout` tests the checkout instead of the release and records nothing.
2. The runner tests each mod in private copies of the game. A mod with a `testProfile` in the list runs that profile of the matrix, and its entry has `"coverage": "feature"`. Every other mod runs the profile `mod-PACKAGE_ID`: the test factory of Evolved next to the mod, a new colony, a save and a load of it in a second process, with no error in the log. Its entry has `"coverage": "smoke"`. The table of the guide shows the two kinds as “Scenario” and “Load and save”.
3. A mod that passes gets a new entry at the end of its `tests`. A profile repeats the `testedFeatures` of the last entry that a scenario made, because it checks the same things. The table of the guide is written again.
4. The script prints the results and asks. After `y` it commits the two files on a branch `compat/retest-…`, pushes it and opens a pull request to `develop` with `gh`. It merges nothing. Without a signed in `gh` it prints the link that opens the pull request. It only offers this from a clean checkout at the tip of `develop`. Otherwise the two files stay changed in the working tree.

The script records nothing for a mod that fails, that lost a required mod, or whose last result is `patch_required` or `incompatible`. It names the reason and the folder of the run. Read the log and write that entry by hand, as the section above describes. A mod that does not name RimWorld 1.7 among its supported versions gets `limited`.

To give a mod a scenario, add a profile that exercises its features to the matrix and name it in `testProfile`. Write the first entry with its `testedFeatures` by hand.

## Profiles

| Names | Checks |
|---|---|
| `menu`, `core` | Normal menu, including inactive providers when supplied. The Core map has no active expansions. It checks research, one S.A.L. order, save, load and logistics. |
| `royalty`, `ideology`, `biotech`, `odyssey`, `anomaly`, `rbo`, `four-dlc`, `five-dlc` | Individual expansions, Royalty + Biotech + Odyssey, the four excluding Anomaly, or all five. Biotech checks the recycling recipe and production on polluted terrain. Odyssey checks aquaculture and moves a loaded DSU via the game's gravship generation and placement routines on one map. It verifies stack locations, quantities and index thresholds before departure, after landing and after reload. Flight planning, world travel and piloting are outside this test. |
| `revived-first`, `revived-last`, `lite-first`, `lite-last`, `triple` | Conflict folder and assembly, zero Evolved ThingDefs, port provider, translated modal, pause and save guards, accept/cancel behavior. The Lite rows require a real package. |
| `switch`, `switch-dlc`, `cancel`, `short-write`, `cli`, `autoload`, `guard-addon` | Revived removal, with and without the RBO expansions, mod-list cancellation, truncated write and rollback, command-line mod list, developer autostart on a copy of a generated Revived save, and refusal with Drones. The observer invokes the dialog handler twice and intercepts the game's restart request. The launcher checks the one byte-identical backup, remaining ID order and expansions, then starts the same profile with a fresh PID. This exercises the handler and persisted result. Physical button input and OS/Steam relaunch are outside this test. |
| `fixture-lite-first`, `fixture-lite-last`, `fixture-triple`, `fixture-xml` | Synthetic package-ID and XML contracts. Lite fixtures use a single marker Def and run only in the absence of real Lite. XML probes cover legacy requirements, `MayRequire`, `MayRequireAnyOf`, explicit Evolved branches and early `LoadFolders` selection including `IfModActiveAll`. |
| `localization-addons` | Menu-only check of translations loaded from Drones, Insanity, Aquaculture and Biotech. Use with `--compat-language`. |
| `drones`, `materials`, `insanity`, `addons` | Effective dependency provider and in-memory reversal followed by the game's sort command. A separate profile loads the declared order. Four Drones stations clean dirt, mine steel, cut a tree and deliver eight gold. Materials makes ten mixed plastic and five sand. Insanity fuses ten X, ten Y and a chunk of volatite into forty Z. The combined row runs all three on one map. |
| `migrate-drones`, `migrate-materials`, `migrate-insanity` | Direct transfer with one unchanged add-on. Revived creates a colony with queued orders. Independent Revived and Evolved processes load identical copies. Compare tick, persistent IDs, bills, research and resources at entry and after production. See also the [two-restart migration suite](Migration.md). |
| `rimatomics`, `rtfuse` | Rimatomics helper, registered nuclear work type and autonomous hauling within the default radius, or RT Fuse circuit breaker and conditional shader Def. These tests do not operate a nuclear plant or inspect rendered shaders. |
| `rimfridge`, `pickup`, `haul-guard`, `construction`, `recipes` | RimFridge, Pick Up And Haul, Haul Loop Guard, Smarter Construction and Materials. Each runs the same S01–S04 logistics contract as Core. Pick Up And Haul carries loads in the inventory and unloads at the storage, so with it S02d and S04 follow those loads to the storage instead of the port. Every map profile compares food on a powered fridge port with food at ambient temperature. With RimFridge its component cools the port, otherwise our own one does. |
| `nutrient-paste` | Vanilla Nutrient Paste Expanded with Vanilla Expanded Framework. Four paste grinders stand next to a vanilla hopper, a smart hopper, an I/O port and a fridge I/O port in output mode. Each must turn its food into the same number of meals, on a new map and after reload. A vanilla dispenser takes food from a smart hopper. |
| `bill-tab` | Nice Bill Tab. An assembler learns one stonecutting recipe from its database, and the tab must list exactly this recipe after reload. A second assembler without a database shows none, and the stonecutter keeps its own list. The menus that paste a bill use the recipes of the machine too. |
| `combat-extended` | Combat Extended. Dispensers load two turrets, a mortar, a mortar that a colonist mans and a turret that takes its rounds one by one and an automatic loader, and the number of rounds around them is compared. One turret starts with another kind of ammunition. S.A.L. makes a batch at the ammunition bench, an assembler makes one that it learned there, a drone reloads a turret, and a colonist takes ammunition of their loadout from a digital storage unit. The profile checks the drone and the recycler recipe too. It replaces the measuring of animal pictures, because a headless game has no graphics card. |
| `neceros-vaults` | RimFactory Neceros Patch (Continued). The small and the large vault have 512 and 1,024 stack slots and keep 25 steel and 7 gold through the reload. Taking the gold out leaves one counted stack. |
| `item-totals` | PRF 物品合计. A cold and a digital storage unit each get stacks of 75 and 10 steel and 7 gold. Each has one totals tab, which lists 85 and 7 on the new map and after reload. |
| `retextured` | Project RimFactory Revived Retextured. The game must choose the texture of the add-on at every path that the add-on supplies. A furnace and the four sides of a research terminal are drawn with them. |
| `fridge-pickup`, `work-fridge`, `construction-fridge`, `recipes-fridge` | Pair the relevant mod with RimFridge and repeat logistics and the cold start. |
| `mint-menus` | Dubs Mint Menus. Its bill list must show the one recipe that an assembler learned from its database, nothing for an assembler without a database, and the usual recipes of a stonecutter. |
| `lights-out` | LightsOut. An idle electric stove goes to standby, and an idle automatic cooker keeps its full power draw. |
| `adaptive-storage` | Adaptive Storage Framework. For two crates and a digital storage unit it must report the number of stack slots that Evolved gives them. Each keeps 225 steel through the reload. |
| `quality-builder` | QualityBuilder. It reads construction skill 20 from a drone after the three drone projects, lets the drone build to a quality while construction is on, and refuses it when construction is off. |
| `social-interactions` | Vanilla Social Interactions Expanded. A colonist who loses a parent gets a new trait and a letter. The hidden worker of the machines keeps the memory and gets neither. |
| `isorim` | IsoRim Waylith. The prefix of Evolved runs before the one of IsoRim when a thing is drawn. Three stacks in a closed crate stay hidden, and gold on a shelf is drawn. |
| `buy-anything` | BuyAnything with Adaptive Storage Framework. Its catalog sells steel and does not sell the service item of a wagon. |
| `research-powl`, `research-tree` | ResearchPowl and Research Tree (Continued). Evolved finds the method that rebuilds the tree. |
| `jewelry` | Jewelry. The four miners leave sapphire, ruby and diamond out of the usual ores and give them as a bonus. |
| `fishing`, `fishing-odyssey` | Vanilla Fishing Expanded without and with Odyssey. The two fish farms give its fish as a bonus. Without Odyssey the mini fishing station is built too. |
| `alpha-biomes` | Alpha Biomes. The third deep quarry leaves its chunks out. |
| `cooking` | Vanilla Cooking Expanded. The food prepper and the third cooker take the recipes of its tables, and a built cooker offers every grill recipe. |
| `sushi` | Vanilla Cooking Expanded - Sushi. The cookers and the food prepper have its recipes, and the second cooker makes one order of simple sushi. |
| `recycling` | Vanilla Recycling Expanded with Biotech. The cold port takes its specialized packs. |
| `brewing` | Vanilla Brewing Expanded. A built fermenting barrel offers eleven of its drinks, and the cold port takes its musts. |
| `fish-industry`, `fish-industry-odyssey` | FishIndustry (Continued) without and with Odyssey. Its fish are animals, so the two farms list their meat, and the freshwater farm makes one order of ten. With Odyssey the mod leaves its fish out, and the farms give only the fish of the game. |
| `steelmaking` | Vanilla Iron and Steel (Continued) with Coal Expanded (Continued). The blast furnace forges ten iron with coal into ten steel. The recipe has an empty ingredient without a coal mod. |
| `medieval` | Vanilla Factions Expanded - Medieval 2. Two barrels make ten wine from ten must and ten mead from thirty honey. The trial shortens the work of both recipes. The wine has a quality, and the cold port takes must. |
| `compact` | Project RimFactory - Compact. A belt that ends at a wall gives 21 silver to the wall port after the reload, and the bound storage holds it. |
| `save-our-ship` | Save Our Ship 2 with Vehicle Framework and Ideology. Without Ideology the mod logs an error of its own. Drones have the vacuum stats. A ship takes an archive, a digital storage and a crate to orbit with their contents. The runner marks the update notes of Vehicle Framework as read in its copy of the mod, because the game cannot show them before there is a world. |
| `mod-PACKAGE_ID` | Any other supplied mod, under its package ID in lower case, after the supplied mods that it requires. The test factory must work on a new map and after reload with no error in the log. It does not use the features of the mod. [retest.py](#test-the-changed-mods-again) runs it for a mod without a profile of its own. |

The [profile table](../../../Tests/Runner/Matrix.cs) contains the exact package IDs. A passing presence check only establishes the tested behavior. The production fixture uses unlimited power, pre-completed research and a fixed quick-test setup. S.A.L. must turn one granite chunk into 20 granite blocks after reload. The deadline is 4,000 ticks, 6,000 with drones, 8,000 with Combat Extended or `steelmaking`, or 14,000 with Insanity. S01–S04 run on a separate map with their own power network, actual haulers, reservation checks and resource accounting including carried items and inventory. Their vanilla job expectations can flag a changed driver. Inspect the trace before attributing that change to lost cargo.

## Test maps

Every `map` profile builds its map from a script and saves it as `<profile>/new/Saves/checkpoint.rws` in the run folder. Copy that file into the `Saves` folder of a separate profile to look at the map by hand, with the same mods enabled. Keep saves out of Git. One takes 2.2 MB, or 0.8 MB compressed, and is tied to one version of the game and of each mod. The script that builds it takes a few kilobytes and works with the next version too.

## Results

Open `summary.md` and `result.json` first. `manifest.json` records file hashes, package fingerprints and versions where declared. `folders.json` lists 1.7 selection rules, matching requested profiles and unused directories. Rule matches predict activation. Each successful observation in `runtime.json` records the actual PID, save folder, order, roots, loaded folders, assemblies, hashes, provider and missing dependencies. Read `menu.json`, `factory.json` or `game-result.json` alongside the process logs. A switched profile preserves the first observation with the `before-` prefix.

* `PASS` means all checks for that profile passed. A conflict row passes when the guard behaves correctly. Keep the conflicting packages disabled in ordinary play.
* `LIMITED` means the requested checks passed with a game-version warning. Exit code 0 permits both successful statuses.
* `FAIL` and `TIMEOUT` return 1, including game errors even when production succeeded. Inspect the failed stage and its control before assigning the cause.
* `NOT_TESTED` marks missing inputs or an inapplicable synthetic case. Incomplete coverage without failures returns 2, as does a setup error. Missing packages never count as passing. A real Lite profile cannot pass through a synthetic marker.

Repeat a profile by supplying the same inputs and selecting its name. Compare package fingerprints and the actual DLL hashes. Preserve all failed runs and repeat evidence. The suite makes no compatibility claim for absent packages, RimWorld 1.6 or personal mod lists.
