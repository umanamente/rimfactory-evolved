# Matching a storage unit to its ports by colour

<!-- summary: The colored strip of an I/O port matches its storage unit. How digital, archival and refrigerated storage show how full they are. -->

We started by working out how to show the fill level of three storage units. A digital unit had four horizontal cassettes and a counter. We considered using cassettes on the other two as well, but that would have made the three buildings difficult to distinguish when they were full.

For the archive, we wanted to show that the contents had been digitised. We replaced the cassettes with a grid of pixels that lights up as the archive fills. For refrigerated storage we used eight blocks behind glass. We added frost, icicles and a light around the edge so that an empty unit would still look refrigerated.

<!-- decision-figure: store-Digital.png -->

![Digital unit with four coloured cassettes](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/store-Digital.png?raw=true)
![Archive with a blue grid of pixels](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/store-Archive.png?raw=true)
![Refrigerated unit with eight blocks behind frosted glass](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/store-Refrigerated.png?raw=true)

*The three construction icons. Each uses a partly filled unit so the shape of the display is visible.*

We tried several colours for the archive pixels and chose blue as the default. We also wanted to be able to distinguish two archives in the same workshop, so we kept the other colours as options. We extended the idea to the cassettes and refrigerated blocks.

<!-- decision-figure: styles.png -->

![Digital, archive and refrigerated storage at three different fill levels](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/devices/storage/styles.png?raw=true)

*The three units in the game. The rows show empty, partly filled and full storage. The pixel grid uses one colour, while each cassette and each refrigerated block can have its own.*

Our first editor let the player choose a colour for every position. That was useful for making a pattern, but identifying a single refrigerated unit by colour could take eight separate changes.

We made a palette of **nine colours** the default. Choosing one applies it to the whole display, including empty positions. The same command works on several selected buildings. We kept the individual settings in an optional editor, where players can enter RGB values and copy a design to another unit of the same type.

The next question was how much of that design to repeat on a port. A port occupies one cell and has to show the item it holds. It also needs to show whether it accepts items or supplies them. We tried using the light inside the opening for direction, with violet for input and blue for output. That left the narrow strip along the front free to identify the storage unit.

<!-- decision-figure: port-bands.gif -->

![An early port test with different colours in the wells and on the front strips](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/decisions/port-bands.gif?raw=true)

*The first version with separate colours for direction and storage. The two round ports on the left have different lights inside the opening and the same strip along the front.*

Once the port held an item, the light behind it could obscure part of the item. We compared the loaded ports against a dark background and checked the result in closely spaced rows. On ordinary ports we now fade the light as the item arrives. The strip stays visible.

<!-- decision-figure: dark-ports.png -->

![Different items against the dark openings of the ports](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/historical/storage/dark-ports.png?raw=true)
![The same types of cargo seen in three densely packed rows](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/historical/storage/round-ports.png?raw=true)

*Two tests at map scale. The empty ports at the ends of the rows show how much space the item occupies once it has come up through the opening.*

A multicoloured unit still needs to supply a single colour to the strip. We use the top cassette, the archive pixel colour or the upper-left refrigerated block. An empty position keeps its colour. Taking the last stack out of storage therefore leaves the strip unchanged.

<!-- decision-figure: link-storage.png -->

![An advanced port linked to a digital storage unit in the workshop](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/storage/link-storage.png?raw=true)

*The link selection window. Changing the linked storage unit also changes the strip on the port, even while the game is paused.*

The standard port, advanced port and pusher all read the colour directly from the linked unit. We treated the refrigerated port separately. Its glass and blue lighting identify it as a freezer, and it has no separate strip for the storage link.

<!-- decision-figure: port-cycle.gif -->

![Refrigerated port receiving and releasing cargo under frosted glass](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/animations/devices/storage/port-cycle.gif?raw=true)

*The refrigerated port. The glass and the cold light remain visible as the contents change.*
