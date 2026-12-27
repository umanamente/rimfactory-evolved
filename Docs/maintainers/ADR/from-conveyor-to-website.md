# From a stopped conveyor to a page on the website

<!-- summary: A belt that waits for a full batch needs an explanation in the player guide. We followed the text, its illustrations and a recording that had to keep showing an earlier build. -->

A stack is sitting on the last belt in a line. To explain it to a player we need the name of the switch that keeps a stack there, the condition that releases it and a way to tell whether the next machine can accept it. The player can check all three without opening the source.

[![A short working transfer](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/arm-straight-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/arm-straight.mp4)

*A short working transfer. The player can compare the pickup, the direction of travel and the destination with the arrangement on the map.*

The player guide starts with installation and a first production line. From there a player can look up the exact building. When we added the option to wait for a full batch, a stationary stack on a powered line acquired another explanation. The next cell might be blocked, the belt might still be collecting items, or the player might have enabled **Holding belt**. We wanted the new wording and the transfer rule in the same review.

A maintainer investigating the same stack needs a way to follow it through the handover. A port may have a request for it, a pawn may have reserved it and an arm may be ready to pick it up. We keep the description of the game systems, the tests for those transitions and the reasons for earlier decisions in the maintainer guides.

For someone working on the code with an assistant we kept a third, shorter set of pages. It points to the relevant implementation, the checks to run and the established decisions. Copying the account of how reservations work into that guide would have given us a second technical description to maintain. The release notes tell all three readers when the behaviour changed.

We gave the article on the first conveyor the identifier `device/PRF_Conveyor_Simple_I`. Moving it to a different folder leaves the identifier intact. The catalogue takes the cost and power from the building definition. We write the explanation of the wait once for the whole family and link to it from each model. The build can catch an unknown model or a missing page. A reader still has to check that the article explains the delay they see on the belt.

That gave the text a home in the mod repository. The remaining choice was where to keep the pictures and the controls a reader could use to compare them.

When we started collecting pictures for the decision articles, we considered a separate artwork repository connected to the mod as a Git submodule. That would have given the pictures a place of their own. The collection soon included original studies, comparison films, scripts for rendering them and the page controls needed to inspect the results.

A website release needed those pieces together. We brought the existing site and its Git history into the promo project. An edit to a comparison panel can now be reviewed with its pictures and the tool that prepares them. Someone building the mod can still do so without checking out the film library.

<details>
<summary>What we keep with the site</summary>

| Material | Home in the site project |
| --- | --- |
| Page layouts, navigation and search | website |
| Illustrations, recordings and original studies | assets |
| Editable source projects and repeatable setups | projects and scenarios |
| Importers and conversion scripts | tools |
| Front page, site guide and channel-specific material | content and publications |

![Three stages of the auger illustration · 1](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-study.png?raw=true)
![Three stages of the auger illustration · 2](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-case.png?raw=true)
![Three stages of the auger illustration · 3](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-final.png?raw=true)

*Three stages of the auger illustration. The early drawing and the empty housing remain useful to the article after the finished drill has entered the game.*

[![A film the site can show with the article](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/auger-comparison-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/auger-comparison.mp4)

*A film the site can show with the article. The text explaining the choice of model still comes from the mod.*

</details>

The site importer reads a specific Git revision of the mod. It gets the Markdown, device data, textures and shaders together. For a decision article it checks the index, takes the description from the summary and uses the first picture as the cover. The site can add a comparison control to the page while GitHub displays the same explanation with ordinary pictures.

The earlier belt recording gave us a reason to keep track of which picture or film a particular article used. At high game speed, the markings appeared to skip ahead. Replacing the old recording everywhere with a smoother one would have removed the behaviour the article was trying to explain.

[![The two builds recorded again for comparison](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/belt-comparison-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/belt-comparison.mp4)

*The two builds recorded again for comparison. Watch the blue chevrons at the highest game speed. Both sides belong to this particular account of the change.*

We kept the decision to record a replacement separate from publishing a new version of the site. A change to the movement of the arm might justify another close-up with the same camera and starting conditions. A smaller video for the web can be encoded from a saved recording. A historical comparison can keep referring to both of its original files.

We originally considered selecting individual pictures and films for publication on a local machine. The site build now takes the selected originals from Git, prepares web copies and can publish the checked result automatically. An illustration pinned to a particular commit still shows the edition chosen for that article.

The guide page can keep the same address as the belt changes. A permanent address for the latest edition of each individual picture is a separate goal. For the [comparison of moving belts](drawing-belts.md) the most useful address is the one that keeps the old drawing available.
