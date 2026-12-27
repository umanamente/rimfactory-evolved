# Development workflow

## Before changing files

1. Read the task and check `git status --short`. Keep changes that you did not make. Start a new branch from the latest `develop`.
2. Find the owning module with the [repository map](RepositoryMap.md).
3. Read the implementation, its Defs and its tests. Look for an accepted [decision record](../maintainers/ADR/README.md).
4. For a bug, reproduce it in a test or name the exact code path that causes it.

## Build and check

Run from the repository root. You need Git and .NET SDK 10.

```powershell
dotnet build Build/ProjectRimFactory.csproj -c Release
dotnet build Build/ProjectRimFactory.csproj -c Release -t:Package
dotnet test Tests/Projects/Unit/ProjectRimFactory.Tests.csproj -c Release
dotnet test Tests/Projects/Performance/ProjectRimFactory.PerformanceTests.csproj -c Release
dotnet run --project Tests/Runner -c Release -- --catalogs
dotnet run --project Tests/Runner -c Release -- --docs
```

| Change | Minimum check |
|---|---|
| Documentation only | `--docs` |
| C# | Release build, unit and performance tests |
| Defs, patches or module manifests | Package, unit tests, `--catalogs` and `--docs` |
| Translations | Package, unit tests and `--catalogs` |
| Packager | Unit tests and Package |
| Artwork | Package, unit tests and the [art checks](../maintainers/Modules/README.md#graphics) |
| Behavior that depends on the game | The checks above and a [game scenario](../maintainers/Testing/Integration.md) |

A Release build treats warnings as errors. Every build also runs the .NET analyzers with the rules listed in `.editorconfig`, and each finding stops it. Fix the code rather than turn off the rule. Run test projects one at a time, or give each run its own `--artifacts-path`, because they share build output.

Game scenarios need Windows, RimWorld 1.7 and Harmony. If you cannot run them, say so. Do not describe an offline check as a game test.

## Commit

- Stage explicit paths. Review `git diff --cached --name-status` and the diff.
- Use a Conventional Commit message in English, such as `fix(storage): keep reserved stacks in place`. Common types are `feat`, `fix`, `perf`, `refactor`, `docs`, `test`, `build` and `chore`.
- Keep unrelated changes in separate commits.
- Commit or push only when the task calls for it. Rewrite shared history only in `develop` and only when the owner asks for it.
- Open pull requests against `develop`, not `main`. See [branches and releases](../maintainers/Releases/README.md#branches).

## Report

State what changed, which checks ran and what they returned. List checks that were not run and the reason. Mention a behavior change that the player will notice, even if it was intended.
