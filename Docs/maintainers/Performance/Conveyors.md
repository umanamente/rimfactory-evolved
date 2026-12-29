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

Results of 21 December 2026, at development commit `4d48c79`, in microseconds. Each cell shows the median, 95th and 99th percentile of 1,800 frames.

| Visible belts | State | Tick | Whole frame, including the tick |
|---|---|---|---|
| 0 | Empty map | 24 / 66 / 164 | 215 / 311 / 593 |
| 100 | Moving | 36 / 94 / 136 | 265 / 348 / 474 |
| 100 | Blocked | 37 / 96 / 142 | 295 / 382 / 544 |
| 100 | No power | 75 / 116 / 164 | 331 / 414 / 565 |
| 1,000 | Moving | 93 / 299 / 388 | 460 / 727 / 887 |
| 1,000 | Blocked | 91 / 184 / 252 | 464 / 600 / 800 |
| 1,000 | No power | 254 / 406 / 478 | 757 / 959 / 1184 |
| 5,000 | Moving | 312 / 1538 / 2028 | 1233 / 2612 / 3570 |
| 5,000 | Blocked | 300 / 645 / 789 | 1284 / 1832 / 2786 |
| 5,000 | No power | 1150 / 1986 / 2178 | 2965 / 3934 / 4443 |

**Conditions.** RimWorld 1.7.5041, Core and Harmony only, Intel Core Ultra 9 275HX, GeForce RTX 5090 Laptop with driver 32.0.16.1047, Windows 11 build 26300 on mains power, 1920×1080, no vertical synchronization or frame limit. Moving and blocked belts use the game's unlimited power option.

**Equal work.** In each pass the stacks moved 561, 5,610 and 28,050 cells on moving belts and none in the other states. No stack was lost. The run fails if these counts differ.

**What the numbers say.** On this computer 5,000 moving belts add about 0.3 ms to a tick and 1 ms to a frame at the median. A blocked line costs about the same as a moving one. A line without power costs more. In every tick the game asked each belt whether it is switched on and works. The rest of the extra frame time goes mainly to the power icon above each belt. The mod now [shortens this search](../../../Core/Runtime/Harmony/Patch_PowerNet_PowerNetTick.cs) without changing which machines restart. The table was measured before that change.

**What they do not say.** There is no comparison with Revived or with simpler drawing. GPU time is missing, because this scenario has no timer for it. A colony also spends time on colonists, paths and storage, so these figures do not predict its frame rate. In a blocked loop a wall takes the place of one belt.

The run writes every frame to `belts.csv` beside its `summary.md`.
