# Mixed-flow sorting

Send several kinds of items along one belt and separate them at the end.

## You need

- A [conveyor turntable](../Devices/Logistics/Conveyors/PRF_Conveyor_Splitter_I.md)
- Belts leading to three stockpiles
- A belt with mixed items

## Build it

1. Place the turntable at the end of the mixed belt.
2. Lead a belt from each of the other three sides to a stockpile.
3. Select the turntable and open **Route**. Open all three outputs.
4. Allow only food on the left output and set a high priority.
5. Allow only metals on the right output and set a high priority.
6. Allow all items on the front output and set a low priority.

## Check the result

Put a meal, some steel and a shirt on the belt. The meal turns left, the steel turns right and the shirt goes straight ahead.

## If something goes wrong

| Problem | Solution |
|---|---|
| Everything goes straight ahead | Its priority is too high. Set it to low |
| The complete line stops | One stockpile is full and nothing else accepts the item. Leave the low priority output open for all items |
| Food appears in the front stockpile | The food stockpile was full. The turntable used the next allowed output |

## Next

Copy a complete [sorting layout](../Blueprints/Sorting.md).
