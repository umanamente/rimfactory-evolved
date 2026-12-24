# First production line

Connect a furnace to storage so that steel leaves the workshop by itself.

## You need

- A [blast furnace](../Devices/Industry/PRF_FurnaceI.md)
- A [transfer arm Mk.I](../Devices/Logistics/TransferArms/PRF_SimplePuller_I.md)
- Several sections of [conveyor belt](../Devices/Logistics/Conveyors/PRF_Conveyor_Simple_I.md)
- Steel slag and wood

## Build it

1. Create a small stockpile in the white input area of the furnace. Allow only steel slag and set a high priority.
2. Add the slag smelting bill to the furnace.
3. Choose a free yellow output cell with **Output**.
4. Place the arm with its input on that cell and its output on the first belt.
5. Lead the belt to a stockpile that allows steel.
6. Allow steel on the arm and turn on **Operation** in **Extraction**.

## Check the result

Slag disappears from the input area, and steel arrives in the stockpile. No colonist needs to touch the steel.

## If something goes wrong

| Problem | Solution |
|---|---|
| The furnace waits | Bring wood and check that slag lies in the white cells |
| Steel stays at the furnace | Turn on the arm and allow steel |
| The belt is full | Make room in the stockpile |

## Next

Use a machine at a bench in the [stone block tutorial](StoneBlocks.md).
