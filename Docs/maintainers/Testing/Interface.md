# Interface, graphics and language checks

Run these commands from the checkout root with the .NET 10 SDK.

```powershell
dotnet run --project Tests/Runner -c Release -- --catalogs
dotnet run --project Tests/Runner -c Release -- --catalogs --package <dir-or-zip>
dotnet run --project Tests/Runner -c Release -- --interface
dotnet run --project Tests/Runner -c Release -- --interface --screen en --screen ru --screen compact
```

The first command needs no game. The graphical suite needs Windows, a working desktop renderer, RimWorld 1.7 and Harmony. Run it on a local machine with a GPU. Use the same `--game`, `--harmony`, `--package`, `--dll-sha256` and per-process `--timeout` options as the [machine tests](Integration.md). Use a package built for the current API. The suite uses the desktop game's IMGUI backend. Run the catalog command separately in offline CI.

The catalog audit evaluates the Release Compile items of the main and Conflict projects at invocation time and checks them against the current source roots and owned code files. A missing mandatory root or omitted existing source produces an infrastructure error. Removing a complete feature with all its inputs can be a legitimate checkout change. An external package can be a directory, a ZIP with the mod at its root, or a ZIP containing a single mod folder. The audit rejects multiple package roots, including deeply nested copies, and conflicting ZIP paths. It reads an external package without assembling a replacement. The report identifies the current source checkout and the supplied package; its reference classifications do not establish that the external DLL was built from those sources. A graphical run with an external package records source references as NotScanned.

Each invocation creates `artifacts/machine-tests/<run-id>`. The interface suite stages a private copy with Core, Harmony, Evolved and the test observer. It checks the active package order, process, profile, hashes of the loaded mod, Harmony and observer, version and staged file manifest. It never reads colony saves from a player profile. The observer and its event hooks belong only in the temporary game.

| Screen | Language | Target pixels | UI scale | Cold reload |
|---|---|---|---|---|
| en | English | 1920×1080 | 1 | yes |
| ru | Russian | 1920×1080 | 1 | yes |
| compact | Russian | 1024×640 | 1 | |
| compact-en, compact-de | English, German | 1024×640 | 1 | |
| scaled | English | 1920×1080 | 1.25 | |
| zh-hans, zh-hant, ko, pt-br | Simplified Chinese, Traditional Chinese, Korean, Brazilian Portuguese | 1600×900 | 1 | |
| uk, it, fi, fr, de | Ukrainian, Italian, Finnish, French, German | 1600×900 | 1 | |
| es-es, es-419 | Spanish (Spain), Spanish (Latin America) | 1600×900 | 1 | |

A window rounded by one physical pixel is reported for review. Larger changes or a scale reset fail verification. A cold reload copies a hash-checked checkpoint into another profile, compares the tick, identifiers, binding, limits, counts and output cell, then reopens the port.

## What runs

- Create a seeded map, clear the test area, control light, power and weather, and capture day and night. The scenario uses a paused simulation with explicit ticks except during the visible drone flight and the speed hotkey check.
- Inspect resolved construction commands, including standalone entries, shared groups and inherited dropdowns. Test each visible group's active command and actual float menu option against the expected texture, including the dedicated small drill icons. Render the cooking, drill and port menus with their real widgets. The harness places those menus directly.
- Send synthetic mouse, scroll and key events through game windows and the play UI. Observe a drawn tooltip, text focus, 12/37 limits, speed-key suppression, scrolling nine rows, filtering to Store 08, then picking Store 00 on the map with 23 stored steel. Check the binding and selection, target bounds, overlapping controls and text widths. Change the output on the map. Open the group context menu, enter group creation and dismiss it.
- Create and cancel a bill through the bill stack API. Cook one meal from ten rice. Observe the drone's in-flight draw position and the removal of a designated oak. Ask the storage tab's real order provider for a fine meal, open its menu, click the order and verify a forced ingest job, consumption within 2,000 ticks and the remaining steel.
- Switch a transfer arm on, choose a job and type the number of items. The digits must not change the speed of the game. Open the window for two arms with different jobs. Let a belt collect 12 of 20 steel and select a whole line of belts.
- Point at steel in both forms of the resource list and read the archived amount.
- Open the window of the wagons on a map with five of them. Click through the strip, the upgrades, the queue, every settings card, the list of materials and the fleet table by the texts on the controls, and check what the clicks changed.
- Verify PNG structure, CRC, dimensions, visible region, contrast, distinct captures and day/night brightness. Inspect the screenshots for appearance, overlap and legibility. Pixel checks alone cannot decide artistic quality or translation accuracy.

## Reading results

