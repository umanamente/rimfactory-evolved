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

Empty a digital or archival unit first. By default, deconstruction destroys its contents. Turn on **Keep items when deconstructing the DSU** in the [mod settings](../../ModSettings.md) if the contents should remain.

Try the [digital storage tutorial](../../Tutorials/DigitalStorage.md).
