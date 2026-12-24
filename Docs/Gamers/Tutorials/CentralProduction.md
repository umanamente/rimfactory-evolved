# Central production

Supply several assemblers from one digital storage unit and return their products to it.

## You need

- A filled [digital storage unit](../Devices/Storage/PRF_DigitalStorageUnit_I.md)
- Two [assemblers](../Devices/Production/Assemblers/PRF_TypeOneAssembler_I.md)
- A [portable recipe database](../Devices/Production/PRF_RecipeDatabase.md)
- One [advanced I/O port](../Devices/Storage/Ports/PRF_IOPort_II.md) for each assembler
- One [I/O port](../Devices/Storage/Ports/PRF_IOPort_I.md) for each output

## Build it

1. Place the database near a workbench and learn the recipes.
2. Move the database into the blue area of both assemblers.
3. Place an advanced port in each white input area and link it to storage.
4. Turn on **Supply machines** on these ports.
5. Choose an output cell for each assembler and place an ordinary port there.
6. Link these ports to storage and choose **To storage**.
7. Add bills with **Do until you have X**.

## Check the result

Order a component. Its ingredients leave storage, and the finished component returns there. The assembler area remains free of loose items.

## If something goes wrong

| Problem | Solution |
|---|---|
| Not enough ingredients | Check the amount in storage and the filter of the advanced port |
| The recipe is missing | The database must be powered and inside the blue area |
| The output is blocked | Check the direction and link of the output port |

## Next

Add the assemblers to one **Bill group** when they should share orders.
