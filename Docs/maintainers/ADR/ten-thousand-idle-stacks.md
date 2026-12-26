# Ten thousand stacks that nobody touches

<!-- summary: The archival storage unit no longer visits every stored stack on every tick. Each item is visited only when it has something to do, and a full archive of steel now costs almost nothing. -->

The archival storage unit holds exactly 10,000 stacks. We had once [filled one with 9,992](inventory-by-item.md) to test a scrolling list. The unit came to the earlier mod in September 2022, and it was added for speed. A digital store keeps its items on the map, where the game looks after every one of them. The archive takes them off the map and keeps them in a container of its own.

We read the game’s code to see how much that saves, and it was less than we had assumed. On every tick the game tells each building with a container to tick its contents, and the container visits every stack it holds. A stack of steel has nothing to do on a tick. It was visited all the same, together with the 9,999 others, sixty times a second.

Before changing anything we measured. The first numbers floated. In one run an empty archive cost 0.16 milliseconds per tick, a full one 0.30 with steel and 0.49 with food, and the next run gave other numbers. We changed the method. The old and the new code ran in turns, five times each, and we took the median. We counted only the archive and its ports.

One idea was on the table from the start. Raw materials such as steel are all alike. An archive could keep them as lines in a ledger, a kind and an amount, with no items at all. That would be fast, and it would change the format of the save. We agreed to keep the container and the save, and to come back to the ledger only if the measurements asked for it.

The game has a switch for our case. A building can say that its contents are not to be ticked, and from then on the visits are its own business. We turned the switch and sorted everything in the archive into four lists, by what the game would have done with each item. Items that never tick are never visited. Items with work on every tick are visited on every tick, and so are items that hold other things. Items on the rare schedule are visited every 250 ticks, and those on the long one every 2,000.

The difficult part was to change nothing else. Food has to spoil as fast as it does on the floor, and an egg has to hatch on the same tick as before. The game spreads the rare and the long ticks over time with an offset that it derives from each item. We use the same offset, so every item is visited at the moment it would have been visited anyway.

We wrote 45 checks first. For 4,100 ticks they compare every tick call in the archive with a plain container that holds the same things, with power and without. They follow rot before and after a save, a hatching egg, a corpse and containers inside containers. Then they make 3,000 random changes and compare again. The 43 checks that describe behaviour pass on the old code as well, so the new code is held to what the old one did.

<!-- decision-figure: archive-tick.svg -->

![Milliseconds per tick for a full archive before and after the change. Steel falls from 0.123 to 0.0007, food from 0.161 to 0.055 and a mix with eggs from 0.320 to 0.156](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/diagrams/decisions/archive-tick.svg?raw=true)

*An archive with 10,000 stacks. Each bar is the median of five runs.*

The lists have to stay true. The container reports every stack that enters or leaves. If something changes the contents without a report, the count no longer matches and the lists are built again. They are also built after loading, because they are not saved. The save has no new entry.

Ports and deliveries look for a kind of item, so we keep an index by kind beside the lists. Delivering a short stack went from 0.082 to 0.024 milliseconds. The ports take the same stacks as before. The trade list did not become faster, and we left it alone.

The order matters when a machine will accept more than one material. Suppose the store received a stack of steel, then wood, then a second stack of steel. A request for steel alone can go straight to the first and third stacks. If the machine accepts either material, visiting all the steel first would put the last stack ahead of the wood. We check the filter once per material and use the original order whenever several kinds qualify.

We also tried taking a stack out and putting a replacement in before the next tick. A second port had to see the replacement immediately. Waiting until the next tick to refresh the list would have offered it a stack that had already left.

With steel at 0.0007 milliseconds we did not need the ledger. The mix with eggs only halved, and we know why. A fertilised egg has work on every tick, and every stack of them is still visited sixty times a second.
