# Repairing a workbench while S.A.L. is using it

<!-- summary: A colonist can repair a broken workbench while a S.A.L. is using it. The unfinished job and its materials are kept. -->

A workbench in the home area had broken down. Colonists could reach it, but nobody came to repair it. Selecting a colonist and giving a direct order failed as well. We tried all 18 colonists in a copy of the colony. None could start the repair.

There was a S.A.L. Mk. II on the cell where a colonist would normally stand to operate the bench. While an assembler is working there, it reserves the bench. That prevents a colonist from starting another job at the same bench. The reservation was still in place after the breakdown.

<!-- decision-figure: repair-bench.png -->

![Two assemblers at the operator positions of their respective workbenches](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/devices/sal/bench.png?raw=true)

*Two examples of the arrangement. The yellow arrow points from the assembler towards the bench it operates. The assembler stays in place during a repair.*

We tried releasing the reservation by hand on the old build. A colonist looking for work could now find the repair. A direct order still failed, and once the bench was back in service the assembler never reclaimed it. We had to account for how the repair started and how it ended.

We changed the assembler to release a broken bench and allow both ways of starting the repair. We also made it check the bench when loading a save. In the colony where we found the problem, the breakdown had already happened. Waiting for the next breakdown would have left that bench out of service.

A repair job can still hold the bench for a short time after the game clears the breakdown. We wait for the colonist to release it. On the copied save all 18 colonists could now take the job. One picked it up without a direct order. The assembler reclaimed the bench on the next tick after the job ended. The reservations on the other 14 benches stayed in place.

<!-- decision-figure: repair-fleet.png -->

![Several assemblers facing benches in different directions on a test map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/screenshots/devices/sal/fleet.png?raw=true)

*An arrangement used to check several assemblers on the same map. Each one has its own workbench to release and reclaim.*

Neither of the two bills on the repaired bench called for another item at the time. To find out what happened to a job already in progress, we started a batch of chemfuel on a separate test map and broke the refinery while it was working.

The assembler dropped the wood on its own cell. When it looked for ingredients after the repair, it skipped the cell it occupied. The entire batch of wood was still there, but the assembler could no longer find it.

We changed what happens to the order during a breakdown. The assembler gives up the bench and keeps the order, its progress and the ingredients it has already taken. We recorded the elapsed work and the contents of the assembler at several points in the same batch.

| Game tick | Bench state | Work ticks | Wood held |
| --- | --- | --- | --- |
| 137 | Broken | 107 | 70 |
| 1,387 | Still broken | 107 | 70 |
| 1,457 | Repair job ending | 107 | 70 |
| 1,557 | Working again | 177 | 70 |

After **1,250 ticks** out of service the batch still had 107 ticks of work and all 70 units of wood. At tick 1,457 the breakdown had cleared, but the colonist still had the refinery reserved. Once the assembler took over, progress continued from 107. The batch produced 35 chemfuel.

We repeated the breakdown and repair 25 times to check for extra reservations. We also saved and reloaded during a repair at a tailoring bench. That recipe had an unfinished item of its own. The assembler kept the work already done and the original 20 units of cloth, then finished one tuque without taking another batch of cloth.
