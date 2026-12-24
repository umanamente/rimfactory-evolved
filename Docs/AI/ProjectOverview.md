# Project overview

RimFactory Evolved is a RimWorld 1.7 mod about automation, storage, logistics and drones. It is based on Project RimFactory Revived 3.0.0 and developed independently.

## What you are working on

- C# on .NET 10, compiled against reference assemblies from NuGet. A normal build needs no game installation.
- RimWorld XML for definitions, patches, settings and translations.
- GLSL shaders, PNG textures and a few embedded meshes.
- A packager that validates modules and assembles the directory loaded by the game.
- Offline tests and a runner for tests in a private copy of the game.

The build creates two assemblies. `ProjectRimFactory.dll` is the mod. The Conflict assembly loads on its own when Revived or Lite is active and shows the switching dialog.

## Identifiers that must stay stable

| Identifier | Why |
|---|---|
| Package ID `umanamente.rimfactoryevolved` | Mod lists and add-ons refer to it |
| Existing `defName` values, including the `PRF_` prefix | Saves, patches and add-ons store them |
| Existing namespaces and class names used in XML | Defs and saves resolve classes by name |
| `Scribe` keys | Saves lose values when a key changes |
| Packaged texture and shader paths | Defs, patches and add-ons use them |
| Harmony ID `com.spdskatr.projectrimfactory` | Other mods can order their patches against it |

New content generally uses the `RFE_` prefix. Do not rename older content for consistency.

## Boundaries

- A `feat` or `fix` commit in `main` is released and sent to the Workshop [automatically](../maintainers/Releases/README.md#versions). Work goes to `develop` first. Choose the commit type with care. Do not change the visibility of the repository or the Workshop item.
- The mod uses its own [source-available license](../../LICENSE). It is not MIT or open source. Do not describe it that way.
- Do not copy code, artwork or text from another mod without a license that permits it. Permissive licenses such as MIT, BSD and CC0 are compatible with the project license when their notices are kept. Do not add material under GPL, LGPL, EPL, CC BY-SA or a noncommercial license, or answers from Stack Overflow, without the owner's decision. Record new third-party material in [the notices](../../THIRD_PARTY_NOTICES.md) and [credits](../../CREDITS.md).
- Preserve existing authorship and license texts.
- Never commit game assemblies, saves, player configuration, logs or build output.
- A task to change one feature does not include cleaning up its neighbors.

## Where decisions are recorded

[Architecture decision records](../maintainers/ADR/README.md) contain decisions confirmed by the owner. Code shows what was implemented, which is weaker evidence about intent. If a task conflicts with an accepted record, explain the conflict and ask. Do not write a new accepted record on the owner's behalf.
