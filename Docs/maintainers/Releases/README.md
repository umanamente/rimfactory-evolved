# Releases

GitHub Actions checks every pull request and builds every push to `main`. A commit in `main` that changes the mod also becomes a version and goes to the Steam Workshop. The Workshop item is public, so subscribers receive every version.

## Branches

| Branch | Contains | Receives |
|---|---|---|
| `main` | What players have | A release from `develop`, or an urgent fix |
| `develop` | The next version | Every pull request |
| `feat/…`, `fix/…`, `docs/…` and others | One change, started from `develop` | Your commits |

A push to `develop` builds and releases nothing, so finished changes wait there until the owner decides to publish them together.

Squash a pull request into `develop`. Its title becomes the commit title. Rebase instead if the pull request holds several changes that each need their own line in the change notes. Delete the branch after the merge.

## Versions

[release.py](../../../Build/Release/release.py) reads the commit titles since the last tag and raises one number. The largest change decides.

| Commit title | Example | Version 1.4.2 becomes |
|---|---|---|
| `feat: …` | `feat(belts): add a bridge` | 1.5.0 |
| `fix: …`, `perf: …`, `revert: …` | `fix(storage): keep a refused stack` | 1.4.3 |
| `feat!: …`, or `BREAKING CHANGE: ` in the text | `feat!: drop old saves` | 2.0.0 |
| Anything else, or the scopes `ci`, `test`, `promo`, `docs`, `release` | `docs: explain ports` | No release |

To choose the number yourself, use Actions → **Build and release** → Run workflow. If such a run has no new features or fixes and no notes can be written, it gets the note "Maintenance update.". Edit it in the GitHub release and on Steam afterwards.

The source keeps version 0.0.0. The number is written into `About.xml`, `Manifest.xml` and the assembly during the release build, so no commit is needed for it.

## What happens to a commit

