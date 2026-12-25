# One copy of each design across the whole save

<!-- summary: Each of the five memorial sculptures exists only once in a save, and the collection remembers it even when it is lost or sold. -->

We put two art machines on the same test map and gave them orders for large sculptures. The first nine Masterworks were ordinary sculptures. On order 724 the first machine printed a marble model of itself. Forty orders later the same machine produced a jade Pegasus.

The second machine had made neither of those designs. If each machine kept its own list, it could still have made another printer or another Pegasus. The same problem would arise with a new machine in a second settlement.

We wanted the collection to record which pieces had ever been made in that world. We moved that decision up to the saved game. Each printer consults the same list before it can award a [Legendary memorial](legendary-masterworks.md).

We recorded the order number, the number of Masterworks so far and which machine finished each piece. We accelerated the test by calling the production step directly. The order numbers count completed recipes. They do not measure how long colonists took to supply the machines.

<!-- decision-widget: widget-1 -->

The machine checks the chance of printing a memorial once. If it succeeds, it picks from the designs still available. With five left, each design has a one in five chance of being selected after a success. With just one left, the successful roll always gives the missing piece. Drawing from all five and discarding duplicates would have made the last piece five times as hard to find as the first.

There are two numbers we need to keep after a discovery. One identifies the design. The other identifies the particular sculpture that received it. The marble printer in the first run was item 6,464. The record for **3D printing** tells us that the design has been issued. The item number tells us which of the large marble sculptures on the map should look like a printer.

<!-- decision-figure: editions-open.png -->

![The collection open with a gold Pegasus selected](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-open.png?raw=true)
![Jump to sculpture selecting the packaged Pegasus on the map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-jump.png?raw=true)

*In a separate interface test we packed a gold Pegasus. Jump to sculpture selected its crate. Installing it again keeps the same sculpture inside.*

We tried two different ways of removing a sculpture from the floor. We packed the jade Pegasus and destroyed the marble printer. The first piece still existed inside a crate. The second was gone. A search of the installed sculptures would have missed both of them.

We let the machines finish another 1,000 orders. They made 22 Masterworks and no replacements. We saved, closed the game and loaded the map again. The four surviving pieces kept their drawings and titles. The next 1,000 orders gave us another 18 Masterworks. Neither design came up again.

<!-- decision-figure: editions-lost.png -->

![Archived discovery of One more circuit after the marble sculpture was destroyed](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-lost.png?raw=true)
![The third letter still offers a way to reach the packed Pegasus](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-packed.png?raw=true)
![The collection after all five designs had been printed, with four originals left](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/editions-found.png?raw=true)

*In this test the first piece was a marble conveyor. Its archived letter still shows one of five. The third letter has a button for finding the packed Pegasus. The live collection counts all five discoveries.*

The collection window needed one more detail. Once an object was gone, the game could no longer tell us what it was made of. We began saving the material and both colours with the record. For an older record we can recover them from the original if it still exists. If it was already lost, we show a neutral drawing and leave the material unspecified.

This also means that selling a piece or taking it away from the settlement leaves its place in the collection filled. The [three buildable steles](thornsworth-prints.md) use separate construction orders and never take a place on that list.
