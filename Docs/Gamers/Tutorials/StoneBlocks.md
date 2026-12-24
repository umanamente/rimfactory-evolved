# Stone blocks without a colonist

Let a machine operate the stonecutter's table and keep a set amount of blocks in stock.

## You need

- A stonecutter's table
- A [S.A.L. assembler Mk.I](../Devices/Production/SAL/PRF_AutoCrafterSimple.md)
- A [transfer arm Mk.I](../Devices/Logistics/TransferArms/PRF_SimplePuller_I.md) and a few belts

## Build it

1. Place the S.A.L. machine on the interaction cell of the table. Its arrow must face the table.
2. Create a stockpile for stone chunks in the white input area and give it a high priority.
3. Add the block bill to the **table**. Choose **Do until you have X** and set 300.
4. Choose the output cell of the machine with **Output**.
5. Lead the blocks to storage with an arm and a belt.

## Check the result

The machine takes one chunk after another. It stops when the colony has 300 blocks and starts again after you use some.

## If something goes wrong

| Problem | Solution |
|---|---|
| The machine finds no workbench | Move it to the interaction cell and turn the arrow toward the table |
| Haulers cannot keep up with chunks | Move the chunk stockpile closer to a mine |
| The bill never stops | Check that the finished blocks reach a stockpile, because the counter needs to see them |

## Next

The [industrial automatic mason](../Devices/Industry/PRF_StoneWorks.md) does the same work in one building. Compare its cost and research before you expand the line.
