# The first delivery after switching from Revived

<!-- summary: Two ports in an old colony needed defaults for settings that Revived never saved. We checked their links and followed two shipments on a belt through a restart. -->

A port that has supplied the same workshop for a year already contains several decisions. Someone chose its store, set the filters on the arms beside it and arranged for materials to travel down a belt. We wanted to open that colony in Evolved and let the order already on the bench finish.

Our first decision about compatibility came while choosing a name for the mod. We considered RimFactory Enhanced and settled on **RimFactory Evolved**. The name in the mod list could change freely. The identifier beside it had to let RimWorld distinguish a local copy of Evolved from a Workshop installation of Revived. We chose `umanamente.rimfactoryevolved`. Revived kept `spdskatr.projectrimfactory`.

We then followed a digital storage unit from the construction menu into a saved colony. The player sees “digital storage unit”. The game looks up `PRF_DigitalStorageUnit_I`. That entry tells it which class to create, and the class reads the settings recorded for this particular building.

![The digital storage unit in the Evolved construction menu](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/store-Digital.png?raw=true)
![The Courier in the Evolved construction menu](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/wg-courier-button.png?raw=true)

*The digital store came from Revived. The Courier was added in Evolved. Both are shown with their current construction icons.*

Take the switch that lets colonists use the store. It is saved under `pawnAccess`. If that value is absent, the building assumes access is allowed. Suppose a player has turned it off and we give the setting a new name. The old value is still in the save. The new code asks for a different value, gets the default and lets colonists take goods from a store the player had set aside for machines.

We kept the definition name, the full name of the class and the saved key. We could still redraw the storage unit and give it a separate icon for the menu. In both versions the building looks for its main graphic at `Storage/CargoPlatform`. Evolved supplies a new drawing at that address.

<details>
<summary>Which names changed, including the name used by other mods</summary>

| Name | Revived 3.0.0 | Evolved |
| --- | --- | --- |
| Mod list | Project RimFactory Revived | RimFactory Evolved |
| Package ID | spdskatr.projectrimfactory | umanamente.rimfactoryevolved |
| Building definition | PRF_DigitalStorageUnit_I | PRF_DigitalStorageUnit_I |
| Class in XML | ProjectRimFactory.Storage.Building_MassStorageUnitPowered | ProjectRimFactory.Storage.Building_MassStorageUnitPowered |
| Saved switch | pawnAccess | pawnAccess |
| Map graphic | Storage/CargoPlatform | Storage/CargoPlatform |
| Harmony owner | com.spdskatr.projectrimfactory | com.spdskatr.projectrimfactory |

*Names taken from the two versions of the digital storage unit, the mod descriptions and the code that installs patches.*

There was one more name to check. Harmony lets several mods change the same game method. A mod can ask to have its change applied before or after another one by naming the owner of that patch. Revived registered its patches as `com.spdskatr.projectrimfactory`. We kept that string too. It has a different job from the package ID even though the two look much alike.

The Courier had no earlier building to find in a save. Its definition could start with our own prefix, so it became `RFE_WagonCourier`. That is why a single list of buildings in Evolved contains names beginning with both `PRF_` and `RFE_`.

</details>

The port attached to that store posed a different question. Evolved lets machines take ingredients directly through an advanced port. An older save has no entry for that switch. Turning it on everywhere would give an assembler a new source of ingredients in a workshop whose owner had already decided where the materials should come from.

We kept the saved links. When the new fields were absent we left direct machine access off and intake by colonists on. The distinction between an absent field and a saved choice became important the second time we opened the colony.

![An advanced port and its storage link in Evolved](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/screenshots/interfaces/storage/link-storage.png?raw=true)

*An advanced port and its storage link in Evolved. The identity of the store matters as much as the position of the port.*

For the starting file we went back to Project RimFactory Revived 3.0.0. Deleting fields from an Evolved save by hand would require us to know everything the older game left out. We checked the 776 runtime files of the old installation and let Revived write its own colony.

A small observer recorded the state of the test colony. Before saving, we removed its own map component. Its package still appeared in the save header. We checked the tick, the file digest and the absence of the new port fields, then started two fresh game processes with copies of the same file.

One copy went back into Revived. It told us what the old version itself restored on loading, what changed on the first tick and how the order finished. We loaded the other copy in Evolved and checked the same things at the same points. We also repeated the Revived run independently from the untouched backup.

<!-- decision-widget: ports -->

| Stage | Port A | Port B |
| --- | --- | --- |
| Load the old colony | Machines off, colonists on | Machines off, colonists on |
| Edit the first port | Machines on, colonists off | Machines off, colonists on |
| Restart in Evolved | Machines on, colonists off | Machines off, colonists on |

<!-- /decision-widget -->

The two advanced ports both pointed to the same store. We checked the identity of the building at the other end of each link. The two nearby arms had deliberately different settings. One took silver a single item at a time. The other was set to gold. We checked those choices along with the shelf group and the research the colony had already completed.

We changed only the first port, saved again in Evolved and restarted. If we had applied the migration defaults on every load, both ports would have returned to the same settings. The two different sets of switches gave us a direct check on the second load.

A separate belt in the same workshop let us follow a shipment. Six units of synthread went onto the belt. After the restart we gave it another six. We counted the material in the receiving cell each time. Six on the first check and twelve on the second meant the belt could finish the original delivery and accept fresh work.

<details>
<summary>What else was in the starting colony</summary>

The tailoring case starts with a S.A.L. partway through a bill. Some cloth has already gone into an unfinished item. The two original orders must account for 40 cloth and produce two tuques. Meanwhile five silver block the delivery of eleven uranium on a conveyor. Clearing the exit should release that load once. After restarting we supply another 20 cloth and expect a third tuque.

The farm case begins with a drone already flying towards a reserved oak. We look for the same worker to cut the tree and return. A correct total of wood could conceal an abandoned drone or a replacement worker.

We run the four workloads separately and together. The comparison allows the documented defaults for missing advanced port settings. We keep fresh global preferences separate from the state inherited from the colony.

</details>

The backup also gave us a way back to the original workshop. Restoring the [list of active mods](two-factories-enabled.md) tells RimWorld which code to start. The untouched colony file supplies the machines and orders as Revived last knew them.
