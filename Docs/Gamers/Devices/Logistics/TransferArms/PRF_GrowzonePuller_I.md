---
id: device/PRF_GrowzonePuller_I
defName: PRF_GrowzonePuller_I
category: Logistics
family: transfer-arm
related: [PRF_SimplePuller_I, PRF_DroneCultivator_I, PRF_OldTypeCultivator_I, PRF_Conveyor_Simple_I]
requires: []
scene: scene/puller
language: en
---
# Growzone puller

## What it does

Collects items lying in a growing zone and moves them to one output cell. Use it after a cultivator that leaves its harvest on the ground.

## How to build

Open the **Industrial** menu and choose the device from its group. It requires **basic sorting systems** research.

The white input cell must touch a growing zone.

See the [device catalog](../../README.md) for size, cost and power. The object can be uninstalled and moved.

## Configuration

The arm is **off** after construction. Select it, open **Arm settings** and press **On**.

| Option | What it does |
|---|---|
| Move everything | Takes whole stacks while the output has room |
| Keep stocked | Refills the output to the chosen number of each item and stops |
| Batches | Moves the chosen number at a time. **Smaller stacks too** lets it take less |
| Take forbidden items | Delivered items become allowed |

[How to choose a job](README.md#choose-the-job) explains the differences.

Choose the pickup and drop-off cells with **Route**. Set the allowed items on the **Storage** tab. The **Overclock** tab trades power for speed.

## Example

Place the puller at the edge of a rice field and choose a belt as the output. It gathers harvested rice from the whole zone. It does not cut plants.

## Operating states

| State | Meaning |
|---|---|
| Off | The arm waits until you switch it on |
| Waiting | No allowed item is available at the input, or the stack is smaller than the batch |
| Stocked | The output holds the chosen number of each item |
| Moving | The arm carries an item |
| Waiting to place | The output is full or refuses the item. The arm keeps holding it |
| No power | Movement stops |

## Common problems

| Symptom | What to check |
|---|---|
| It cannot be placed | Turn it so that the input cell belongs to a growing zone |
| Harvest stays in the field | Allow the crop in the filter and switch the arm on in **Arm settings** |
| Nothing grows or gets cut | The puller only collects items. Use colonists, drones or a cultivator for field work |
| It stops at a limit although little stock is in sight | With **Activate limit** and **No zone**, items in an [archival storage unit](../../Storage/PRF_ColdStorageUnit_I.md) count too. Raise the limit, choose a zone, or turn off **Count archived items** in the [mod settings](../../../ModSettings.md) |

## Related devices

- [Transfer arm Mk.I](PRF_SimplePuller_I.md)
- [Drone cultivator](../../Agriculture/Cultivators/PRF_DroneCultivator_I.md)
- [Nano cultivator](../../Agriculture/Cultivators/PRF_OldTypeCultivator_I.md)
- [Conveyor belt](../Conveyors/PRF_Conveyor_Simple_I.md)
- [How transfer arms work](README.md)

## Technical details

One pickup takes 48 ticks without overclocking. A light field shows which stack is on its way.

The definition is in [Buildings_Logistics.xml](../../../../../Modules/Logistics/Pullers/Data/Defs/ThingDefs_Buildings/Buildings_Logistics.xml). Developers can read about [logistics systems](../../../../maintainers/GameSystems/Logistics.md).
