# Documentation

The Markdown in this repository is the original. A website or Workshop page may show a selection but should not keep its own edited copy.

## Page ownership

| Reader | Directory | Contains |
|---|---|---|
| Player | `Docs/Gamers` | Tasks, device articles, settings and troubleshooting |
| Developer | `Docs/maintainers` | Implementation, tests and decisions |
| Coding agent | `Docs/AI` | Routes and rules that link to the pages above |

Give each explanation one home. A device article links to a shared page for general belt behavior, and an agent page links to a maintainer page for the design. See [the decision index](../ADR/README.md).

## When to update

Update a page in the change that makes it wrong. The [agent route table](../../AI/README.md#choose-a-route) lists the related material for each kind of change. After changing Defs, regenerate the [device data](DeviceArticles.md#generated-data).

## Style

- Write in English, in short sentences, for a reader who knows RimWorld but not this mod.
- Use the names shown in the game. Put a `defName` in code formatting.
- Start with what the reader can do. Explain the mechanism afterwards.
- State which game or mod version a tested result applies to.
- Separate a tested fact from an expectation based on code.
- Leave out personal paths, private conversations and links to local reports.

## Summaries of decision records

Every article in [ADR](../ADR/README.md) has a hidden line below its title:

```markdown
<!-- summary: One turntable merges, splits and sorts belts. Each side has its own direction, priority and item filter. -->
```

Write it once, together with the article. In one or two sentences, up to 200 characters, name the device as the game does and say what the reader learns. Readers do not see the line. The website uses it to describe the page for search engines and for the program that chooses links for the [release notes](../Releases/README.md#release-notes).

## Checks

```powershell
dotnet run --project Tests/Runner -c Release -- --docs
```

The [device article guide](DeviceArticles.md) describes the checks. The command also reports a decision record without a summary. GitHub runs the same command for every pull request. Run it yourself before committing.
