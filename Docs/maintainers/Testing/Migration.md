# Revived 3.0.0 save migration

Run from the repository root on Windows with .NET 10, RimWorld 1.7 and Harmony for 1.7. Provide the **runtime mod directory** of Project RimFactory Revived at revision `ede0db655d1f97120a6b42da265716919537ccf2`. The runner checks the exact 776-file manifest, including the original DLL with SHA-256 `B64B045957EFCCD3DD34BB48CCE40F7302E79370E57DE9CDA1D9B95206661E79`. A source checkout, an updated Workshop copy or a rebuilt DLL will fail the check.

```powershell
dotnet run --project Tests/Runner -c Release -- --migration $revived
dotnet run --project Tests/Runner -c Release -- --migration $revived --case D-MIG-03
dotnet run --project Tests/Runner -c Release -- --migration $revived --case combined --baseline $runId
dotnet run --project Tests/Runner -c Release -- --migration $revived --case combined --baseline $runId --gold-stockpile
```

The default run creates four separate colonies and a fifth with all four workloads. Use `--package <dir-or-zip>` and optionally `--dll-sha256 <hex>` to replace the checkout build on the Evolved side. The usual `--game`, `--harmony` and per-process `--timeout` options apply. Use `--baseline` with a previous migration run ID to reuse the originals after verifying the provider, runtime, observer, original evidence and save hashes. The runner never accepts arbitrary colony files. Keep game files, test profiles, saves, observers and reports out of release packages.

## What runs

The runner stages two separate copies of the game. Both load Harmony, Core and exactly one provider. There are no DLC or add-ons. Every process receives a new data directory. Both providers use fresh global settings. The observer records the Lite, fuzzy search and conveyor cable defaults separately from colony state. A previous player's personal mod preferences are outside this test.

1. **original** creates a seeded quick-test map with Revived. It sets local noon, clears the test area, supplies a fueled power grid and advances the simulation. It removes its game component during the synchronous save. The mod list in the save header still identifies the observer. No test object is serialized into the colony. The runner checks the header, the tick, the absence of Evolved port fields and the SHA-256 digest. It never edits save XML.
2. **control** and **migration** load copies of those exact bytes under Revived and Evolved. The observer checks the loaded assemblies and mod order, pauses in `LoadedGame`, and compares the entry, the first tick and the end of the same work interval. The only cross-provider normalization is an absent advanced port setting becoming machine access off and pawn intake on. The migration branch then changes one port in the base scenario and saves.
3. **restart1** loads the Evolved checkpoint in a new process, runs another 120 ticks and saves. **restart2** loads that save and runs a fresh order. Each load must match its own preceding checkpoint.
4. **rollback** independently loads the original bytes with Revived and repeats the control. This tests recovery from an untouched backup. Downgrading a save rewritten by Evolved is outside the test.
5. **plain-old** and **plain-new** open the original and the second Evolved checkpoint without the observer. A read-only ClrMD check inspects only the runner's own child process. It verifies the loaded packages and assemblies, one live map, and an advance of at least 120 ticks. It records `clock.json` and ends that process. No dump is written. This check requires access to the matching .NET runtime diagnostics library. A queued autosave in headless 1.7.5041 can wait for a GUI repaint.

## Workloads

| Case | State at the original save | Required outcome |
|---|---|---|
| D-MIG-01 | Conveyor research, available stone recipes, two linked advanced ports, two arm filters and modes, linked shelves and a stockpile | Same IDs, links, research, recipes, area and filters. One port changes to machine access on and pawn intake off, its neighbor keeps both original defaults. The belt delivers 6 synthread and another 6 on the new order. |
| D-MIG-02 | DSU at 767/768 stacks, 57,450 steel, 7 gold, two carriers, 8 jade in transit, a live destination reservation and power off | After power returns, one deposit and one withdrawal. The test may retry the same dropped stack through the game's hauling API. A second carrier delivers gold to the belt input. The fixture hands that stack to the belt. Every tick checks physical stock, hands, inventory and belt contents. Three new gold on the later shipment bring the output to 10. |
| D-MIG-03 | S.A.L. partway through the first of two tailoring bills, paid cloth, unfinished apparel, 11 uranium on a conveyor blocked by 5 silver | Same bill and progress, 40 cloth converted to two cloth tuques, one uranium delivery after clearing the exit, fuel consumption and a third tuque from 20 more cloth after restart. The fixture moves finished items away from the machine's output cell. |
| D-MIG-04 | Two huskies, assigned areas, growing zone, cultivator and a drone flying to a reserved oak | The same worker completes the cut and returns. The station has its full complement and no orphaned drones. One new order produces exactly one more cut and return. |
| combined | All four fixtures on the same powered map | All four sets of checks apply together. |

The original fixtures use game APIs to set up work. They do not measure autonomous job selection. The game runs the jobs, pathfinding, reservations, machinery and drones. The default deadlines are 1,500 ticks for the base and warehouse, 4,800 for the farm and 7,000 for production and the combined colony.

The farm scopes the game's random stream to the drone's plant work interval using seed `3005041 + elapsed ticks`. This keeps unrelated draws from changing stochastic rounding in the vanilla harvest. The tree and the stump appended to the same job each yield wood. The observer records both yields, the worker multiplier, wood count and timing. A difference of even one log fails the checkpoint comparison.

The open belt output can prompt a later pickup. Use `--gold-stockpile` with `--case combined` or `--case D-MIG-02` to investigate it on the same original. After the first tick, both branches designate the gold destination as a Critical stockpile. This variant checks persistence of the zone and leaves the original open-output result intact.

Replaying an original checks the archived observer against its producing run. All new observations, including the Revived control, use the current observer. Use the ID of the original creation run for subsequent replays.

The additional `--case D-MIG-03-stone` exercises two stonecutting bills. Revived 3.0.0 can serialize a reference to a temporary steel object that is absent from the save. The runner retains the source warning, continues both loads where possible, and reports a failed original or control even if production finishes. This is a separate diagnostic from the Granite Any timing regression.

## Reading the report

Open `artifacts/machine-tests/<run-id>/summary.md` and `result.json`. The latter includes each input and output digest, snapshots, events and differences. Within a case, inspect `<stage>/observed.json`, `game.stdout.txt`, `game.stderr.txt` and `Saves/`. The old and new package manifests and runtime hashes are in the run directory. Exact equality applies to the recorded checkpoints. Differences in movement or scheduling between them can be inspected in the event traces. A failed or incomplete control blocks a passing migration verdict. Exit codes are 0 for pass, 1 for a failed check and 2 for a setup, process or evidence error.

This suite checks synthetic 1.7 colonies on the selected runtime. It does not establish compatibility with RimWorld 1.6 saves, third-party add-ons, every recipe or private player colonies.