| Workflow | Does |
|---|---|
| [build.yml](../../../.github/workflows/build.yml) | Builds the package, runs the offline tests and keeps the package for 7 days. In `main` a new version gets a tag and a GitHub release with the same package |
| [release-notes.yml](../../../.github/workflows/release-notes.yml) | Writes, translates and saves the [texts of the release](#release-notes) |
| [steam.yml](../../../.github/workflows/steam.yml) | Takes the package from that release and updates the Workshop item with the change note. Page texts, pictures and visibility are not touched |
| [claude-token.yml](../../../.github/workflows/claude-token.yml) | Reminds the owner to renew the Claude token |

A failed test stops the release. GitHub cannot run the tests inside the game, so run them before pushing a risky change.

## Publish a release

Publish only when the owner asks for it.

1. Check that every pull request meant for this version is in `develop`. If `main` has commits that `develop` lacks, merge `main` into `develop` first.
2. Preview the version and the change notes. The command changes nothing.

   ```powershell
   git fetch origin --tags
   git switch develop
   git pull --ff-only
   python -B Build/Release/release.py plan
   ```

3. Run the offline checks and the game suites for the changed systems on `develop`. For a large version, follow [the full list](#prepare-a-major-release).
4. Prepare the [release notes](#release-notes) in `develop`. Show the owner the version, the notes and the checks that did not run.
5. Open a pull request from `develop` to `main` with a title such as `release: 1.1.0`. Wait for its checks.
6. Merge it with **Create a merge commit**. Never squash or rebase it. The version and the notes are read from the separate commit titles, and a squash would leave only one.
7. Watch **Build and release** until the Steam upload finishes. Check the tag, the package in the GitHub release and the change note on Steam.
8. Bring `develop` up to `main`, so that both contain the merge and the tag:

   ```powershell
   git fetch origin
   git switch develop
   git merge origin/main
   git push origin develop
   ```

## Urgent fix

Use this when players need a fix before `develop` is ready and the owner agrees.

1. Start a `fix/…` branch from `main` and change only what the fix needs.
2. Open the pull request against `main`. Merging it releases a new version at once.
3. Merge `main` into `develop` right after the release, so that the next version keeps the fix.

## Release notes

The texts of every version are in [Docs/ReleaseNotes](../../ReleaseNotes/README.md). They can be written, read and corrected before the release:

1. Collect the changes in `develop`, then run Actions → **Release notes** with the task "Write the English text". A few minutes later the folder of the next version is in `develop`.
2. Correct `notes.md` there. The pull request to `main` shows a warning for names that the mod does not have, for long texts and for commits that the text does not know. A text that cannot be published fails the check.
3. If you want to read the translations too, run the workflow again with the task "Translate the English text".
4. Merge `develop` into `main` with a merge commit. The release publishes the text as it is.

These steps are optional. The release writes whatever is missing and saves it in `develop`. If no model can write the text, the release goes out with the list of commit titles, and the run shows a warning.

| Situation | What happens |
|---|---|
| New features or fixes came after the text | The model sees only them and the finished text. It adds what is new, and every changed sentence of the old text is sent back to it once |
| The history of `develop` was rewritten | The commits are compared by their titles |
| The next version got another number | The folder of the draft is renamed |
| The English text changed after the translation | Every translation holds a fingerprint of its English text. The outdated ones are made again, with the earlier translation as a base |
| Only notes for developers changed | The translations stay |
| You want a completely new text | Select "Write the English text from the beginning". Your corrections are lost |
| A mistake is found after the release | Correct the file in `develop`, then run the task "Update the page of the release on GitHub". Correct the change note on Steam by hand |

The workflow writes only to `develop`, with a commit that makes no release. A squash merge into `main` would lose the list of commits, so use a merge commit.

[player_notes.py](../../../Build/Release/player_notes.py) gives a language model the commits, the guides for players and the changed files since the last tag. The model follows [release-notes-guide.md](../../../Build/Release/release-notes-guide.md) and may open more files. A second pass checks every statement, and the program checks names, numbers and lengths. The GitHub release shows the whole text with notes for developers. [steam_text.py](../../../Build/Release/steam_text.py) takes them out for Steam.

To change the style, edit the guide. Everything that the model must know about the mod belongs in the commit message and in the guides for players. The scripts also work on your computer, see the first lines of each file.

### Models and accounts

[note_writers.json](../../../Build/Release/note_writers.json) lists the models and their order. The repository variable `NOTE_WRITERS` chooses one of its modes, and without it the mode is `subscription`.

| Mode | Order | Secrets |
|---|---|---|
| `subscription` | The limits of a Claude subscription, then the modes below | `CLAUDE_CODE_OAUTH_TOKEN` |
| `api` | The paid Claude API with a limit for each release, then a free Gemini model | `ANTHROPIC_API_KEY`, `GEMINI_API_KEY` |

A model without its secret is left out.

### Translations

[note_translator.py](../../../Build/Release/note_translator.py) translates the finished notes into the 29 other languages of Steam. It takes the names of buttons and devices from the language files of the mod, so they match the game. [game_terms.json](../../../Build/Release/game_terms.json) holds words from the official translations of RimWorld. Where the mod has no translation, buttons stay in English, and [device_words.json](../../../Build/Release/device_words.json) gives one word for each device, so that all releases use the same.

Each translation begins with a note that it was translated from English and a link to the English version on Steam. steamcmd accepts only one text for each update, so Steam shows the English one.

If a language fails, the run turns red and the others are saved. Run the task "Translate the English text" with the version, and it adds the missing ones. Name languages in the last field to translate only them. One that is already up to date is then translated again from the beginning.

When the mod gets a new language, set `"mod": true` for it in [steam_languages.json](../../../Build/Release/steam_languages.json) and remove it from `device_words.json`.

### Claude token

The token works for a year. Its last day is in the repository variable `CLAUDE_TOKEN_EXPIRES`. From two months before, **Check the Claude token** turns red on the 1st and the 15th of each month, and GitHub writes to the person who last changed its schedule. The run that writes the notes shows a warning too.

To renew it, run [renew-claude-token.ps1](../../../Build/Release/renew-claude-token.ps1) on Windows. It opens the browser, sends the token straight to the secrets of the repository and stores the new date. The script holds no secrets.

GitHub stops scheduled checks in a repository without commits for 60 days. The token is needed only for a release, and a run with an ended token still makes one, with the list of commit titles.

## Steam sign-in

The upload needs two repository secrets: `STEAM_USERNAME` and `STEAM_CONFIG_VDF`, the base64 text of `config/config.vdf` from a steamcmd that has signed in. This file gives access to the Steam account. Keep it out of the repository, chats and logs. Without the secrets the release is made and the upload is skipped with a warning.

When Steam refuses the login, sign in with steamcmd again and replace `STEAM_CONFIG_VDF`. Then run **Send a release to Steam** with the tag that was not sent.

## Prepare a major release

1. Choose the commit and confirm that the tree is clean.
2. Build in a fresh clone, then run Package, unit tests, performance tests, `--catalogs` and `--docs`.
3. Run the [machine, logistics and recovery](../Testing/Integration.md) suites against that package.
4. Run the [compatibility](../Testing/Compatibility.md), [migration](../Testing/Migration.md) and [interface](../Testing/Interface.md) suites.
5. Read the logs. A passing scenario with a new error in the log is not a pass.
6. Compare the package manifest with the last accepted candidate and explain each unexpected file.
7. Check the licenses, credits, preview image, package ID, supported game version and dependencies.
8. Record the commit, manifest hash, game build and result of each suite.

This repository starts from a single checked commit. The earlier development history is kept in a private archive, because older commits offer the project contributions under MIT and contain imported files that were later replaced. Do not push branches, tags or release files from that history here. Put the Ludeon disclaimer from the [notices](../../../THIRD_PARTY_NOTICES.md#rimworld) and a link to the [license](../../../LICENSE) on the Workshop page.

If a fix is needed, choose a new commit and repeat the affected checks. Test the exact package that will be uploaded. A later rebuild is a different candidate.

## Roll back

Run **Send a release to Steam** with the tag of the older version. Keep the previous package and its manifest. A save written by a newer version may contain values that an older version cannot read. Before you tell a player to return to an older version, check the save changes between the two. The safe instruction is to restore the save made before the update.
