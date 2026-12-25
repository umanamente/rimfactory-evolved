# What a port does when its store flies away

<!-- summary: A port whose storage unit is on another map now sleeps, keeps its link and wakes when the unit returns. A flight on a real gravship also found a digital storage unit that was lost on landing. -->

With the Odyssey expansion a base can stand on a gravship, and a gravship can leave. That gave the storage code a case it had never met. A store flies to another map, and some of its ports stay on the ground.

We built the case without a ship first and moved an archival storage unit with several ports to a second map. The move could stop with an error, and the links were lost. When it went through, the output ports that stayed behind kept taking items out of a store that now stood somewhere else on the planet. A digital storage unit lost all its links in the same move.

A port that reaches a store on another map is a free teleporter between colonies. Goods normally travel between maps by caravan, by pod or on the ship itself, and each of those has a price. We decided, for the sake of balance, that a port works only with a store on its own map.

That left the link. Ending it would have been the simple answer, but then every landing would mean linking all the ports again by hand. We kept the link and let the port sleep. It moves nothing and it attracts no colonists. It shows the link sign and says: “The storage unit is too far away. The port cannot reach it.” When the port and the store are on one map again, the port wakes by itself. A link now ends only when the store is destroyed or its map is gone.

<!-- decision-figure: far-port.png -->

![The port window with a yellow line under the name of the store: The storage unit is too far away](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/artwork/decisions/far-port.png?raw=true)

*The window of a sleeping port. The full sentence was cut off here in every language, so the window has a shorter one.*

The rule had to hold in every place where goods pass between a store and something else: the pusher, the smart port, the transfer arms and the item tab of the store. We wrote the checks before the change. Of 96 checks, 49 failed on the old code.

Then we took a real ship. We put an archive with 500 stacks of jade and a digital store with 200 stacks of silver on a gravship. Each store had two ports aboard and two on the ground. The ship took off, landed on a second map a quarter turn round, and took off again. We saved the game in flight, loaded it and flew home.

<!-- decision-figure: flight-test.svg -->

![The route of the test flight: launch, a landing on a second map, a save and a load in flight, and the landing at home, where the old code lost 200 of 200 stacks](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/diagrams/decisions/flight-test.svg?raw=true)

*The test flight. The cargo is counted after each landing.*

The landing after the load stopped with an error. The digital store and the rest of the ship were lost, and with them 200 of 200 stacks of silver.

We suspected our new rule first, but the fault was older. A digital store has an output cell that the player can move around the building. When a ship lands turned, the mod turns this choice with it. It adds a quarter of the list of possible cells for every quarter turn and then takes the remainder, so that the result stays inside the list. In a game loaded during a flight, the list had not been filled yet. Its length was zero, and a remainder after division by zero stopped the landing half-way.

We now fill the list before the choice is turned. The flight passes 30 of 30 checks, and a flight to orbit and back with Save Our Ship 2 loses nothing either.

The last check is about the ports that never left. After the return each store receives three stacks of gold. Sixty ticks later some of that gold has to lie on the output port that waited on the ground.
