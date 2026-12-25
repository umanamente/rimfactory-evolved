# Documentation

## Audiences

| Section | Reader's question | Contents |
|---|---|---|
| `Docs/Gamers` | How do I use it? | Instructions, device articles and troubleshooting |
| `Docs/maintainers` | How does it work and how do I check it? | Implementation, tests and decisions |
| `Docs/AI` | What must I consider for this task? | Short routes and rules with links to the source |

Write public documentation in English. Keep one owner for each explanation and link to it from other pages. A player should not need to read C#, and an agent should not need to read a player tutorial to find a class.

## Device articles

Each buildable device has an article in `Docs/Gamers/Devices`. The metadata and headings are described in the [format guide](../maintainers/Documentation/DeviceArticles.md). When you change a device, check its purpose, connections, settings, blocked states and related devices.

Stats such as cost, power and size live in the generated [device data](../maintainers/Documentation/DeviceArticles.md#generated-data). Do not type these numbers into the article. Regenerate the data after changing Defs.

## Decision records

A new article in `Docs/maintainers/ADR` needs a row in the [index](../maintainers/ADR/README.md) and a hidden [summary](../maintainers/Documentation/README.md#summaries-of-decision-records) below its title.

## Write from evidence

- Check the code, Defs and tests before describing behavior. Mark a behavior that needs a game check instead of guessing.
- Use the exact English name shown in the game.
- State units and conditions. Settings, difficulty and other mods can change values.
- Do not claim a performance gain without a repeatable [measurement](../maintainers/Performance/README.md).
- Do not infer why the owner chose something. Link to an accepted [decision record](../maintainers/ADR/README.md) or describe only the implementation.
- Exclude personal paths, private conversations, player saves and links to reports outside the repository.

## Check

```powershell
dotnet run --project Tests/Runner -c Release -- --docs
```

The command checks links, exact letter case, device coverage, metadata and generated data. Read the rendered page as well. A valid link can still lead to the wrong instruction.
