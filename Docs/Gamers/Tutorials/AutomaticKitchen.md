# Automatic kitchen

Cook simple meals from cold storage and return them to a freezer.

## You need

- A [industrial cooker](../Devices/Food/PRF_SelfCookerI.md)
- Two [wall transfer arms](../Devices/Logistics/TransferArms/PRF_SimplePuller_II_Wall.md)
- A freezer beside the kitchen
- Raw food

## Build it

1. Place the cooker next to the freezer wall.
2. Place a wall arm that takes raw food from the freezer and puts it in the white input area.
3. Allow only raw plants and meat in its filter. Open **Arm settings** and choose **Keep stocked**, so that food does not pile up in the kitchen.
4. Add a bill for simple meals. Choose **Do until you have X** and set two meals for each colonist.
5. Choose an output cell for the cooker.
6. Place a second wall arm that takes meals from this cell and puts them in the freezer.
7. Turn on both arms.

## Check the result

The number of meals rises to the target and stays there. The kitchen should not contain more than a small amount of raw food.

## If something goes wrong

| Problem | Solution |
|---|---|
| Raw food spoils in the kitchen | Set a smaller number in **Keep stocked** or cool the room |
| Meals return to the kitchen | Exclude meals from the first arm |
| The cooker waits | The bill may need both meat and plants. Check which food the first arm brings |

## Next

Copy the [kitchen layout](../Blueprints/Kitchen.md) or replace the arms with ports.
