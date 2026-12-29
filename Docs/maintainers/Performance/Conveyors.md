# Drawing conveyor belts

**Status.** The implementation is described from the current source. The [measurements](#measurements) cover one computer and only this version of the mod.

## For players

A belt sends data to the graphics card when its item or state changes, not on every frame. Long lines that keep running cost less processor time to draw. The simulation still moves each stack, so this does not make the colony's ticks faster.

## Problem

A straightforward belt draws its body and item from the building's draw method. Each visible belt then needs work on the CPU every frame, even though the movement between two updates is a simple function of time.

## Approach

- The belt records the route, start tick and the planned movement up to the next handoff when a stack arrives.
- Records with the same mesh and material share one instanced draw for each map section.
- The vertex shader calculates the position. One global clock is updated once per frame.
- An unchanged batch reuses its buffer and draw command.

The [rendering guide](../Rendering/README.md#belts-and-arms) follows the data through the code.

## Costs

| Cost | How it is limited |
|---|---|
| Extra vertex work on the GPU | Short shaders without texture reads in the vertex stage |
| Several buffer slots for each batch | A byte budget and reuse in `TransitPool` |
| A large batch uploads again after one record changes | Batches are split by map section and material |
| Two implementations of the motion | Shared constants and `TransitTests` |

## What to verify

[TransitTests](../../../Modules/Logistics/Conveyors/Tests/Unit/TransitTests.cs) check the motion functions and clock wrap. [TransitPoolTests](../../../Modules/Logistics/Shared/Tests/Performance/TransitPoolTests.cs) check the budget, reuse delay and capacity. [Conveyor timing](../Testing/Integration.md#conveyor-timing) compares the transfer tick in the game.

## Measurements

```powershell
dotnet run --project Tests/Runner -c Release -- --belts
```

The [scenario](../../../Tests/Scenarios/Performance/BeltField.cs) fills the screen with closed loops of 100 basic belts. A third of the cells start with a full stack of steel. Each frame runs exactly one game tick. Every state is built again and measured three times for 600 frames, in alternating order, after an unrecorded first pass. No video is recorded.

Results of 28 December 2026, at development commit `8429f78`, in microseconds. Each cell shows the median, 95th and 99th percentile of 3,600 frames from two runs.

| Visible belts | State | Tick | Whole frame, including the tick |
|---|---|---|---|
| 0 | Empty map | 22 / 49 / 103 | 176 / 270 / 393 |
| 100 | Moving | 31 / 87 / 134 | 245 / 365 / 521 |
| 100 | Blocked | 33 / 72 / 109 | 251 / 369 / 493 |
| 100 | No power | 34 / 96 / 143 | 280 / 421 / 588 |
| 1,000 | Moving | 91 / 413 / 549 | 465 / 870 / 1122 |
| 1,000 | Blocked | 89 / 211 / 267 | 488 / 683 / 882 |
| 1,000 | No power | 83 / 347 / 533 | 647 / 1007 / 1305 |
| 5,000 | Moving | 374 / 2360 / 3372 | 1503 / 4334 / 6556 |
| 5,000 | Blocked | 373 / 1020 / 1230 | 1659 / 2716 / 3886 |
| 5,000 | No power | 359 / 1574 / 1958 | 2595 / 4345 / 5408 |

**Conditions.** RimWorld 1.7.5041, Core and Harmony only, Intel Core Ultra 9 275HX, GeForce RTX 5090 Laptop with driver 32.0.16.1047, Windows 11 build 26300 on mains power, 1920×1080, no vertical synchronization or frame limit. Moving and blocked belts use the game's unlimited power option.

**Equal work.** In each pass the stacks moved 561, 5,610 and 28,050 cells on moving belts and none in the other states. No stack was lost. The run fails if these counts differ.

**What the numbers say.** On this computer 5,000 moving belts add about 0.35 ms to a tick and 1.3 ms to a frame at the median. A blocked line and a line without power cost about the same in a tick. A frame without power takes about 1.1 ms longer, mainly for the power icon above each belt.

**Belts without power.** The game used to ask every waiting belt in each tick whether it is switched on and works. The mod now [shortens this search](../../../Core/Runtime/Harmony/Patch_PowerNet_PowerNetTick.cs) without changing which machines restart. The build of 21 December, commit `4d48c79`, was measured again on the same day in two runs. With 5,000 belts without power it needed 1774 / 3272 / 4351 µs for a tick and 4816 / 7452 / 10395 µs for a frame. The computer varied between runs: with the older build the medians of moving and blocked belts and of the empty map were 11% to 39% higher than in the table. Smaller differences between the two builds say nothing.

**What they do not say.** There is no comparison with Revived or with simpler drawing. GPU time is missing, because this scenario has no timer for it. A colony also spends time on colonists, paths and storage, so these figures do not predict its frame rate. In a blocked loop a wall takes the place of one belt.

The run writes every frame to `belts.csv` beside its `summary.md`.
