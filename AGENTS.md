# Instructions for AI agents

RimFactory Evolved is a RimWorld 1.7 mod in C# and XML. This page holds the rules of the repository. The guides below explain the code. The owner's request decides the scope of the task.

## Read before you start

| You need | Page |
|---|---|
| The right guide for your task | [Task routes](Docs/AI/README.md#choose-a-route) |
| Purpose, stable names and limits | [Project overview](Docs/AI/ProjectOverview.md) |
| Where the code lives | [Repository map](Docs/AI/RepositoryMap.md) |
| Commands and the checks for each kind of change | [Development workflow](Docs/AI/DevelopmentWorkflow.md) |
| C# conventions | [Coding rules](Docs/AI/CodingRules.md) |
| Defs, items, settings and Harmony | [Modding rules](Docs/AI/ModdingRules.md) |
| Artwork, icons and shaders | [Graphics and shaders](Docs/AI/GraphicsAndShaders.md) |
| Texts in 13 languages | [Localization](Docs/AI/Localization.md) |
| Choosing tests and reporting results | [Testing](Docs/AI/Testing.md) |
| Writing documentation | [Documentation](Docs/AI/Documentation.md) |
| Mistakes that compile but break the game | [Common pitfalls](Docs/AI/CommonPitfalls.md) |
| Design decisions of the owner | [Decision records](Docs/maintainers/ADR/README.md) |
| Branches, pull requests and releases | [Releases](Docs/maintainers/Releases/README.md) |

## Branches

- **`develop` receives all work.** Start your branch from the latest `develop` and open the pull request against `develop`. This covers features, fixes, tests and documentation.
- **`main` is what players have.** A `feat`, `fix`, `perf` or `revert` commit there is sent to every Steam subscriber automatically. Never push to `main` or open a pull request against it, except for a release or an [urgent fix](Docs/maintainers/Releases/README.md#urgent-fix) that the owner asked for.
- Name the branch after the commit type, such as `feat/belt-bridge` or `fix/port-links`.
- Never rewrite the history of `main`. Rewrite `develop` only when the owner asks for it.

## Pull requests

- Put one feature or fix in each pull request, with its tests, translations and documentation.
- Write the title as a [Conventional Commit](Docs/maintainers/Releases/README.md#versions) in English. It becomes the commit title, chooses the version number and appears in the change notes, so describe what the player gets.
- For a bug, first add a test that fails, then fix it.
- In the description, state what changed for the player, which checks ran and which did not. A test that needs the game and was not run is not a pass.
- Merge only after the GitHub checks pass. Do not disable a test or raise a limit to get there.

## Ask the owner first

Work freely in your own branch. These steps need a direct request or approval from the owner:

- merging into `main`, running a release or Steam workflow, creating or moving a tag
- changing workflows, secrets, repository settings or the Workshop page
- departing from an accepted decision record, or breaking saves or add-ons
- adding third-party code or artwork, or a new dependency
- commenting on issues or in other repositories

## Keep out of the repository

- Real names, personal email addresses, local paths and private conversations. Commit with the GitHub `noreply` address.
- AI signatures, `Co-Authored-By` lines for an AI and links to chats, in commits and in pull requests.
- Passwords, tokens, game files, saves, logs and build output.
- Plans, drafts, notes and temporary scripts. Keep them in `.local/`, which Git ignores, and stage explicit paths.
- A version number. The source keeps 0.0.0 and the release build writes the real one.
