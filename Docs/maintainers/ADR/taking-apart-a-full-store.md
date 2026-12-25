# Taking apart a store that is not empty

<!-- summary: A storage unit ordered for deconstruction now waits while something is inside. The player chooses whether to wait, unload around it or destroy the contents, and the game never stops. -->

We put 440 stacks into a digital storage unit and ordered its deconstruction. A colonist finished the work. The building was gone, and so were all 440 stacks. The archival and the refrigerated units behaved the same way. Packing a unit for a move was a little kinder. With 1,000 stacks inside, the game stood still for 385 milliseconds and 507 stacks landed on the ground. The game’s own search for a free cell ends about 13 cells from the building, and whatever found no place was lost.

Our first rule was that an order to deconstruct, pack or move a store waits while something is inside. The store takes nothing new, and its ports go on carrying things out. In the test an output port carried away 300 of 300 stacks while the order waited. Only then did the colonist come.

Waiting could not be the only answer. A store with 3,412 stacks and no output port would wait for ever. We had to ask what should happen to the contents, and we did not want a window that stops the game. We put a pause sign on the building. A card opens when the pointer rests on the sign, and a click pins it. The game runs the whole time.

<!-- decision-figure: clearing-choice.png -->

![An archival storage unit with a yellow pause sign and a card with four answers](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/artwork/decisions/clearing-choice.png?raw=true)

*The sign on the store and the card it opens. Waiting is chosen from the start.*

The card has four answers. “Wait until empty” is the one already in force. “Unload around it” puts the items on the ground little by little. “Destroy contents” asks once more and repeats the number of stacks in the question. “Cancel deconstruction” keeps the store and everything in it. One alert at the edge of the screen speaks for all such stores.

The second answer had to cope with the largest store we have. An archival storage unit holds up to 10,000 stacks. When it is taken apart, every one of them has to go somewhere. With one stack to a cell they need a circle with a radius of at least 57 cells, which is about a sixth of a standard map of 250 by 250 cells.

<!-- decision-widget: widget-1 -->

Two things changed after the first prototype. The sign became yellow, the colour that [our machines already use](machine-warning-signals.md) when they have no ingredients. The second fault was in the card. When the pointer moved over “Unload around it”, a few lines of detail appeared below it and every button underneath slid down. Nothing in a card should move because the pointer passed over it. We moved the details inside the button, where they are always visible. We also lay the card out for its longest state in the current language. We checked the result in English, Russian and German, in a large and a small window.

The details say what unloading will do before it starts. For the store in the picture they read “Covers about 35 cells around”, then “183 under a roof” in green and “3,229 outdoors, may deteriorate” in yellow. While the pointer is on the button, the same cells are marked on the map in the same colours. The search behind this preview may use one millisecond per frame while the card is open.

<!-- decision-figure: clearing-area.jpg -->

![The map around the store with a wide yellow circle and a small green rectangle under a roof](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/artwork/decisions/clearing-area.jpg?raw=true)

*Where 3,412 stacks would go. The green cells are under a roof.*

The game’s search was of no use to us beyond 13 cells, so we wrote our own. It walks outwards from the building and takes the nearest cells first, but only cells a colonist can walk to. It leaves out stockpiles and growing zones, doors, water, belts, planned buildings and the cells where machines take or deliver their goods. Every stack gets a cell of its own. We do not merge stacks on the way out, so quality and hit points survive. In the tests every tenth stack had a quality and damage of its own, and we compared each one afterwards.

The 385 milliseconds had come from doing everything in one tick. We now move 4 stacks per tick, and all stores on a map share that portion. We chose a number of stacks and not a time limit, so that the simulation gives the same result on every computer. A full store of 10,000 stacks is empty after 2,500 ticks, which is one hour of game time. With 10,000 stacks inside, the longest tick took 1.9 milliseconds while unloading and 1.6 while destroying. Waiting costs less than 0.3.

If there is no room, the rest stays inside and the store tries again later. We closed a store into a room of 7 by 7 cells. The floor filled up and 20 stacks stayed in the building. When we opened a way out, the unloading went on by itself.

<!-- decision-figure: clearing-unload.png -->

![The card during unloading with a progress bar and 2,416 stacks left](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/artwork/decisions/clearing-unload.png?raw=true)

*While a store unloads, its sign becomes an arrow. Stopping leaves the items that are already outside where they are.*

Not every loss begins with an order. A store can burn, be blown up or be removed by another mod in one instant. The contents then become a pile that is saved with the map and laid out in the same portions. A digital store with 700 stacks that vanished at once still costs one step of 70 to 95 milliseconds, where the old code needed about 375. A flight is the exception. On a ship the contents stay in the building, and [the ports wait for it](when-the-store-flies-away.md).

The last rule concerns the answer “Destroy contents”. Once a store is empty, its answer returns to “Wait until empty”. A stack that arrives late must not share the fate of the others without a new answer.
