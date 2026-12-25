# Troubleshooting

Select the device that has stopped. Its inspection panel usually names the reason. Then follow the items backward to the first full or empty place.

## Machines

| Problem | What to check |
|---|---|
| Not enough ingredients | Items must lie in the white area and must not be forbidden or reserved |
| Output is blocked | Free the yellow cell or choose another one with **Output** |
| A bill is skipped | Look at its target, skill, materials and position in the list |
| A S.A.L. machine finds no bench | It must stand on the interaction cell and face the bench |
| An assembler has no recipes | A powered [portable recipe database](Devices/Production/PRF_RecipeDatabase.md) must stand in the blue area |

## Transport

| Problem | What to check |
|---|---|
| A new transfer arm is idle | Open **Arm settings** and press **On** |
| An arm holds an item | Its output is full or does not allow the item |
| An arm leaves items at its input | Read the status line in **Arm settings**. The filter may be empty, or the arm waits for a larger stack or has enough at the output |
| A belt has stopped | Check power, direction and the last cell. A label such as 12 / 20 means that the belt [collects items](Devices/Logistics/Conveyors/README.md#collect-items-on-a-belt) |
| Items leave through the wrong side | Compare priorities and filters of the [turntable](Devices/Logistics/Conveyors/PRF_Conveyor_Splitter_I.md) |
| A tunnel is disconnected | Use **Connect tunnel** and look for gaps in the underground overlay |

## Power and storage

| Problem | What to check |
|---|---|
| A storage unit accepts nothing | Check power, filter, priority and the stack limit |
| A port is offline | Its unit was removed, lost power, is packed or is on another map. The port says when the unit is too far away |
| Nobody deconstructs a storage unit | It still holds items. [Choose what to do with them](Devices/Storage/README.md#before-you-deconstruct-storage) |
| Power use rises over time | Digital storage uses power for each stack |

## Drones and wagons

| Problem | What to check |
|---|---|
| Drones stay in the station | Check allowed jobs, area, modules and **Recall** |
| Field drones do not sow | Check season, light and the required skill |
| A wagon stays parked | Check chemfuel, reserved cargo and free parking space |

## Red errors

1. Restart the game and try again with a copy of the save.
2. Repeat the problem with only Harmony and RimFactory Evolved.
3. Add other mods in small groups until it returns.
4. Save the log and write down the first error, the mod list and the steps.

Do not save over a colony that has lost items. Keep the earlier save for comparison.
