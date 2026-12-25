# The meal behind the wall

<!-- summary: A hungry colonist is now sent only to a port that they can walk to and that belongs to the storage unit with the food. Bills can also take their ingredients from a closed storage unit through a port. -->

A report against the earlier mod said that one setting no longer worked. The setting lets colonists use a store they cannot walk to, as long as one of its [advanced I/O ports](smart-port-walking-cost.md) stands where they can go. We built a base that needs it. A digital store with 5 simple meals stood in a sealed room, and one of its ports stood outside the wall. A second port was nearer in a straight line, but it was walled in. A colonist with 20% food waited outside.

The colonist stayed hungry. A meal had left the store, so the search for food had found it. It had gone to the port behind the wall.

We read what the search did. It found the meals, which was right. Then it asked for the closest port on the whole map, measured in a straight line from the colonist. It did not ask whether the colonist could walk there. It did not even ask whether that port belonged to the store with the meals. The colonist could not reach the meal, and it lay on a port where nobody would come for it.

<!-- decision-figure: port-choice.svg -->

![A sealed store with two ports. The earlier search sends the meal to the nearer port behind a wall, and the new one sends it to the port the colonist can reach](https://github.com/umanamente/rfe/blob/35bdc180b209e5f9912e0575750e5a4647b43dbb/assets/diagrams/decisions/port-choice.svg?raw=true)

*The layout of the test. The nearer port wins in a straight line and loses on foot.*

We wrote the checks before the repair. The colonist had to eat, the store had to end with 4 meals, and the colonist’s food had to rise above 60%. We ran this with the store sealed and open and with the setting on and off. We ran it with the nearer port walled in and with a nearer port that belonged to another store. We added ports without power, ports with something already on them and forbidden ports, and then bills at a workbench. On the old code 79 checks passed and 11 failed.

The repair asks a different question. For each store that holds a candidate, we look for the closest port that the walker can reach and may use. The port has to be linked to that store, powered, free and not forbidden. The rule holds with the setting on or off. With it off a colonist uses only a store they could walk to anyway, and the port is just a shorter walk.

One check made us look again at who the walker is. When food is fetched for a patient, the search knows two colonists, the one who eats and the one who fetches. In our test the patient was walled in as well. The port has to suit the colonist who fetches, so the check asks that the meal waits on a port this colonist can reach.

Bills were the second half. The game looks for ingredients by itself, and it never looked into a store that a colonist cannot walk to. A bill that depended on such a store simply did not start. With the setting on, the ingredients are now found there if the cook can use one of its ports.

A recipe with two ingredients showed the next fault. We ordered pemmican, which takes rice and meat. One ingredient came out, and the job failed while the other was still in the store. Several ingredients now come through one port in turn, and the colonist waits for the next one.

We kept the two repairs apart. The one for meals applies to every colony, and the one for bills only matters with the setting on. After both, 129 checks passed and none failed.

The last group of checks interrupts the pemmican. We switch the port off while the cook is carrying the first ingredient. The job ends and does not start again, and we count 50 rice and 50 meat.
