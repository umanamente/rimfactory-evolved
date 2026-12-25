# Release notes that a player can read

<!-- summary: Every release now has notes in plain language. A language model writes them from the changed files, a program checks them, and they are translated into 29 languages for the website. -->

Until version 1.1.0 the change note on Steam wrote itself. Every commit title in the repository follows Conventional Commits, such as `fix(storage): keep a refused stack`. A script reads the titles since the last release. It takes the version number from them and makes a list: the `feat` commits under “New”, the `fix` commits under “Fixed and improved”. We had worked this way for years, since long before a language model could write such a text. One line of that list read “Keep the cargo when a ship lands after loading a save (#12)”. The list was exact and cost us nothing, and it was written for us. A player who has just received an update wants to know three things: what can I do now, what no longer breaks, and must I check anything in my colony. Version 1.1.0 was going to bring 18 changes that players could notice, and we did not want to answer with 18 commit titles. The tools had changed since we took up the habit, and it was time to bring this step up to date.

We gave the writing to a language model. A commit title is only a hint, so the model gets the commits, the guides for players and every changed file, and it may open any other file. When we began, the next version had 14 commits in 103 files, 354,000 characters in all. The first text was correct and 3,973 characters long, which is too much for something that is read in half a minute. We wrote [a guide of style](../../../Build/Release/release-notes-guide.md) with examples and limits: 3,000 characters for a big release, 1,200 for an ordinary one and 400 for a single fix. Since then we change the texts by changing the guide.

Then we found the same mistake in three texts in a row. Each said that the setting for the wealth of the archive had been removed. A commit had indeed removed a patch and its two lines in the language file. But the patch had never been applied, and no player had ever seen the option. To the model, removed code looked like a removed feature. We gave it a tool that searches the previous release, and a rule: before you write that something is gone, renamed or was broken, prove that the previous release used it. The next text left the setting out.

A second request now checks every statement against the same files. After that a program looks for what needs no model. Every commit that players can notice must be used or left out with a reason. Every button in quotes must exist in the mod under exactly that name. Every part has a length. A text with a mistake goes back to the model, at most twice.

<!-- decision-figure: notes-checks.svg -->

![The way of a text. The model reads the commits, the guides and the changed files and writes a draft. A second request checks every statement. A program checks commits, names and lengths and sends a wrong text back, at most twice. The finished text is saved in the folder of the version](https://github.com/umanamente/rfe/blob/3720be8c3341b1ea5849766b9006c51e1e5eb5fb/assets/diagrams/decisions/notes-checks.svg?raw=true)

*From the changed files to the saved text.*

We tried to make it cheaper. A small model wrote a report about the changes first, and the strong one wrote from the report. The text was as good as before. It took 17 minutes where it had taken 4, and the strong model still opened about 30 files to see for itself. We went back to one model that reads everything once.

The notes have a second kind of reader. People who write mods or look for the cause of a bug read them on GitHub, and they want the names of classes and saved keys. Two texts would have meant reading the files twice. So one pass writes both. Under an entry for players stands a grey note with the names from the code, and a short program takes these notes out for Steam.

<!-- decision-figure: notes-one-entry.svg -->

![One fix in four forms: the commit title, the entry on GitHub with a grey note about the code, the same entry on Steam without the note, and the German translation on the website](https://github.com/umanamente/rfe/blob/3720be8c3341b1ea5849766b9006c51e1e5eb5fb/assets/diagrams/decisions/notes-one-entry.svg?raw=true)

*One fix of version 1.1.0, from the commit title to the German page.*

The texts are kept in the repository, in [a folder for each version](../../ReleaseNotes/README.md). They can be written days before the release and corrected by hand. When more commits arrive, the model sees only them and the finished text. It adds what is new, and every sentence of the old text that it changed is sent back to it once. If no model answers on the day of the release, the version goes out with the list of commit titles, as it always did.

Steam has 29 languages besides English, and the mod itself is translated into 12 of them. The danger in a translated note is the name of a button. If the note calls “Keep stocked” by another name than the game does, the player looks for a button that is not there. So a program finds every name in the language files of the mod and gives the model the exact words. For the game’s own words, such as bill and stockpile, we keep a list from the official translations of RimWorld. In the 17 languages that the mod does not have, buttons stay in English, as they do in the game, and a table gives one word for each of 46 devices so that every release uses the same.

Some phrases cannot be translated without knowing the mod. The model that writes the notes also writes hints for them. One says that the “pause sign” above a storage unit is a yellow sign, and that the game itself does not pause. After translating, the model reads its own work again as a strict editor who plays RimWorld in that language.

Steam accepts one text for each update. It gets the English one, and its first line leads to [the release notes on the website](https://umanamente.github.io/rfe/releases/), which open in the language of the reader. Every translation begins with a line that says it was translated from English, with a link to the English text. Steam also takes less than 8,000 bytes, and the Thai, Greek and Bulgarian texts are longer than that. On the website they are complete.

Models differ, so each of them can write a draft into its own file, and we choose. Version 1.1.0 has four drafts. One free model needed 47 minutes for its draft with the effort that its provider sets by default, and 14.5 minutes with a lower one.

Version 1.1.0 came out on 25 December with notes in 30 languages. The line about the ship now reads: “Gravships keep their storage units and cargo when you save in flight, load the game and land.”
