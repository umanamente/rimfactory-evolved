# Counting the blocks after a stonecutting order

<!-- summary: Four stonecutting benches helped us distinguish a missing batch from a delayed one. Two restarts gave us a separate way to catch a batch produced twice. -->

A S.A.L. could finish a stonecutting bill and leave the output cell empty. An empty cell alone was too weak a way to reproduce the problem. We could get the same picture by disconnecting the power or leaving the chunk outside the pickup area. We needed to establish how far the old machine had got.

We set up four workbenches. Two used the general stonecutting recipe and two used recipes naming the stone. Within each pair one machine received granite and the other marble. The named recipes gave us a check that the workshop could turn both kinds of stone into blocks.

We used the earlier build to prepare a single save before any machine advanced. We marked the loose chunks for hauling so the game would preserve their individual identifiers when writing the save. The colonists waited away from the benches. Then we gave each build a copy of those same bytes.

At entry we recorded the orders, the chunks and the state of each machine. We followed every tick, including the short interval when a finished product can be inside the machine on its way to the floor. We compared the two recordings wherever either one changed.

An order still waiting for work would tell us little about a failure at the end of a recipe. A missing stack on a named recipe would mean a control bench had also failed. The original report concerned a specific combination. On a general recipe the chunk was gone, the repeat count had reached zero and there were no blocks anywhere.

| Expected result by tick +3,000 | Earlier build | Fixed build |
| --- | --- | --- |
| General recipe with granite | 0 blocks | 20 granite |
| General recipe with marble | 0 blocks | 20 marble |
| Named granite recipe | 20 granite | 20 granite |
| Named marble recipe | 20 marble | 20 marble |

We kept watching until tick +5,000. A late stack would change the diagnosis on the old build. A second stack on the fixed build would mean the machine had produced two batches from one chunk.

A separate test started with a working set of recipes. We wanted to know whether a machine could restore its progress correctly and then repeat a part of the job. We needed a record of what the same colony would have done without a restart.

We put four stonecutting stations, two pairs of databases and assemblers, and two augers on one map. We issued the initial orders once. The first process saved the colony 500 ticks later and kept running. That gave us a reference for every later checkpoint, including the work the machines should have done while the other copies were being saved and loaded.

<!-- decision-widget: restart -->

| Process | Starting point | What to check |
| --- | --- | --- |
| Uninterrupted control | Initial orders | Save at +500 and continue to +10,000 |
| First restart | Copy of +500 | Check entry and the first tick, then save at +750 |
| Second restart | Copy of +750 | Check entry and the first tick again, sample at +1,000 and continue to +10,000 |

<!-- /decision-widget -->

Each restart uses a fresh profile and the same staged package. We pause inside the load callback. If the game has already advanced one extra tick, we have lost the point at which we can separate a value restored from the save from one recalculated by the first update.

The four stonecutting orders must keep their original chunks and reservations. Four batches should give 80 blocks by tick +3,000. We expected exactly 80 again at +5,000. This time a late stack would indicate extra production.

The other machines gave us two more ways to detect a bad restart. We built the database and assembler pairs in opposite orders and checked their recipes, queues, remaining work and connections. A database might restore the right recipe and subscribe twice to later changes. We expected one connection per pair.

One auger started with 70 fuel and a guaranteed drop every 2,000 ticks. Its neighbour started empty. We followed the production times on the first and checked that the second stayed idle.

At +5,000 we issue a fresh granite order in both continuing runs. It can receive a different input identifier because it began after the split. It still has to bring production to 100 blocks by +8,000 and leave the total there through +10,000.
