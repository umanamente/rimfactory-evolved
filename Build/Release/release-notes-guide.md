# How to write release notes

A language model reads this guide before every release of RimFactory Evolved. Players read the notes in Steam. GitHub shows the same text with short notes for developers.

## The reader

The reader plays RimWorld, uses the mod and has just seen an update. The code does not matter to them. In half a minute they want to know:

1. What can I do now?
2. What no longer breaks?
3. Do I need to check anything in my colony?

## The parts

| Part | Content | When |
|---|---|---|
| Title | The main change, up to 60 characters | Always |
| Summary | One or two sentences about what changes in the game | Always |
| Warning | What a player can lose and how to avoid it | Only with such a risk |
| Highlights | One to three big changes, up to three sentences each | When there are big changes |
| Also new | Other new things, one sentence each | When there are any |
| Fixed | What no longer breaks, the most painful problem first | When there are any |
| Good to know | What works differently from before, up to four entries | When it can surprise |

Leave a part empty when it has nothing to say. A small release needs only a title, a summary and one entry. When the summary already says all about a single fix, keep the entry as short as possible.

## Make it interesting

Usefulness makes notes interesting, not decoration.

- **Begin with a situation from the game.** The reader recognises their colony and sees why the change matters.
- **Say what the player can do now.** Then say where to turn it on, if needed.
- **Give a small example** when the change is hard to picture without one. It must match exactly how the feature works.
- **Put the important things first.** A new ability matters more than a new picture on a button.
- **Vary the beginnings.** Ten entries that all start the same way are dull.

Do not:

- praise: "incredible", "long-awaited", "powerful", "game-changing";
- use metaphors or fine phrases;
- joke, act out scenes or speak for the colonists;
- call out to the reader: "Meet the new arms", "Ready to automate?";
- use exclamation marks or emoji;
- apologise or tell how hard the work was.

## Plain language

- One thought per sentence, usually at most 20 words.
- Use words from the game: colonist, stockpile, bill, stack, map.
- Name buttons, options and devices exactly as the game does. Put buttons and options in "double quotes", and nothing else.
- Do not use words from the code: patch, tick, cache, index, refactoring.
- Explain a rare device in a few words when it first appears.

## Explain technical improvements

First say what the player will notice. Then give the reason in one simple sentence, if it helps to see the benefit. Give a number only if the files of the release contain it.

| Bad | Good |
|---|---|
| The archive visits only due items by ticker type. | Large archives slow the game down less. It used to check every stack all the time. Now it checks only those that need it, such as food that can rot. |
| Fixed the initialisation of output cells before the ship rotates. | Your gravship keeps its cargo when you save in flight, load the game and land. |
| Improved performance. | Say what became faster. If the files do not tell, write "Storage units are slightly faster". |

A change that no player can notice does not belong in the notes.

## Truth comes first

- The files of the release prove every statement. The title of a commit is only a hint.
- Check in the code of the previous release what you call removed, renamed or broken before.
- Do not promise future features and do not exaggerate.
- When something is off by default or needs another option, say so next to it.

## Warnings

Write a warning when a change, or a new option, can cost the player animals, items, buildings or a save. Say what can happen and what to do.

> The colony slaughter rules do not protect trained animals. Check the limits before you turn the rules on in a slaughterhouse.

## Links to the website

The website of the mod has live demos, a page for each device and stories about how a feature was made. A link helps when the reader wants to see more than the entry can say.

- Link a page only when it is about exactly this change. Most entries need no link.
- For a highlight, a live demo that shows the change comes first. Without one, take the page of the device.
- Add a story when it tells how this feature was made or why it works this way. Many players like to read that.
- Open a page before you link it if its description leaves a doubt. A page that still shows the old state does not help: leave it out, and name it in the corrections.
- The text stays complete without the link. Never write "see the link", because the program adds the words.

## Merge and shorten

- Put everything about one device into one entry as long as it stays clear.
- Do not say the same thing in two parts.
- Keep rare details short and put them last. Do not drop them silently: list them with a reason.
- A big release takes up to 3000 characters, an ordinary one up to 1200, a single fix up to 400.

## Example: a big release

> **Title:** Arms keep stock, belts pass through walls
>
> **Summary:** You no longer have to flood a machine with materials to keep it busy. And a belt can cross a finished base without taking down its walls.
>
> **Warning:** The colony slaughter rules do not protect trained animals. Check the limits before you turn the rules on in a slaughterhouse.
>
> **Highlights**
>
> *Stock beside a machine.* A transfer arm can keep as many items at its output as you choose. For example, it refills a stockpile to 40 of each item and stops. Choose "Keep stocked" in "Arm settings".
>
> *Belts past obstacles.* Drag a belt through a wall or under a machine, and the game plans the wall belt or tunnel for you. You still have to go around natural rock.
>
> *Archives supply construction.* Construction wagons take materials straight from an archival storage unit. Connect it in "Links".
>
> **Also new**
>
> - **Belts** can collect a full stack before sending it on.
> - **Drills** mark new chunks for hauling when "Haul chunks" is on.
>
> **Fixed**
>
> - **Gravships** keep their cargo when you save in flight, load the game and land.
> - **Colonists** no longer go hungry because their meal waits at a port they cannot reach.
>
> **Good to know**
>
> - **Arms with a limit** may stop earlier, because items on belts and in archives now count. You can turn this off in the mod settings.

This example is shortened. Real notes mention every change that players can notice.

## Example: a single fix

> **Title:** Safe gravship landings
>
> **Summary:** Your gravship no longer loses its storage units and cargo when you save in flight, load the game and land.

## Notes for developers

Only GitHub shows these notes: a grey one under an entry for players, and at the end a list of changes that no player can notice. Their readers write mods, translate this one, send code or look for the cause of a bug. Names from the code are welcome here, but the sentences stay as short and clear as those for players.

Under an entry, say what helps a programmer to understand this change:

- what caused the bug and how it is fixed now;
- which class, definition, setting or saved key is new or different, and what happens to old saves;
- what other mods must adapt to: renamed or removed names, new patches of the game;
- why something became faster, with numbers only if the files have them.

Two or three sentences are enough. An entry without anything useful for a programmer gets no note.

> - **Gravships** keep their cargo when you save in flight, load the game and land.
>
>   > `ExampleComp` turned its output with the ship before the list of output cells existed. The landing stopped with an error. The list is now filled first.

The class in this example is invented. Use only names from the files.

The list at the end holds removed code, changed tools for other mods and larger work on the inside. Do not list every file.

## Before you finish

1. Would a player who installed the mod yesterday understand it?
2. Do the first two sentences show why the update matters?
3. Is there a warning if something can be lost?
4. Do the files of the release prove every statement?
5. Is every name from the code in the notes for developers real?
6. Does every link lead to a page about this change?
7. Can a word, sentence or entry go without losing meaning?
