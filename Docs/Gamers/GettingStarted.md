# Your first production line

This line moves stone blocks from a workbench to a stockpile without hauling. It teaches belts, arms and filters with little risk.

## Before you begin

You need electricity, a stonecutter's table and **basic sorting systems** research. That project follows **basic conveyor networks**. See the [research guide](Research.md).

Check the current cost of the [conveyor belt](Devices/Logistics/Conveyors/PRF_Conveyor_Simple_I.md) and [transfer arm Mk.I](Devices/Logistics/TransferArms/PRF_SimplePuller_I.md) in the [device catalog](Devices/README.md).

## Build the line

1. Create a small stockpile beside the stonecutter's table. Allow only stone blocks and set a high priority.
2. Create a second stockpile where the blocks should arrive. Allow only stone blocks there too.
3. Place a transfer arm between the first stockpile and the start of the new line. The white cell must lie on the stockpile.
4. Drag a conveyor from the yellow cell to the second stockpile. The arrow points toward it.
5. Connect the arm and belt to the power grid.

## Turn it on

1. Select the arm and allow only stone blocks on **Storage**.
2. Open **Arm settings** and press **On**.
3. Add a bill for stone blocks to the table.

A colonist cuts the blocks and puts them in the first stockpile. The arm loads them onto the belt, and the belt drops them into the second stockpile.

## If it stops

| What you see | What to do |
|---|---|
| The arm does not move | Switch it on in **Arm settings**, then check power and the filter |
| Blocks stay on the last belt | Free a cell in the second stockpile and check its filter |
| Colonists carry blocks back | Give both stockpiles the same priority |

## Next steps

Replace the colonist with a [S.A.L. assembler Mk.I](Devices/Production/SAL/PRF_AutoCrafterSimple.md) in the [stone block tutorial](Tutorials/StoneBlocks.md). Then learn to [sort several kinds of items](Tutorials/MixedFlowSorting.md).
