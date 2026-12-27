# Which old reports still needed a change?

<!-- summary: We checked 36 reports from the earlier project and kept separate records for a confirmed fault, an earlier repair and a symptom we could not reproduce. -->

One report said that an I/O pusher could leave too many items on its output. We put 75 items in storage, set the limit to 20 and looked on both sides of the transfer. There were 20 on the tray and 55 inside. We took one away. The pusher topped the tray back up to 20, leaving 54 inside.

We lowered the limit to eleven. The tray held eleven and the store held 63. Together with the item we had taken away that accounted for all 75. We repeated the check on the integrated build. We kept the example as evidence for the profiles we tried. It could tell us very little about an older colony with a different combination of mods.

Another report concerned several stacks sharing a cell in digital storage. Here we found a reason for the difference. The game version we were using already revisited every item in the cell. We changed the restrictions on the second and last stacks and observed both enter and leave the hauling list. Adding a second pass in the mod would have repeated work the game was already doing.

| Outcome of the historical review | Reports |
| --- | --- |
| Corrected during that series | 22 |
| Addressed earlier in a relevant build or in the game | 4 |
| Symptom absent in the profiles checked | 6 |
| Feature request or expected behaviour | 3 |
| More detail needed to identify the failure | 1 |

For the port behind a wall we did reproduce a failure. A meal left storage, reached a tray the colonist could never reach and stayed there. We could now write a check for the exact step that failed and try the same layout after the repair.

We kept the conditions with each result. A fix seen in a local build may still be absent from a distributed package. A missing dependency can prevent a test from reaching the reported action at all. The figures describe the investigation we carried out in December, independently of the status of each report in the earlier project’s tracker.
