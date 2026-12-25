# What happened when we gave a colonist two portals

<!-- summary: An experiment with portals for colonists, and why the smart ports of the mod do not work that way. -->

A smart port could be within a few steps of a builder while the steel in its store was on the other side of a wall. If the game ruled out the steel while looking for work, we never got a chance to offer the builder the shorter trip.

We tried an experiment in a separate test mod. We put two beacons 15 cells apart and gave the trip from one beacon to the other a cost of zero. A colonist still had to walk to the first beacon and from the second one to the destination.

We cleared a strip of ground, put five steel two cells in front of the colonist and marked a place for it twenty cells beyond the pile. We let the game assign the work. A forced movement order would only have told us whether the colonist could use a route we had already chosen.

<!-- decision-figure: beacon-test.svg -->

![A pair of test beacons between the steel and its destination](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/beacon-test.svg?raw=true)

*Test map reconstructed from the coordinates and job records. Green shows the trip to the steel and yellow shows the trip with it. The times include the wait for a job. The two runs used different colonists.*

With the beacons off, Dolores took 365 ticks to deliver the steel in the run with Evolved loaded. With them on, she finished in 150. Once she had picked up the steel, the game scored the remaining walk at 300 and the two shorter walks at 75. We checked the job on both sides of the jump. She was still carrying the same five steel on the same hauling job.

We moved the destination to a cell just beyond the first beacon and two cells to the north. The scores were now 55 on foot and 250 through the pair. She walked straight there.

For the next check we built a room around the far beacon and left out the door. With the pair disabled the game offered no hauling job during the 300 ticks we allowed. We turned the pair back on. The game offered the job again and the colonist delivered the steel inside.

Then we put the steel inside the room and a wall blueprint outside. The builder needed two crossings, one empty and one carrying steel. In an early run the builder went through empty and started **building the roof**.

The room had generated an ordinary roofing order. We had changed which cells the game considered reachable, so the builder could use the shortcut for that order too. We marked the room as a no-roof area for the delivery tests. In the two final runs we counted sixteen crossings. All sixteen kept the original job.

<!-- decision-figure: duplex-link.png -->

![A smart port linked to a digital storage unit in the workshop](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/interfaces/storage/link-storage.png?raw=true)

*The connection we kept in Evolved. The workshop can draw goods from the selected store. The link gives a colonist no way through the wall.*

For a storage port we wanted a much narrower rule. A builder collecting steel could use a link to the store holding that steel. A builder going to work on the roof should follow the ordinary walking routes. We also wanted an unsuccessful port lookup to leave the original trip available whenever the colonist could make it.

We left the beacons in the test mod. We kept the game’s movement rules and worked on [choosing a pickup point](smart-port-walking-cost.md) for the goods instead. That leaves a limitation. A reachable port by itself cannot guarantee that every kind of job will discover a stack inside a sealed store. The successful delivery through the wall was a result of the portal experiment.
