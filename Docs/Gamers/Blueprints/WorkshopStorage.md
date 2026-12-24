# Storage for several workshops

One storage unit supplies several rooms. Ports replace the way to the warehouse.

```text
Room 1       Room 2       Warehouse
B B B        B B B        S S S
. p .        . p .        S S S
. . .        . . .        S S S
```

| Symbol | Object |
|---|---|
| `B` | Workbench |
| `p` | [advanced I/O port](../Devices/Storage/Ports/PRF_IOPort_II.md) |
| `S` | [digital storage unit](../Devices/Storage/PRF_DigitalStorageUnit_I.md) |

## Settings

1. Link every port to the storage unit.
2. Turn on **Accept deliveries** if colonists should return finished products here.
3. Turn on **Supply machines** if a machine works at the bench.
4. Place each port where a colonist can reach it without blocking the interaction cell.

All rooms share one stock. A reserve battery keeps the ports working during a short power cut.

The [digital storage tutorial](../Tutorials/DigitalStorage.md) explains how to link a port.
