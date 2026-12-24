# Documentation for AI agents

These pages help a coding agent work in a clean clone of RimFactory Evolved. The rules for branches, pull requests and approvals are in [AGENTS.md](../../AGENTS.md). Start with the [project overview](ProjectOverview.md), then follow the row that matches the task. The person who gave you the task decides its scope. These pages only describe the project.

## Choose a route

| Task | Read first | Update in the same change |
|---|---|---|
| Add a building | [Repository map](RepositoryMap.md), [modding rules](ModdingRules.md#add-a-building) | Defs, research, graphics, menu icon, translations, tests, [device article](Documentation.md#device-articles) |
| Change a texture, model or shader | [Graphics and shaders](GraphicsAndShaders.md) | World graphic, construction icon, expanded menu, fallback rendering, art tests |
| Change logistics or storage | [Modding rules](ModdingRules.md#move-items-safely), [game systems](../maintainers/GameSystems/README.md) | Reservation, cancel and save tests, affected articles |
| Add or change a setting | [Modding rules](ModdingRules.md#settings-and-saved-data) | Default value, save migration, interface text, translations, player guide |
| Change text | [Localization](Localization.md) | English source, translator note, language catalogs |
| Fix a bug | [Common pitfalls](CommonPitfalls.md), [testing](Testing.md) | A regression test that fails before the fix |
| Improve performance | [Performance](../maintainers/Performance/README.md) | A test for equal results and a measurement |
| Integrate another mod | [Integrations](../maintainers/Modules/README.md#integrations) | Conditional load rule, compatibility test or stated limitation |
| Change the architecture | [Decision records](../maintainers/ADR/README.md) | Ask the owner before departing from an accepted decision |
| Write documentation | [Documentation](Documentation.md) | Index, links and coverage |

## Pages

- [Project overview](ProjectOverview.md) covers the purpose, stable identifiers and boundaries.
- [Repository map](RepositoryMap.md) shows where each subsystem lives.
- [Development workflow](DevelopmentWorkflow.md) lists the commands from checkout to commit.
- [Coding rules](CodingRules.md) covers C# conventions.
- [Modding rules](ModdingRules.md) covers Defs, items, settings and Harmony.
- [Graphics and shaders](GraphicsAndShaders.md) covers artwork, icons and GPU rendering.
- [Localization](Localization.md) covers text changes in 13 languages.
- [Testing](Testing.md) helps choose a check and report its result.
- [Documentation](Documentation.md) covers the audiences and device articles.
- [Common pitfalls](CommonPitfalls.md) lists mistakes that compile but break the game.

Return to the [documentation index](../README.md).
