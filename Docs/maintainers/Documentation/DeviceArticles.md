# Device articles

Every object that a player can place from the construction menu has its own article in `Docs/Gamers/Devices`. Levels and variants have separate files, because players search for the exact name. Behavior shared by a family belongs in a `README.md` in the family's directory.

## Address

```text
Docs/Gamers/Devices/<Category>/<Family>/<defName>.md
```

The file name is the exact `defName`. The family directory is optional. Categories are Logistics, Storage, Production, Industry, Mining, Agriculture, AnimalHandling, Food, Drones, Power, Infrastructure, Research, Archotech and Decorations. Choose the place where a player would look, which may differ from the source module or menu.

The stable ID is `device/<defName>`. Links from a website should use the ID, so an article can move between directories.

## Metadata

The file starts with one `key: value` pair per line between two `---` lines. All fields are required.

| Field | Value |
|---|---|
| `id` | `device/` and the `defName` |
| `defName` | Name in the Def |
| `category` | Name of the top directory |
| `family` | Short name shared by levels and variants, such as `conveyor` |
| `related` | List of other `defName` values |
| `requires` | Mods or DLC, exactly as reported by the device data. `[]` for the main package |
| `scene` | ID of the planned demonstration, such as `scene/conveyor-surface` |
| `language` | `en` |

The scene ID does not promise that a demonstration exists. The website decides which scenes are ready.

## Template

```markdown
---
id: device/PRF_Example
defName: PRF_Example
category: Logistics
family: example
related: [PRF_OtherExample]
requires: []
scene: scene/example
language: en
---
# Example

One sentence about the task it solves.

## What it does

## How to build

## Configuration

## Example

## Operating states

## Common problems

## Related devices

## Technical details
```

The title is the English label from the game. Configuration and Example can be omitted when they do not apply. Decorations need only What it does, How to build and Related devices.

## Generated data

| File | Contents |
|---|---|
| [devices.json](../../Gamers/Devices/devices.json) | Size, cost, power, research, menu group, mods, icon and source path |
| [Device catalog](../../Gamers/Devices/README.md) | Table of all articles with those values |

```powershell
dotnet run --project Tests/Runner -c Release -- --docs --write
```

The command reads the Defs in the checkout and resolves inheritance inside the mod. It does not run the game, which leaves these limits.

- A value inherited from a vanilla parent is empty.
- Mod settings, difficulty, Lite mode and other mods can change a value in the game.
- Patches that add a whole Def are read. Patches that edit an existing Def are not applied.
- Recipes generated at startup are not listed.
- `RFE_WagonService` appears even though the game creates that order itself.

Do not copy a cost, size or power value into the text of an article. Mention a number only when it is part of the behavior, and check it in the code.

## What the check reports

`--docs` returns an error for each of the following.

- A device without an article, a duplicate ID or an unknown `defName`.
- Missing metadata, a wrong category, title or required mod.
- A missing section or a related device that does not exist.
- A broken link or anchor, or a path with different letter case.
- A page in `Docs` that cannot be reached from the documentation index.
- Generated files that do not match the Defs.

The check cannot tell whether an explanation is correct. Compare it with the code or game.
