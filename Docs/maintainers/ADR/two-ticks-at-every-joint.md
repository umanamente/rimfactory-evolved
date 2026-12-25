# Two ticks at every joint

<!-- summary: Items on belts now move evenly from cell to cell and turn in a curve on turntables. They used to stop for a moment at every joint. -->

We had already made the [belts cheap to draw](drawing-five-thousand-belts.md) and the [chevrons readable at high speed](conveyor-animation-speed.md). The goods still did not move evenly. When we followed one stack along the fastest conveyor, it stopped for a moment at the end of each tile and set off again.

We built a test track in the game and saved the drawn position of each load on every tick. On a Mk.III belt a stack takes 13 ticks to cross one cell. The picture moved it by 0.09 cells per tick, so it was there after a little more than eleven. For the last two ticks it had nowhere to go.

<!-- decision-figure: handoff-ticks.svg -->

![Movement per tick over three cells. The earlier version almost stops for two ticks before each handoff, and the revised version moves by the same amount in every tick](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/handoff-ticks.svg?raw=true)

*How far one load moved in each tick on a Mk.III belt. The dashed lines mark the ticks on which the simulation passed it to the next belt.*

The simulation and the picture had different ideas about what a belt does. In the simulation, a stack belongs to one belt at a time. The belt works for a set number of ticks, finishes its job, waits one more tick and hands the stack over. Everything in between is drawn by the graphics card, which slides the stack along. It had been told the speed of the belt. Nobody had told it about the wait.

The slowest belt lost about the same two ticks, but it needs 35 for a cell. There the pause was easy to miss. The better the belt, the more often its cargo stopped.

We could have shortened the simulation’s work to match the picture. That would have changed how much every existing line delivers. We left the belts alone and changed what the picture aims for.

The tick of the handoff is known as soon as a stack arrives. The belt now passes that tick to the graphics card, together with the speed at which the stack came in. The card spreads the movement over the whole time. On the fastest belt that makes 0.077 cells per tick, slightly slower than before, and the stack crosses the border exactly when the next belt takes over.

<!-- decision-figure: handoff-flow.mp4 -->

[![The same loads on three belts before and after the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/handoff-flow-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/handoff-flow.mp4)

*The same scene in both builds, slowed down four times. Follow a load on the blue belt, the second one from the top.*

A plan made in advance needs an answer for the times when things go differently. If the simulation is late with a handoff, the stack keeps rolling and slows down. It goes at most a tenth of a cell past the border, and the next belt picks it up from there.

A queue was harder. The next cell may still be occupied when the stack is due to leave. Sometimes the belt can tell early. The stack then brakes and waits a third of the way along its own cell. Sometimes it finds out at the last moment. In that case the stack rolls out softly and drifts back to its waiting place at about a third of the belt’s speed. As soon as the cell ahead is free, it leaves from wherever it happens to be.

<!-- decision-figure: handoff-queue.mp4 -->

[![Belts with queued loads in front of a full storage unit before and after the change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/handoff-queue-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/videos/decisions/handoff-queue.mp4)

*Queues at normal speed. The brown sections are blocked. In the lower half the loads slow down and settle back.*

Our first version still had a short jerk when a handoff came late. We softened the braking and filmed the scene again with both builds, using the same loads and the same starting tick.

The change reached two neighbours. On a [turntable](one-turntable.md), a stack used to stop in the centre before it left through another side. It now follows a curve and picks up speed in the new direction while the old movement fades. The magnetic hopper lifts goods off a passing belt, so its beam had to learn the new path too. Otherwise it would have reached for the place where the stack used to be.

The description of each moving stack grew from six groups of four numbers to seven. We write it when the stack gets a new goal. Between two goals the processor does nothing for it, just as before. A stack still needs 13 ticks for a cell on the fastest belt and 35 on the slowest. It now spends all of them moving.
