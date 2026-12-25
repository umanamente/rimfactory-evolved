# A licence with a year in it

<!-- summary: What the license of the mod allows, and when others may continue the mod: after it breaks and gets no update for a year. -->

We had [traced the code and the artwork](checking-the-licenses.md) we inherited, and drawn our own set of graphics. That left the question of what others would be allowed to do with the result. We wanted anyone to be able to read the code. We did not want a second copy of the mod on the Workshop a week later, with the same machines under another name.

We also knew how mods end. A new version of RimWorld comes out, something stops working and the people who could repair it have moved on. RimFactory Evolved exists because Project RimFactory Revived had a licence that let us continue it. It would have been odd to close that door behind us.

We compared a few ready-made texts with those two wishes. The GPL for the code and separate terms for the artwork would have kept the source open, but it allows a copy on the first day. [PolyForm Strict](https://polyformproject.org/licenses/strict/1.0.0) goes the other way. It does not permit changed versions or redistribution, and we would have had to add our exception to it. We found no standard licence that stays closed while a mod is looked after and opens when it is abandoned.

We wrote [our own](../../../LICENSE). It is short, with ten sections, and says in its second line that it is not an open source licence. You can read the code, play with the mod, record it, change it for yourself and send us changes. Add-ons, compatibility patches and translations are welcome without asking. Publishing a copy, or using our artwork in another work, is not allowed.

The fourth section holds the exception. We first had to say what “abandoned” means. The mod must fail to load, or its main features must fail, in a released version of RimWorld. On top of that, 365 days in a row must pass without an update. We count from the release of that RimWorld version or from our last update, whichever came later.

<!-- decision-figure: licence-year.svg -->

![Two timelines. Without an update forks are allowed on day 365. With an update on day 130 the count starts again and ends on day 495](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/licence-year.svg?raw=true)

*Two ways the count can go. An update starts the year again, even if it does not repair everything.*

Then we looked for ways around our own rule. Correcting a comma in the documentation once a year would have kept the mod closed forever. An update therefore has to change files that the game uses. We also covered our own return. If we come back after two years, the forks that already exist can stay, and no new ones can start unless the conditions are met again.

A fork made under the exception needs its own name and package ID. It has to say that it is unofficial, stay free of charge and publish its source with every release. It can use our textures inside the fork, because a factory mod without pictures of its machines would help nobody. The logo stays with the original.

We wanted repairs to be able to travel back. Whoever publishes a fork lets us take any of its changes into the official mod, and we credit them. They still own what they wrote. The fork carries the same licence, so this also holds for a fork of a fork.

Some limits came from outside. On GitHub, everyone can press the Fork button on a public repository, because [the site’s terms](https://docs.github.com/en/site-policy/github-terms/github-terms-of-service) give every user that right. Our licence says that it does not limit rights of that kind. RimWorld has [its own agreement](https://rimworldgame.com/eula/) for mods, and if the two ever disagree, RimWorld’s wins.

The older parts kept their terms. The code from Project RimFactory, Revived and RimFridge came to us under MIT, and we cannot take back a permission that somebody else gave. Their licence texts travel with the mod in a folder of their own. To see how much of the old artwork was left, we compared 495 PNG files with those in Revived, pixel by pixel. None were identical.

Part of our artwork was made with the help of image generators, and the protection of such pictures differs between countries. We did not want to claim more than we have. The licence covers artwork “to the extent that it is protected”, and says that this may not be true of every part.

The project description still had a sentence that offered our own work under MIT. We replaced it with a short summary of the new terms. The year without updates is in there too, so nobody has to read ten sections to find out what happens to the mod if we stop.
