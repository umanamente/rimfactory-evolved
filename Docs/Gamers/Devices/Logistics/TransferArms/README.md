# How transfer arms work

A transfer arm takes an item from one cell and places it on another. Use it to connect belts, storage, ports and machines.

## Set up an arm

1. Place the arm between the pickup and drop-off cells.
2. Open **Route**. Right-click the input cell and left-click the output cell. **Swap ends** reverses the direction.
3. Choose allowed items on the **Storage** tab.
4. Open **Arm settings** and press **On**. A new arm is off until you do this.

## Choose the job

| Job | Use it for |
|---|---|
| **Move everything** | Warehouses and belts. The arm takes whole stacks while the output has room |
| **Keep stocked** | Machines and small stockpiles that need a constant supply. The arm refills the output to the chosen number and stops |
| **Batches** | Loads of a certain size. The arm moves the chosen number at a time |

**Keep stocked** counts each kind of item separately. What it counts depends on the output:

| Output | Counted items |
|---|---|
| Cell on the floor | The items in this cell |
| Stockpile | The whole stockpile. Only this cell if **Use whole stockpile** on the **Settings** tab is off |
| Digital storage or its port | Everything in this storage unit |
| Belt | The stack on the first belt |

Two arms that fill the same place can exceed the number by one load.

**Batches** waits until a stack is large enough. An arm takes a batch from one stack, so ten small stacks are not enough. Turn on **Smaller stacks too** when the arm should not wait. If the item has smaller stacks than the batch, a full stack is enough. To join small stacks first, [collect them on a belt](../Conveyors/README.md#collect-items-on-a-belt).

The line at the bottom of the window shows what the arm does or waits for. When several arms are selected, the settings apply to all of them.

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

It leaves items alone when they are reserved by a colonist. **Take forbidden items** in **Arm settings** controls forbidden items.
