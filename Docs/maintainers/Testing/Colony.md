# Demonstration colony

One command builds a working base in a private copy of the game and takes its pictures. The pictures in the README come from it.

```powershell
dotnet run --project Tests/Runner -c Release -- --colony
```

It needs Windows, RimWorld 1.7 and Harmony. The game opens a window of 1920×1080 pixels. The run uses only Core, Harmony and RimFactory Evolved in a new profile, so your saves and mod list stay untouched.

## What the colony contains

The map, light, weather, colonists and starting stock are the same in every run. The [scenario](../../../Tests/Scenarios/Colony/ColonyScene.cs) places equipment and raw materials once. After that the game does the work. Before the pictures the scenario ripens part of the crops, so the drones are busy.

| Area | Work |
|---|---|
| Sorting line | A S.A.L. machine cuts blocks. A turntable separates blocks, wood and steel |
| Storage | An express belt fills a digital storage unit |
| Yard | A furnace melts slag from a drill. A tunnel brings steel to an assembler. A wagon keeps a stack of steel beside planned walls. A second wagon carries wood away |
| Workshops | A cooker and a S.A.L. tailor take ingredients from ports |
| Fields | Three stations send drones to harvest and sow |
| Laboratory | A colonist studies at the research terminal |

## Checks before the first picture

The run fails if a consumer has no power or if an area has produced nothing. The report lists the counts. This shows that the pictured machines work. It is not a balance or performance test.

## Shots

[Colony.json](../../../Tests/Projects/Integration/Colony.json) lists the cameras. X and Z are cells from the map center, and Zoom is half of the visible height in cells. A shot with `Frames` becomes a sequence with `Step` game ticks between frames. `Action` supplies an area or gives an order just before its first frame:

| Action | Effect |
|---|---|
| `harvest` | Ripens part of the crops |
| `sort` | Empties the crates and puts steel, blocks and wood on the sorting line |
| `store` | Puts goods on the belt to the storage unit and clears the belt after its port |
| `drive` | Sends the wagon with wood away |
| `speeds` | Builds one belt of each speed side by side. It changes the scene, so keep this shot last |

A shot with `Select` shows the interface for that device. All other shots hide zones, names and captions.

Add `--shot NAME` to take only some of them. Results are written to `artifacts/machine-tests/<run>/colony/`, together with the save `Saves/colony.rws`. Keep saves and raw frames out of Git.
