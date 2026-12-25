# What a discovery letter should remember

<!-- summary: The letter about a found memorial sculpture and the Collection gallery that shows which ones are still missing. -->

We used a gold Pegasus as the third discovery in a collection of five. The machine had packed it for delivery. The player could get a letter about a Legendary work before seeing the sculpture itself on the map.

We wanted the letter to show what had just been made, how many pieces were left and the story that went with the Pegasus. We tried three windows on the same saved game.

<!-- decision-figure: editionui-first.png -->

![The first proposal with a picture, story, dedication and five thumbnails](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-first.png?raw=true)
![A smaller letter showing the picture and the count](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-short.png?raw=true)
![The short letter with its description expanded](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-details.png?raw=true)
![A gallery with materials and a list down the left side](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-gallery.png?raw=true)

*The original prototypes reopened in English. In each one the colony has made three pieces. The small letter takes two views here because its description opens on request.*

The first version had room for a large picture and the whole description. A gold line under the thumbnail marked the new discovery. A separate frame showed which piece we were reading about. We could look back at the printer and still tell which sculpture had arrived most recently.

The short version took less space on the map. It needed another click to read the part about the print layers on the Pegasus. The gallery made the other pieces easier to find. We could put the name and material beside each one, but that list took up a good part of the window whenever a letter arrived.

We kept the first layout for the letter and the third for the machine. We initially put the collection on a command button. We then moved it to a **Collection** tab beside the bills and settings above the machine’s description. That gave the player a permanent place to return to the stories, even after dismissing every letter.

<!-- decision-figure: editions-letter.png -->

![An early illustrated letter opened for a discovery](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-letter.png?raw=true)
![The short explanation shown when hovering over a discovery notification](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/thornsworth/hover.png?raw=true)
![The completed collection with the story back in the open letter](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/thornsworth/complete.png?raw=true)
![The permanent Collection tab beside Bills and Settings](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/thornsworth/collection.png?raw=true)

*The notification and the two places to read a story. These pictures come from different test colonies, so the materials and the order of discovery vary.*

We made one more change to the wording. The title and count told us very little about how we had obtained the piece. We added the machine’s name and explained that another order for a large sculpture could produce a different design. In the first revision that explanation took the place of the sculpture’s story in the open letter.

We put the instructions in the text that appears when the player points at the notification. The open letter keeps the story, the dedication and a short line of credit. The last notification directs the player back to the collection instead of suggesting another order.

We checked the difference between a letter and a collection by making a fifth sculpture and reopening the letter for the fourth. The letter still showed four of five. The machine showed five. We kept the list of discoveries at the time of each letter so that an old message would also keep its original total if more designs were added later.

<!-- decision-figure: editions-five.png -->

![The letter for A shared drawing when the last sculpture was printed](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-five.png?raw=true)
![The earlier letter for From hand to hand opened from the archive](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-archive.png?raw=true)

*The fifth discovery and the previous letter reopened afterwards. The older letter still has a question mark for A shared drawing.*

<!-- decision-figure: editionui-two.png -->

![Two series with both names visible](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-two.png?raw=true)
![Three series filling the available row](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-three.png?raw=true)
![A fourth series on the second page](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-four.png?raw=true)
![The first three series in a test catalogue of twenty-four](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-many.png?raw=true)
![The final page of the same twenty-four series](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-last.png?raw=true)
![A final page with just two tabs in the twenty-six-series test](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editionui-edge.png?raw=true)

*Test collections only. We reused drawings to check the layout. The playable collection still contains the five Thornsworth sculptures.*

We tried a separate catalogue for choosing a series and a row of tabs inside the gallery. We kept the tabs. With one series the selector disappears. Two or three fit on one row. After that the arrows move through three at a time. We used the bottom of the window for the selected collection’s progress and the count across all series.

The last check used 200 temporary series. The final page was page 67 and held two tabs. We also loaded a save from before the Collection tab existed. The five discoveries appeared without sending the player five new letters.
