# When two factories are enabled together

<!-- summary: RimWorld chooses which files to load before it can show a warning. We separated that choice from the later decision to edit the mod list and restart. -->

The first version of our warning sent the player to the mod manager. By then we knew which two entries conflicted. We wanted to offer **Disable Revived and restart** in the same window. RimWorld had to make one choice before it could ask the player to make the other.

A dialog needs the language files and a working window system. By the time both are ready, RimWorld can already have read two definitions for the same conveyor.

We had deliberately kept the names of existing buildings so that old colonies could find them. Renaming every building to let the two sets load together would have undone that work. We needed the choice between the factory and its warning to happen while the game was choosing which folders to read.

RimWorld already makes that choice for optional content. We used its load rules twice. The normal rows for the package root and the version directory have the same condition. A separate row points to a small directory called `Conflict`.

| Active alongside Evolved | What RimWorld loads from Evolved |
| --- | --- |
| Neither older factory | ProjectRimFactory.dll and the normal factory folders |
| Revived | RimFactoryEvolved.Conflict.dll and its warning |
| Lite | The same small library, with a warning about Lite |

The warning assembly has enough code to identify the packages and read the profile. It needs no working assembler, drone or storage unit. We kept its translations beside it so it could display the message even when the ordinary language folders were unavailable.

One timing issue remained. Loading the data finishes asynchronously. We wait for that work to finish and queue the dialog behind the interface initialisation. By then the early decision has already kept the duplicate factory out, and the late part can use the language the player chose.

The button was meant for a player switching from the full version of Revived. Recognising Lite gives us enough information to name it in a warning. The checks for switching a Revived profile automatically are more specific.

The simplest example was a list with Revived near the top, an add-on in the middle and Evolved farther down. Moving Evolved up to take the place of Revived would also move it past the add-on. That could change the order in which their definitions took effect. We chose to remove the conflicting entry and leave the order of everything else alone.

Then we had to establish which list the button would edit. RimWorld knows what it loaded at startup. The player may already have made a different selection for the next launch. An external mod manager can also write a new list while our warning is open.

We compare the file with the bytes we read when we opened it. If another program has changed it, we leave the later selection alone. A command-line override can take precedence over the file again on the next launch. In that case editing the file would give the player a restart that might lead straight back to the warning.

Even with an unchanged profile we check the remaining add-ons and their order. A dependency that might work through an [older compatibility rule](add-ons-that-require-revived.md) can still require a manual check.

Before writing the shorter list we make a backup beside `ModsConfig.xml` and read it back. We check the saved list too. The game’s writer can report an error without interrupting the call. Once the new list is on disk a failed restart is recoverable. The player can start the game again manually.

That backup has a limit which becomes clear as soon as we build a Courier in Evolved. The next colony save can contain a vehicle, the steel on its bed and its order to supply a construction site. Revived has no definition for that wagon. Even if an older loader skipped the building, it would still have to account for the steel.

![A Courier can carry supplies from a digital store that has been in the colony since Revived · 1](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/wg-courier-button.png?raw=true)
![A Courier can carry supplies from a digital store that has been in the colony since Revived · 2](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/store-Digital.png?raw=true)

*A Courier can carry supplies from a digital store that has been in the colony since Revived. Only one of these buildings existed in the earlier mod.*

We therefore kept the original colony file untouched during the migration test. We could restore the old list of mods, start Revived and open that original file again. This is why the [switching instructions](https://umanamente.github.io/rfe/help/migration/) ask the player to keep a save from before the first session in Evolved.