`summary.md` links the frames. `ui.json` contains the individual verdicts, hashes, pixel measurements and observed dimensions. Each profile retains the actual events, measured labels, command texture names, frame numbers, simulation ticks, regions and logs. The known missing Epic Vulkan overlay manifest is reported separately as an external warning. Other game errors remain failures. Review items include clipping, fallback, missing glyph candidates and unconfirmed injections. A failed catalog audit fails the aggregate even when all actions succeeded. The graphical checks still run.

`catalogs.md` and `catalogs.json` separate the main mod, conflict warning and compatibility folders. They report duplicate keys, argument multiplicity, selected grammar tokens, rich text, empty or stale candidates, case-sensitive texture paths and untranslated keys. The reference scan classifies literal calls and potential dynamic constructions in the checkout. It cannot prove a key is unused. For a graphical run with a supplied package, the source scan is omitted. The offline catalog command checks the supplied package against the current source checkout. English DefInjected source text usually lives in defs. Only profiles with loaded game evidence confirm injection paths. `translation.json` compares active mod definitions, actually applied fields and loaded keys. Core-only runs leave the conflict and conditional add-on translations at static coverage.

Use `--screen` to repeat a suspect row. Review screenshots, read the contrasts and compare the exact DLL, language and scale before diagnosing changes. Human proofreading, a physical pointer and the first production line from the shipping package without a helper remain separate release checks.

Check `LoaderMessagesAllMods` in `translation.json` even when all tested fields were applied. RimWorld combines messages from Core and active packages. Check the def name and file against the staged catalogs before attributing a warning to Evolved.

## Regression evidence

```powershell
dotnet run --project Tests/Runner -c Release -- --review-regressions <run-id>
```

Substitute a 32-digit hexadecimal run directory name. This reads local evidence and writes a new `regressions.json` without changing the original. New catalog, interface, [compatibility](Compatibility.md) and [migration](Migration.md) runs also record the applicable matches. Keep the original result and all traces for future comparisons.

| ID | Reproduction input | Symptom |
|---|---|---|
| S01-RETURN | core, logistics S01a | The same 75 steel return through the carrier after withdrawal. Nine uranium remain out at the 1,050-tick retry deadline with 768 indexed slots. |
| S02-INDEX | core, logistics S02a | The 14-steel deposit and physical stack appear on the failing tick with zero indexed stacks and one pending update. |
| DRONES-FUEL | drones, addons, migrate-drones | WarDroneStation reports two fuel components with capacities 20 and 10. |
| MAT-FOSSIL | materials, recipes, recipes-fridge, addons, migrate-materials | PRF_Fossil is marked smeltable with no output. |
| MAT-CONCRETE | same rows | Missing Misc/Concrete and a null material source occur in the same process. |
| MIG-GOLD | combined migration | Seven gold reach the output, are picked up again and end up in the full DSU. Compare with the critical stockpile variant. |
| MIG-DOMINANT | archived D-MIG-03-stone | The old save warns about a dominant steel reference. Loading fails to resolve the same ID. |
| UI-INSPECT | compact, filter | The inspect pane overlaps the back or unlink control. |
| UI-PORT-RU | ru, limits | The Russian I/O port name exceeds the allocated text width. |
| UI-PORT-ZH-S, UI-PORT-ZH-T | zh-hans, zh-hant, limits | The simplified or traditional Chinese I/O port name is truncated. |
| L10N-ORDO | Main, ChineseTraditional | Malformed markup in PaperclipFactory_OrdoText. |
| L10N-SPEED | Main, ChineseSimplified | AtomicReconstructionTab_Speed uses argument 0 twice and argument 1 once. |
| L10N-INSANITY | Compatibility/Insanity, ChineseTraditional | Malformed PRFRiemannHypothesis description. |
| L10N-FORGET | Main, Russian | The English key PRF_RecipeTab_Button_Forget has no Russian entry. |
| L10N-FALLBACK | zh-hans, zh-hant, ko, pt-br | One or more of the five sampled port, output and group labels uses English fallback. |

The interface signatures require a completed trial and the expected PNG digest. Read the matching warning text for the measured bounds or keys. Catalog signatures require the relevant language and field or a reference key for the missing translation. The catalog-only scan omits graphical cases. A fallback or a shortened title calls for review and can be intentional. The primary suite keeps its own verdict.

The independent scan returns 1 for a reproduced symptom, 2 for missing required evidence or no supported rows, and 0 when the signatures were absent. These are signature checks. A different failure still belongs to the original suite verdict. Older matrix reports may include incomplete profiles alongside verified ones. Inspect individual rows. A single successful retry does not close an intermittent failure. Re-run the same fixture against a candidate and compare both reports before closing a regression.
