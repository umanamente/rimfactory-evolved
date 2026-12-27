# When a farm station should send out a drone

<!-- summary: An empty field can take longer to check than a ripe one. We followed twelve searches through the queue and separated a pending result from a reason to launch. -->

A drone station could find a ripe plant in the first cell it checked. Once the last plant had been cut, it might have to examine the entire field before it could tell that there was nothing left to harvest. Several stations could finish their fields together. Our most expensive searches could start just as the last drones came home.

RimWorld can tell us whether a particular worker can take a job. That used to mean creating a drone, placing it on the map and asking the game what it could do. The station already knew enough about some empty fields to rule out that trip. We wanted to use this information and leave the final decision about a particular worker to RimWorld.

![Four stations in an early flight test](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/animations/devices/drones/bays.gif?raw=true)

*Four stations in an early flight test. The decision to create a worker takes place before the visible flight begins.*

We gave the preliminary search three possible answers. **Exhausted** means the station has finished looking and found no candidate this time. **Found** means there is a reason to try a launch. The answer that changed the timing of the station was **Pending**. The search had examined part of the field. We kept the request open and let the station check again on its shorter interval, with the drone still in its bay.

We first considered limiting each search to sixteen entries per tick. With twelve searches, that still meant up to 192 entries in a single step of the simulation. Every additional station could raise the total.

We kept the sixteen entries and put all the searches in one queue. At the start of a tick we count the waiting searches and take up to eight from the front. A search remembers where it stopped. If it has more to do, it joins the back. A finished search leaves the queue.

<!-- decision-widget: queue -->

| Game tick | Searches given a turn | Waiting |
| --- | --- | --- |
| 1 | 1–8 | 9–12 |
| 2 | 9–12, then 1–4 | 5–8 |
| 3 | 5–12 | 1–4 |

*All twelve searches still need work. After three ticks each has had two turns of up to sixteen entries each.*

<!-- /decision-widget -->

Counting the queue at the start also handles a field with only one search. It can inspect sixteen entries. It cannot use the seven spare turns to inspect another 112 before the next tick.

Finding a plant is only the first step. RimWorld still has to decide whether a particular worker can take the job. We allow up to four of those checks per tick. If a station stops asking, its old request can eventually be dropped so that it no longer holds up the next worker.

We leave emergencies and some ties between work types to RimWorld. Several stations can become ready together, so we give them successive launch ticks in arrival order. We remember just the next free tick. A station that disappears can leave a single gap. A plant can also disappear between the search and the assignment. In that case we remove the drone safely.

While testing field changes we had another opportunity to do some work early. A player can spend several minutes on pause editing growing zones. The map still redraws and the mouse still needs to respond. We could use part of a frame to prepare the grid that tells us which zone a cell belongs to. Reserving that cell and issuing a job have to wait until the colony is running again.

<details>
<summary>What can finish while the game is paused</summary>

We limited the preparation work across maps so a player with several settlements would still have a single allowance for each frame.

| Limit in the shared queue | Value |
| --- | --- |
| Entries offered per slice | 128 |
| Slices per frame, at most | 16 |
| Time checked after each slice | 250 microseconds per frame |

The two limits do different jobs. A series of cheap callbacks stops after sixteen turns even if the clock has barely advanced. An expensive callback can use up the time in one turn. We check elapsed time when a slice returns, so a single slow slice can take the frame past the target.

We also had to allow for the data changing while we rebuilt it. A callback can cancel itself or be replaced. Before moving unfinished work to the back of the queue we check that the original entry still belongs to it. Repeated requests for the same refresh share one place in line.

</details>

One way to check that boundary is to vary the length of the pause. A longer pause can leave more of the lookup ready. It must never leave the field with an extra plant.

The limit of 128 entries per tick tells us how much searching the queue permits. It tells us little about how soon the last plant will be found. In the [field trial](five-drones-one-field.md) we counted how many cells each group had planted by the same tick and then let both groups finish. The trial measured the search and the choice of destination together. It cannot tell us how much time the queue alone saved.
