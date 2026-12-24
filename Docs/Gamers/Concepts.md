# Basic concepts

A factory moves items through four steps. Storage supplies ingredients, transport brings them to a machine, the machine completes a bill, and transport takes the result away.

## Input and output cells

Many devices mark cells when you select them.

| Color | Meaning |
|---|---|
| White | Items are taken from here |
| Yellow | Items are placed here |
| Blue | A recipe database can stand here |

A machine sees ingredients on the floor, on shelves, on belts and in ports when they lie in its input area. It cannot see the rest of a warehouse without a port.

## Stacks

Storage and belts count stacks. Seventy-five steel is one stack, and one rifle is also one stack. Storing many single items fills a warehouse faster than storing materials.

## Filters and priority

A filter decides what may enter. Priority decides where an item goes first. Give small supplies near machines a higher priority than the main warehouse.

Outputs of a [turntable](Devices/Logistics/Conveyors/PRF_Conveyor_Splitter_I.md) use the same idea. A high priority output is tried first.

## Reservations

RimWorld lets only one worker use a stack at a time. A colonist who is about to collect steel reserves it. Transfer arms and machines wait or take another stack.

## Bills

A machine makes the first bill it can complete. **Do until you have X** stops at a target. Items on belts count toward it, unless the bill counts a single storage area. **Do forever** can use all ingredients of a colony, so use it with care.

## Power

Most devices need electricity. Items in transport and storage remain safe when the power fails. Digital storage uses more power as it fills. **Overclock** makes a device faster or extends its range for more power.

## A blocked output

When the output is full, a machine keeps the finished product and waits. A belt and a transfer arm do the same. This is normal. It means the next part of the factory is full or too slow.
