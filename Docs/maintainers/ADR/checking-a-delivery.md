# How we checked that a colonist chose the delivery

<!-- summary: We disconnected a port during two trips. The quantities at the end could look right even if RimWorld had quietly replaced both jobs. -->

We put eight jade on one side of a workshop and nine uranium on the other. Two colonists were free to haul. There was a working port between them and the digital store. We wanted to know what would happen if we disconnected the port while both workers were on their way.

We could assign a load to each worker. That gives us close control of the moment two jobs compete for space. It also makes one of the decisions we want to observe. Would the game itself give two different loads to two available colonists and find a separate destination for each?

To find out, we needed control over the workshop while leaving the workers free to choose. A saved colony from a player could show us where the machines stood. Letting it run while we set up power, working hours and stock would change the very conditions we were trying to reproduce.

We gave the test runner a private copy of the game and a fresh profile for each run. The profile holds its own mod list, settings, logs and saves. The machine tests load the staged build and a small observer that can record what the game does. The observer stays in the test installation.

We check the running process before preparing the map. This grew out of a practical problem with comparing builds. A successful compilation tells us what we produced. The assembly path and the hash of the file loaded by RimWorld tell us which copy actually ran. We check the profile, version and active mod order at the same point.

The delivery scenario prepares an empty test area. It replaces the workers and stock, connects the generators and waits until the grid has power. Then it supplies the first items.

We set the colonists’ working hours and allowed areas and waited for RimWorld to choose. Before we disconnected anything, both workers had to be carrying a stack towards the port on jobs they had found through ordinary work selection.

We checked that the two workers had reserved different destination cells. We disconnected the port and watched both jobs. A new job could bring the same stack to the same place, so the test followed the original job numbers and reservations through the interruption.

The eight jade and nine uranium had to arrive directly at the store. The disconnected port should receive neither transfer. We then reconnected it and supplied five silver. A fresh job had to take that load through the restored port exactly once.

We also count the goods on every tick. A reservation can refer to a stack in a worker’s hands. Adding both to the total would count the same material twice. When a stack moves we look for the place that physically holds it, including the brief interval when a machine has taken it inside.

A cooker let us test the same counting rule with a much smaller stock. We connected two ports to a store containing six rice. Each port offered access to all six. The recipe needed ten. A search that added the amounts visible through the ports would find twelve.

<!-- decision-widget: rice -->

| Step | Seen at A | Seen at B | Rice actually in store |
| --- | --- | --- | --- |
| Start | 6 | 6 | 6 |
| Add seven | 13 | 13 | 13 |
| Cook once | 3 | 3 | 3 |

<!-- /decision-widget -->

We left the cooker for 600 ticks. It had to leave the six rice alone. We supplied seven more and waited for the order to take ten. A colonist then had to choose the finished meal and carry it to a separate stockpile. After another 600 ticks we expected one meal, three rice and no second order.

<details>
<summary>Why a screenshot and a restart use different starting points</summary>

When comparing pictures we fix the map, light, weather, camera and starting stock. We can advance a paused demonstration by explicit ticks to capture the same machine state after changing a drawing.

For a reload we give a fresh process a copy of a saved checkpoint. Recreating the machines by hand would bypass the part of the game we want to observe. The [stonecutting test](counting-stone-blocks.md) uses both a continuous run and two restarts to check that distinction.

</details>

A normal process exit still leaves one question. Did the scenario reach its last check? The report requires the expected observations and end marker and records the loaded files alongside the log.

A small test can check how the store lists its contents. A timed run can measure the cost of that search. To establish who took the meal and whether a trip survived the loss of the port, we kept the jobs and their reservations in the record alongside the counts.
