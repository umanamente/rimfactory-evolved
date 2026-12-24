# Modding rules

## Add a building

Work through every row. A building that compiles and appears on the map can still be incomplete.

| Part | Check |
|---|---|
| Module | `Module.xml` with the correct ID, dependencies and texture mapping |
| ThingDef | New stable `defName`, parent, size, cost, stats, components, power and minified form |
| Research | Existing or new `ResearchProjectDef`, with reachable prerequisites |
| Menu | `designationCategory`, `designatorDropdown` and the order inside its group |
| Graphics | World graphic in each rotation, blueprint, construction icon and expanded menu icon |
| Machine groups | The settings that the machine can share, if it has any |
| Text | English label and description with translator notes, then the language catalogs |
| Lite mode | Whether the building should be hidden or changed by `PRF_LiteMode` |
| Tests | Definition, rendering and behavior tests appropriate to the feature |
| Documentation | A [device article](Documentation.md#device-articles) and links from related pages |

Vary levels of the same machine in XML when their behavior is the same. Use the existing base classes and interfaces in `Core/UI/Controls` before writing a new work cycle.

## Change definitions

- Keep Defs in the module that owns the feature. A new feature needs its own XML file. Some older package files combine several sources. When you change the number or order of elements in such a file, update `Build/Package/Compositions.xml`.
- Remember XML inheritance and patches. The value in one file may not be the value that the game loads.
- Put content for another mod or DLC in `Compatibility/` with a condition. The base game with Harmony must load without errors.
- Do not remove a published `defName`. Existing saves need a replacement or a back-compatibility conversion.

## Move items safely

A colony must never gain or lose resources because a transfer was interrupted.

1. Select a candidate that is allowed, spawned, on the correct map and not reserved. Use `StockReservations`.
2. Validate everything again immediately before taking it, especially after a deferred search.
3. Split the exact amount. Keep the piece in exactly one holder, such as a `ThingOwner`, machine product list or map cell.
4. Place it or merge it. Handle a partial merge, in which the source keeps the remainder.
5. If placement fails, keep the item and retry. Use `PRFMapComponent` when the building can no longer hold it.
6. Notify a waiting sender after space becomes available.

Then consider the interruptions. Power loss, a full output, a changed filter, a removed building, a cancelled job, a save during transfer and a load must all preserve the quantity. Items that are not spawned are saved with `LookMode.Deep` by their holder. Spawned items are saved by the map and must be stored as references.

Do not move a stack that a colonist has reserved or is handling.

## Settings and saved data

- Give every new `Scribe` value a default that preserves the behavior of an old save.
- Keep old keys. If the meaning changes, use a new key and convert the old value after loading.
- Decide whether the setting belongs to one machine, a machine group or the whole mod. Machine settings should support copying and groups when that makes sense.
- Update the interface, tooltip, translations and [settings guide](../Gamers/ModSettings.md).
- Mention a restart if the change takes effect only at startup.

## Harmony

- Patch the narrowest method. Prefer a postfix or a small prefix to replacing an entire method.
- Do not return `false` from a prefix without considering other mods that patch the same method.
- A transpiler needs a test or a clear failure when its target instructions are missing.
- Five construction patches depend on registration order. See `RegisterPatches` in `ProjectRimFactory_ModComponent.cs`.
- Use `ConditionalPatchHelper` for costly patches that are needed only while certain buildings exist.
- Integrations resolve foreign types by reflection. A missing or changed mod must leave the feature disabled with one useful message.
