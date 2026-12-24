# Kitchen layout

The freezer lies west of the wall. Raw food enters the kitchen, and finished meals return.

```text
F F F W . . . .
F F F 1 i K K .
F F F W . K K .
F F F 2 o . . .
F F F W . . . .
```

| Symbol | Object |
|---|---|
| `F` | Freezer storage |
| `W` | Wall |
| `1` | [wall transfer arm Mk.II](../Devices/Logistics/TransferArms/PRF_SimplePuller_II_Wall.md) from the freezer to the kitchen |
| `2` | [wall transfer arm Mk.II](../Devices/Logistics/TransferArms/PRF_SimplePuller_II_Wall.md) from the kitchen to the freezer |
| `i` | Cell in the input area of the cooker |
| `o` | Output cell of the cooker |
| `K` | [industrial cooker](../Devices/Food/PRF_SelfCookerI.md) |

## Settings

- Arm 1 allows raw meat and plants. It excludes meals.
- Arm 2 allows only meals.
- The cooker has a meal bill with a target amount.

The cooker can be larger than its symbol. Place it so that `i` is a white cell, then choose `o` with **Output**.

The [kitchen tutorial](../Tutorials/AutomaticKitchen.md) explains each step.
