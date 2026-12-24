# How storage works

RimFactory stores many stacks in little space. Colonists, transfer arms and belts can use the same storage.

## Choose storage

| Device | Use |
|---|---|
| [Small wooden crate](Crates/PRF_WoodCrate_I.md) | First compact storage |
| [Steel crate](Crates/PRF_SteelCrate_II.md) | A large local supply without power |
| [Digital storage unit](PRF_DigitalStorageUnit_I.md) | The main warehouse |
| [Refrigerated unit](PRFCoolDSU.md) | Food, with a supported fridge mod |
| [Archival unit](PRF_ColdStorageUnit_I.md) | A huge stock used through ports |
| [Item chute](PRF_ItemSlide.md) | Loading a belt by hand |

Capacity counts stacks. A stack of 75 steel uses the same space as one pistol.

## Set priority and filters

The **Storage** tab works like the settings of a stockpile. Give the main warehouse a normal priority. Give a small supply beside a machine a higher priority and a narrow filter.

The **Items** tab shows the contents. You can search, sort by category and pin important materials.

## Digital storage and ports

Digital storage needs power to accept and hand out items. Consumption grows with each stored stack. Items remain safe during an outage.

Ports exchange items with a linked unit anywhere on the same map.

| Port | Use |
|---|---|
| [I/O port](Ports/PRF_IOPort_I.md) | Store items, or keep one kind ready |
| [Advanced I/O port](Ports/PRF_IOPort_II.md) | Supply colonists and machines with many kinds |
| [I/O pusher](Ports/PRF_IOPPusher_I.md) | Send items to a belt or machine |
| [Fridge I/O port](Ports/PRF_IOPort_IFridge.md) | Keep food cold on the port |

Set a minimum and maximum when a port should keep only a small amount.

## Before you deconstruct storage

A digital, archival or refrigerated unit waits with its deconstruction until it is empty. The same applies when you pack it or move it to another place. The unit takes no new items during this time. A yellow pause sign appears above it, and an alert shows how many stacks are left.

Point at the sign to open a card. Click the sign to keep the card open. The game does not pause.

| Choice | Result |
|---|---|
| Wait until empty | Nothing happens to the items. Ports, belts and machines can carry them away |
| Unload around it | The items go to free cells nearby, one stack in each. Point at the button to see the area on the map. Green cells lie under a roof. Items on yellow cells may deteriorate |
| Destroy contents | Everything inside is lost. The card asks once more |
| Cancel deconstruction | The unit works as before |

Unloading leaves out stockpiles, growing zones, doors, water, belts, planned buildings and the cells that machines use. When there is no room, the rest stays inside and the unit tries again later. You can stop at any time.

Turn on **Unload storage units before deconstruction** in the [mod settings](../../ModSettings.md) to start unloading with every order.

If a unit is destroyed or removed in another way, its contents also come out little by little.

Try the [digital storage tutorial](../../Tutorials/DigitalStorage.md).
