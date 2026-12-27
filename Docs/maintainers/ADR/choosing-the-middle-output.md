# Choosing the middle of a machine with two outputs

<!-- summary: A map click identifies one particular cell. A choice on a shared diagram has to make sense beside every selected building. -->

Suppose we put a conveyor next to the middle of a three-cell machine and a storage port next to the left end. We click the middle cell because we want the products on the belt. A rule that always favoured a nearby port would send everything to storage. The preview could show the wrong destination even with both receivers working perfectly.

We started with the exact cell the player chose. When editing several machines together we also needed a way to describe that choice on a different footprint. The cell just outside a small building can lie inside a larger one. Counting two cells from the left gives quite different results on a side two cells wide and one three cells wide.

We described a position by its side and its distance along that side. We gave the two ends the values −1 and +1. The middle is zero. A side just one cell wide has a single position at zero. Each corner has its own direction, so extending a side leaves the corners distinct.

A two-cell side has no cell at zero. Both positions are equally close. This was a useful place to take the neighbouring equipment into account.

<!-- decision-widget: output -->

| Width of the marked side | Request for the middle |
| --- | --- |
| One cell | There is a single possible output. |
| Two cells | Both positions are equally close. A receiver on one of them wins the tie. |
| Three cells | The centre position wins even if there is a receiver at one end. |

<!-- /decision-widget -->


We compare distances first. When two positions are equally close we prefer a usable receiver. If the choices are still equivalent, keeping the current output can save an unnecessary change. That lets a machine take a hint from its surroundings while preserving an exact choice when the player has made one.

We also had to decide what should happen when a machine turns. A mark on the north side of the map stays north. A mark relative to the machine turns with it. After a quarter turn the two dimensions of a rectangular machine exchange places. We account for that before comparing the positions along the new side.

The preview can now mark an actual map cell beside each machine. That cell is also what the [cooker display](cooker-output-direction.md) needs to aim the picture of a finished meal. The point where the picture starts on the glass is a separate calculation.
