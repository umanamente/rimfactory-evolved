# Counting items and stacks in the storage panel

<!-- summary: The Items tab of a storage unit adds up all stacks of a kind and has pictures, categories and a search. -->

The original inventory listed each stack separately. A store holding 2,663 steel could have 36 entries for steel alone. To find out how much steel was available, the player had to add the amounts together. We also found cases where scrolling through a large store failed to show the contents as one continuous list.

We started with three layouts for the same sample inventory of 48 item types. In the first we gave each type one tile, with a picture, a name and the total quantity. Tabs along the top limited the grid to one category at a time. In the second we put all the categories on the same page and made each section collapsible.

<!-- decision-figure: inventory-tabs.png -->

![First inventory prototype with a tab bar and labelled tiles](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/inventory-tabs.png?raw=true)
![Second prototype with compact rows under collapsible headings](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/inventory-sections.png?raw=true)

*The first two prototypes. The steel in the top left takes up one tile in both. The second layout fits more types across the panel by leaving the names off the tiles.*

The third design allowed more room for details about the selected item. Four knives could share an icon and still be quite different. In the sample, the two steel knives differed in quality and condition. The other two were made from plasteel and uranium.

<!-- decision-figure: inventory-compare.png -->

![The third prototype with the four knives listed by material, quality and condition](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/inventory-compare.png?raw=true)

*The right-hand column lists the individual knives. It also shows that one of the four is forbidden.*

We combined the tabs and tiles from the first layout with the detail view from the third. A permanent column at the side took up a large part of the grid, so we moved the details below it. For a large selection, we grouped items by material and quality first. The player could then open the individual entries for a particular combination.

We considered giving every item category a tab. Other mods can add categories, and we had no way to know how many tabs a particular installation would need. We settled on seven permanent tabs, including All and Other. More specific categories go in a dropdown. An unfamiliar item can still be found under All or through a search.

<!-- decision-figure: inventory-stacks.png -->

![Combined prototype showing 96 types, the stack count on each tile and a breakdown of 24 parkas](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/inventory-stacks.png?raw=true)

*The combined prototype uses a larger sample. Of the 24 parkas, eight are made of cloth, eleven of wool and five of devilstrand. The last column gives the total for each material.*

The early tiles showed how much of an item the player owned, but storage capacity is measured in stacks. The 2,663 steel in the example takes up 36 slots. The 24 parkas take up 24 slots, one per garment. We kept the large quantity below the picture and added a small blue stack symbol and a second number in the upper right. The total at the top of the panel uses the same symbol.

<!-- decision-figure: stock-grid.png -->

![The Items tab on a digital storage unit with 429 of 768 slots occupied](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/storage/inventory.png?raw=true)
![The Gear tab with four parkas broken down by material and quality](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/storage/breakdown.png?raw=true)

*The finished panel in the game. The first view shows the inventory by type. The second shows four parkas in the equipment category, with the material and quality table below the grid.*

To check scrolling, we filled an archival storage unit with **9,992 stacks**. The first count was 728,350 items across 255 types. We checked the totals against the contents of the store and opened a list of 6,000 individual stacks. At ten rows per page, the test went through 600 pages and reached the last stack.

The panel calculates which rows fit in the visible area and draws those rows. We also checked the ends of the grid after a search with no matches and after replacing items without changing the number of stacks. A check based only on the stack count would have missed the replacement.

When we tried the panel in normal use, selecting a store still opened the old Contents view first. We made Items open automatically and kept the other tab available. The panel starts at the width of the original inventory. Dragging the right edge changes the number of columns, and the game remembers the width. A double click on the edge restores the original size.
