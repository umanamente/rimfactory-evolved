# Releases

GitHub Actions checks every pull request and builds every push to `main`. A commit in `main` that changes the mod also becomes a version and goes to the Steam Workshop and to [Nexus Mods](https://www.nexusmods.com/rimworld/mods/896). The Workshop item is public, so subscribers receive every version.

## Branches

| Branch | Contains | Receives |
|---|---|---|
| `main` | What players have | A release from `develop`, or an urgent fix |
| `develop` | The next version | Every pull request |
| `feat/…`, `fix/…`, `docs/…` and others | One change, started from `develop` | Your commits |

A push to `develop` releases nothing, so finished changes wait there until the owner decides to publish them together.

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
| [release-pr.yml](../../../.github/workflows/release-pr.yml) | Keeps the [release pull request](#release-pull-request) and brings `main` into `develop` |
| [site.yml](../../../.github/workflows/site.yml) | Builds the [website](#website-of-the-next-version) with the newest commit of `develop`. Publishes nothing |
| [steam.yml](../../../.github/workflows/steam.yml) | Takes the package from that release and updates the Workshop item with the change note. Page texts, pictures and visibility are not touched |
| [nexus.yml](../../../.github/workflows/nexus.yml) | Sends the same package to [Nexus Mods](#nexus-mods) and adds the changelog as plain text |
| [tell-site.yml](../../../.github/workflows/tell-site.yml) | Reports the release to the website, which then publishes itself with the new version |
| [claude-token.yml](../../../.github/workflows/claude-token.yml) | Reminds the owner to renew the Claude token |
| [compat-watch.yml](../../../.github/workflows/compat-watch.yml) | Asks Steam once a day whether a [tested mod](../Testing/Compatibility.md#mods-that-changed-after-their-test) has a new build, and keeps an issue with the mods to test again |

A failed test stops the release. GitHub cannot run the tests inside the game, so run them before pushing a risky change.

## Publish a release

Publish only when the owner asks for it.

The [release pull request](#release-pull-request) shows what is missing. Keep it a draft until the owner decides to publish.

1. Check that every pull request meant for this version is in `develop`, and that the summary has no warning about `main`. The row "Website" should have a ✅, otherwise links in the release notes can lead to missing pages.
2. Read `notes.md` of the version. Write or complete it with the button **Generate release notes** if needed.
3. Run the offline checks and the game suites for the changed systems on `develop`. For a large version, follow [the full list](#prepare-a-major-release).
4. Show the owner the version, the notes and the checks that did not run.
5. Mark the pull request as ready for review. This starts **Build and release** for its last commit. Wait until it passes.
6. Merge it with **Create a merge commit**. Never squash or rebase it. The version and the notes are read from the separate commit titles, and a squash would leave only one.
7. Watch **Build and release** until the uploads to Steam and Nexus Mods finish. Check the tag, the package in the GitHub release, the change note on Steam and the changelog on Nexus Mods.

To see the version and the change notes without GitHub, run `python -B Build/Release/release.py plan` on an up-to-date `develop`.

## Release pull request

[release-pr.yml](../../../.github/workflows/release-pr.yml) runs after every change of `develop` or `main` and after the workflows that the summary describes. [release_pr.py](../../../Build/Release/release_pr.py) does the work:

- **Brings `main` into `develop`.** This is a fast-forward when `develop` has no commits of its own, and a merge commit otherwise. It never forces a push. When both branches changed the same lines, `develop` stays as it is, the run fails, and the summary names the files. Merge `main` into `develop` by hand then.
- **Moves the saved release notes** in `develop` to the new folder when the next version gets another number, such as 1.4.0 instead of 1.3.1. While "Release notes" or a release is running, it waits for the end of that run.
- **Opens a draft from `develop` to `main`** as soon as `develop` has a change to release. Saved release notes alone open nothing. A pull request that was closed without a merge is opened again after the next change.
- **Renews the title**, such as "Release 1.4.0 — Belts turn corners". The version follows the [commit titles](#versions), and the words after it are the heading of `notes.md`. A title that you changed by hand stays.
- **Renews the summary**: the state of the release notes and the translations with links to the files, the build and the website. Text above or below the summary stays.

When there are [drafts](#drafts-of-several-models), a table compares them: which one is in use, how many commits each lacks, what it cost and how long it is. Commits that players do not notice are not counted. The table shows a warning when the program finds a mistake in a draft, such as a name that the mod does not have.

The marks: ✅ is ready, ⚠️ is out of date or needs a look, ⏳ waits, ❌ has failed or cannot be used, ⭐ is the draft in use.

The buttons open the page of a workflow and start nothing. **Generate release notes** and **Translate** lead to the same form, where you select the task. **Run checks** opens the last build, where you can approve it or run it again. A build started with "Run workflow" does not count for the protection of `main`.

GitHub holds back the checks after a change made by a workflow, such as new release notes, until a person approves them. Marking the draft as ready also starts them.

### Website of the next version

The [website](https://umanamente.github.io/rfe/) takes its articles from the mod, and its live scenes compile the code of the mod with stand-ins for the game. New code can need new stand-ins. The website then stays at the old version after a release, and the release notes link to pages that do not exist yet.

[site.yml](../../../.github/workflows/site.yml) finds this in advance. After every change of `develop` that the website reads, it runs the whole check of the [website repository](https://github.com/umanamente/rfe) with the new code, articles and release notes. This takes about six minutes. The result stands in the row "Website" of the summary. It is a warning and does not stop a release.

Repair the website in the branch `next` of its repository, as its README describes. Then open the failed run and start it again with **Re-run all jobs**. The release brings `next` to the public website.

After a release, [tell-site.yml](../../../.github/workflows/tell-site.yml) pushes a tag such as `mod/v1.2.0` to the website repository. The website publishes the new version about seven minutes later. The secret `SITE_DEPLOY_KEY` is a deploy key that can write only to that repository. It does not expire. To replace it, create a new key pair, add the public part to the deploy keys of the website with write access, and store the private part in the secret.

The repository setting Actions → General → "Allow GitHub Actions to create and approve pull requests" must be on.

## Urgent fix

Use this when players need a fix before `develop` is ready and the owner agrees.

1. Start a `fix/…` branch from `main` and change only what the fix needs.
2. Open the pull request against `main`. Merging it releases a new version at once.
3. The [release pull request](#release-pull-request) workflow brings the fix into `develop`. If its run fails, merge `main` into `develop` by hand.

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
| The next version got another number | The folder of the texts is renamed, see [Release pull request](#release-pull-request) |
| The English text changed after the translation | Every translation holds a fingerprint of its English text. The outdated ones are made again, with the earlier translation as a base |
| Only notes for developers changed | The translations stay |
| You want a completely new text | Select "Write anew". Your corrections are lost |
| You want to choose between texts | Let several models write [drafts](#drafts-of-several-models) |
| A mistake is found after the release | Correct the file in `develop`, then run the task "Update the page of the release on GitHub". The website follows within about an hour. Correct the change note on Steam and the changelog on Nexus Mods by hand |

The workflow writes only to `develop`, with a commit that makes no release. A squash merge into `main` would lose the list of commits, so use a merge commit.

[player_notes.py](../../../Build/Release/player_notes.py) gives a language model the commits, the guides for players and the changed files since the last tag. The model follows [release-notes-guide.md](../../../Build/Release/release-notes-guide.md) and may open more files. A second pass checks every statement, and the program checks names, numbers and lengths. The GitHub release shows the whole text with notes for developers. [steam_text.py](../../../Build/Release/steam_text.py) takes them out for Steam.

### Links and pictures

The notes link to the [website of the mod](https://umanamente.github.io/rfe/): to live demos, device pages and [decision records](../ADR/README.md). [site_pages.py](../../../Build/Release/site_pages.py) gives the model a list of all pages with their titles and descriptions, and the model names the pages that fit a change. It can also open them as Markdown. The program refuses pages that are not in the list, writes the links and adds the picture of a live demo to its highlight. GitHub and the website show the pictures. Steam shows a picture in its full size, so it leaves these out.

To show a small picture in Steam too, save it as JPG or PNG, about 360 pixels wide, in `website/public/releases/<version>/` of the [website](https://github.com/umanamente/rfe) and publish the website before the release. Then add its line to any entry of `notes.md`: below the name of a highlight, or below the text of another entry, which ends with a backslash. Use a picture only when it shows the change at a glance.

The list of live demos and pictures comes from [pages.json](https://umanamente.github.io/rfe/pages.json), which the website writes with every build. When the website does not answer, the notes are written without them. All other pages are read from this repository, so a new guide or decision record can be linked in the release that brings it. The model leaves out a live demo that still shows the old state and names it in the report. Update that demo on the website before the release, and link it by hand.

To change a link by hand, edit `notes.md`. To remove a picture, delete its line, and it does not return. The task "Translate the English text" brings the same links and pictures into the translations without translating them again.

To change the style, edit the guide. Everything that the model must know about the mod belongs in the commit message and in the guides for players. The scripts also work on your computer, see the first lines of each file.

### Drafts of several models

Each model can write its own text, and you choose the best one:

1. Run **Release notes** with the task "Write drafts to compare". Select one model, or "All of them, only for drafts". They work at the same time.
2. Compare the drafts on the page of the run, or in the folder `drafts` of the version. `notes.md` stays as it is.
3. Run the task "Use the draft of this model". It copies the draft to `notes.md` and replaces the text there.

If you want the text of one certain model, one run is enough: with "Write drafts to compare", also select "use the new draft as the English text at once". When the draft fails, `notes.md` stays as it is. With "All of them", the program uses none and leaves the choice to you.

The file of a draft is named after its profile in the table below, such as `drafts/openai.md`. It says which model wrote it, when, for how much and up to which commit. A model that writes `notes.md` itself leaves a draft too and keeps it up to date until somebody corrects `notes.md` by hand. `commits.md` names the models that wrote and completed the text.

- No other model steps in for a draft. When one fails, the others are saved. Run the task again, and only the missing drafts are written.
- A draft that lacks new commits is completed by the same model. "Write anew" starts from the beginning.
- Nothing is published or translated from `drafts`. Without `notes.md`, the release writes a new text and does not choose a draft. All drafts stay in the repository.
- The page of the run holds every attempt in the archive `attempts` for 30 days, for drafts and for the English text. Each file names the mistakes for which the program sent the text back. The archive also exists when the run failed or took too long. Anyone who is signed in to GitHub can download it.
- All drafts of a large release cost about $7 of the OpenAI credits and some of the limits of the Claude subscription.

### Models and accounts

The form of the **Release notes** workflow has the field for the model. [note_writers.json](../../../Build/Release/note_writers.json) lists the models and who steps in when the first one cannot work:

| In the form | Mode and draft | Then | Secret |
|---|---|---|---|
| Claude (subscription), plan limits | `claude-subscription` | OpenAI, the Claude API, free models | `CLAUDE_CODE_OAUTH_TOKEN` |
| Claude (API), API credits | `claude-api` | OpenAI, free models | `ANTHROPIC_API_KEY` |
| OpenAI GPT-6.3 Astra, API credits | `openai` | The Claude subscription, the Claude API, free models | `OPENAI_API_KEY` |
| OpenAI GPT-6.2 Sol, API credits | `openai-economy` | The Claude subscription, the Claude API, free models | `OPENAI_API_KEY` |
| Gemini 3.8 Flash, free | `gemini` | The other free models | `GEMINI_API_KEY` |
| GLM 5.3, free | `glm` | The other free models | `OPENROUTER_API_KEY` |
| INTELLECT-4, free | `intellect` | The other free models | `OPENROUTER_API_KEY` |

"Default order" and every release use the mode in the repository variable `NOTE_WRITERS`, now `claude-api`. Without the variable it is `claude-subscription`. The page of the run says which model wrote each text.

A finished text is kept, whatever model you choose. To let another model write it anew, use its draft, or also select "Write anew".

The free models allow only a few requests a day, Gemini about 20 and OpenRouter 50 for GLM and INTELLECT together. They are often busy, so the program waits and tries again, and a text can take half an hour or more. The requests are enough for the English text, but not for all translations. Run the translation again on the next day, and it adds the missing languages. The providers may use the texts for training, which does no harm here, because this repository is public.

How long the program waits for a busy model:

- For up to an hour when no other model steps in: for a draft, and for the last model in the order. To stop earlier, press "Cancel workflow" on the page of the run.
- For about 8 minutes when another model can step in, and in every release, so that the release does not wait. A release also waits for a run that is still working, so cancel it first.

While the models work, the line "Release notes" among the checks of the release pull request says what they do, such as "Gemini 3.8 Flash is busy, retry in 4 min, 52 min left". The log of the running step shows the same lines. GitHub shows the summary of a run only at its end.

A model without its secret is left out. The paid ones have a limit for each release, `max_cost` in dollars. When their credits run out, the next model takes over.

Claude Max includes monthly [credits for the Claude API](https://support.claude.com/en/articles/17154008-monthly-api-credits-for-max-ultra-and-team-plans). They end with each billing month, and the limits of the subscription stay untouched. The English text of 1.3.0 cost $2.34 with them, a release with one small fix $0.36.

ChatGPT Pro and Business include monthly [credits for the OpenAI API](https://help.openai.com/en/articles/20001626-api-credits-benefit-for-eligible-chatgpt-subscriptions), which end with each billing month. Keep Auto Recharge off, so nothing is charged to a card. The limits and credits of Codex itself cannot be used here.

### Translations

[note_translator.py](../../../Build/Release/note_translator.py) translates the finished notes into the 29 other languages of Steam. It takes the names of buttons and devices from the language files of the mod, so they match the game. [game_terms.json](../../../Build/Release/game_terms.json) holds words from the official translations of RimWorld. Where the mod has no translation, buttons stay in English, and [device_words.json](../../../Build/Release/device_words.json) gives one word for each device, so that all releases use the same.

steamcmd accepts only one text for each update, so Steam shows the English one. Its first line links to the [release notes on the website](https://umanamente.github.io/rfe/releases/), where players read them in their language. The website looks for new and changed texts in `develop` every hour. Each translation begins with a note that it was translated from English and a link to the English version.

If a language fails, the run turns red and the others are saved. Run the task "Translate the English text" with the version, and it adds the missing ones. Name languages in the last field to translate only them. One that is already up to date is then translated again from the beginning.

When the mod gets a new language, set `"mod": true` for it in [steam_languages.json](../../../Build/Release/steam_languages.json) and remove it from `device_words.json`.

### Claude token

The token works for a year. Its last day is in the repository variable `CLAUDE_TOKEN_EXPIRES`. From two months before, **Check the Claude token** turns red on the 1st and the 15th of each month, and GitHub writes to the person who last changed its schedule. The run that writes the notes shows a warning too.

To renew it, run [renew-claude-token.ps1](../../../Build/Release/renew-claude-token.ps1) on Windows. It opens the browser, sends the token straight to the secrets of the repository and stores the new date. The script holds no secrets.

GitHub stops scheduled checks in a repository without commits for 60 days. The token is needed only for a release, and a run with an ended token still makes one, with the list of commit titles.

## Steam sign-in

The upload needs two repository secrets: `STEAM_USERNAME` and `STEAM_CONFIG_VDF`, the base64 text of `config/config.vdf` from a steamcmd that has signed in. This file gives access to the Steam account. Keep it out of the repository, chats and logs. Without the secrets the release is made and the upload is skipped with a warning.

When Steam refuses the login, sign in with steamcmd again and replace `STEAM_CONFIG_VDF`. Then run **Send a release to Steam** with the tag that was not sent.

## Nexus Mods

The upload needs the repository secret `NEXUSMODS_API_KEY`, a personal key from the [API keys](https://www.nexusmods.com/settings/api-keys) of the account that owns the page. The key opens the whole account, so keep it out of the repository, chats and logs. Without the secret the upload is skipped with a warning.

[nexus_text.py](../../../Build/Release/nexus_text.py) makes the changelog from the text of the GitHub release. Nexus Mods shows no markup there, so every change is one plain line. The page itself, its description and its pictures are not touched.

If an upload fails, run **Send a release to Nexus Mods** with the tag. It skips the file or the changelog when that version already has it. To replace a changelog, delete it on Nexus Mods first, because the site only adds text.

Mod managers cannot download the file yet, because Vortex does not find RimWorld 1.7. When it does, set `allow_mod_manager_download` in the workflow to `true`.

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
