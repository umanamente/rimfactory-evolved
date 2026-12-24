# Sorting layout

One mixed belt enters from the south. A [conveyor turntable](../Devices/Logistics/Conveyors/PRF_Conveyor_Splitter_I.md) sends items in three directions.

```text
. . . C . . .
. . . ^ . . .
A < < T > > B
. . . ^ . . .
. . . ^ . . .
```

| Symbol | Object |
|---|---|
| `^`, `<`, `>` | [Conveyor belt](../Devices/Logistics/Conveyors/PRF_Conveyor_Simple_I.md) and its direction |
| `T` | Turntable |
| `A`, `B`, `C` | Stockpiles or crates |

## Settings

| Output | Priority | Items |
|---|---|---|
| Left, to A | High | Food |
| Right, to B | High | Metals |
| Front, to C | Low | Everything |

Add more turntables on the front line to separate more groups. Keep the last output open for all items.

The [sorting tutorial](../Tutorials/MixedFlowSorting.md) explains each step.
