# Release notes

Every release has a folder with its texts. A program writes them from the commits, the guides and the changed files. People may correct them.

| File | Contents | Edit it? |
|---|---|---|
| `commits.md` | The changes as the commits name them, the last commit that the text knows, and the models that wrote it | No |
| `notes.md` | The text for players. The grey notes are for developers. GitHub shows all of it, Steam and the website only the parts for players | Yes |
| `for-translators.md` | Explains phrases that are easy to translate wrongly. Players do not see it | Yes |
| `translations/` | One file for each language of Steam, named as Steam names the language | Yes, but keep the first line |
| `drafts/` | The text of each model, to compare them. Nothing is published from here | Only if you want to use it. Keep the first line |

A folder with a number that is not released yet is a draft. The program keeps your words and only adds what came later. When you change `notes.md`, the translations are updated before the release.

Players read the translations on the [website](https://umanamente.github.io/rfe/releases/), which takes them from here after the release.

To correct a translation of the mod itself, see [Translators](../maintainers/Localization/Translators.md). The [release guide](../maintainers/Releases/README.md#release-notes) explains how the texts are made and published.
