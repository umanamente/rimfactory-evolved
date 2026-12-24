# How transfer arms work

A transfer arm takes an item from one cell and places it on another. Use it to connect belts, storage, ports and machines.

## Set up an arm

1. Place the arm between the pickup and drop-off cells.
2. Open **Route**. Right-click the input cell and left-click the output cell. **Swap ends** reverses the direction.
3. Choose allowed items on the **Storage** tab.
4. Open **Extraction** and turn on **Operation**. A new arm is off until you do this.

## Choose the amount

**One item** suits machines that need a small supply. **Whole stack** suits warehouses and belts.

The **Overclock** tab increases speed in exchange for power.

## Which arm to use

| Arm | Use |
|---|---|
| [Mk.I](PRF_SimplePuller_I.md) | The first straight connection |
| [Mk.II](PRF_SimplePuller_II.md) | Straight connections in a later factory |
| [Angled Mk.II](PRF_SimplePuller_II_Side.md) | Corners |
| [Wall Mk.II](PRF_SimplePuller_II_Wall.md) | Transfer through an insulated wall |
| [Growzone puller](PRF_GrowzonePuller_I.md) | Harvest lying in a field |

## When an arm stops

An arm keeps a picked item until the output accepts it. Free the output cell or correct the receiver's filter. The arm then continues on its own.

It leaves items alone when they are reserved by a colonist. Forbidden items are controlled by a separate setting.
