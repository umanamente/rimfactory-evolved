# How belts work

Belts move whole stacks from cell to cell. They connect storage, machines and other belts without hauling.

## Build a line

Choose a belt and hold the left mouse button. Drag along the route. Go back over the route to shorten it. Press Esc to cancel the line or Ctrl+Z to undo a placed one.

The arrow shows the direction of travel. A belt can lead into the side or back of another belt. Two belts facing each other cannot exchange items.

### Walls and obstacles

Keep dragging when a wall or a machine is in the way:

- Inside a wall the line uses [wall belts](PRF_Conveyor_Wall_I.md).
- Machines and other buildings are passed in a tunnel. The last free cell in front becomes the [entrance](PRF_Conveyor_Connector_To_UG.md) and the first free cell behind becomes the [exit](PRF_Conveyor_Connector_To_Floor.md).
- If you stop on another belt, the line joins it. If you drag across it, the line goes under it.

The tunnel is built only if you reach a free cell behind the obstacle. If you release the button earlier, the line ends in front of it.

Natural rock has to be mined first. The line ends in front of it.

A tunnel does not carry electricity. Connect the line behind it to the grid.

### Power

Surface belts carry electricity along the line. A conduit is needed only to connect the first section to the grid.

## The end of a line

The last belt puts items into the cell in front of it. That cell may contain storage, a machine or an empty floor. If the receiver cannot accept a stack, the line waits. It continues on its own when space becomes free.

Turn on **Holding belt** when a transfer arm or machine should take the item. The last section then keeps the stack instead of dropping it.

## Collect items on a belt

A belt can hold its stack until more items join it. Select one belt of the line and open **Batch**.

| Mode | What it does |
|---|---|
| **Pass through** | Every stack moves on at once |
| **Collect an amount** | Sends the stack when it has at least the chosen number of items |
| **Fill a stack** | Sends the stack when it is full |

While the belt collects, it shows the progress below the stack, for example 12 / 20. Zoom in to see it. The rest of the line waits behind it.

An incomplete stack leaves early in two cases:

- **Send anyway** is on and no new item arrived for the chosen time. This is on by default with 10 seconds.
- A different item is waiting behind the belt. Different items cannot share a stack.

If the item has smaller stacks than the chosen number, a full stack is enough. One collecting belt per line does the job. Turntables and tunnels cannot collect.

## Choose a belt

| Belt | Use |
|---|---|
| [Conveyor belt](PRF_Conveyor_Simple_I.md) | First production lines |
| [Fast conveyor belt](PRF_Conveyor_Simple_II.md) | Lines joined from several machines |
| [Express conveyor belt](PRF_Conveyor_Simple_III.md) | Main lines of a large factory |
| [Wall belt](PRF_Conveyor_Wall_I.md) | Freezers, prisons and narrow bases |
| [Underground belt](PRF_Conveyor_UG_I.md) | Crossings and long routes under buildings |

Belts of different speeds connect to each other. The slowest section limits the complete line. [Turntables](#join-and-sort) and [wall belts](PRF_Conveyor_Wall_I.md) take the speed of the fastest belt at their side, so they never slow an express line down.

A stack gets smaller as it falls from a belt or a turntable into a crate. A stack that a machine takes from a belt slides into the machine.

## Tunnels

Dragging a surface belt across an obstacle plans a tunnel for you. To choose the ends yourself, place an [entrance](PRF_Conveyor_Connector_To_UG.md) where a surface belt goes down and an [exit](PRF_Conveyor_Connector_To_Floor.md) where it returns. **Connect tunnel** plans the sections between them. The underground overlay in the lower right corner shows all tunnels.

## Join and sort

A turntable joins incoming belts and chooses an output for each stack. Each output has a priority and an item filter. Outputs with equal priority take turns.

| Turntable | Connects |
|---|---|
| [Conveyor turntable](PRF_Conveyor_Splitter_I.md) | Surface belts |
| [Wall turntable](PRF_Conveyor_Splitter_Wall.md) | Belts at and inside walls |
| [Underground turntable](PRF_Conveyor_Splitter_UG.md) | Underground belts |

Try the [mixed-flow sorting tutorial](../../../Tutorials/MixedFlowSorting.md).
