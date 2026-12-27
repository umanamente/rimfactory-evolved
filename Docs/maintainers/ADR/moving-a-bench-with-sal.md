# Moving a workbench with its S.A.L. attached

<!-- summary: Removing the bench releases its operator and normally leaves two separate packages ready to install. -->

We first treated a S.A.L. as a permanent worker at the interaction cell of a bench. While it was operating the bench, a colonist had to leave the bills alone. The same reservation became a problem when we wanted to rearrange a workshop. A job to take the bench away needed access to the building the assembler was keeping for itself.

![The arrow on each S.A.L](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/screenshots/devices/sal/bench.png?raw=true)

*The arrow on each S.A.L. points to its workbench. The two buildings occupy different cells and can be installed separately.*

We could have left the assembler standing whenever a bench moved. That would have made the move possible, but the player would still have to find the operator, give it a second order and clear its old cell. We decided to pack the operator as part of removing its bench. Each building remains an item in its own right. The player can choose where to install each one and which way the S.A.L. should face in the new layout.

The timing matters. A colonist may still be walking across the map when the order is cancelled. We keep other workers off the bills during that interval. When the bench leaves the map grid, the assembler releases it. A job still in progress has to be unwound. A batch that has already finished belongs to the output queue and must survive the change.

<!-- decision-widget: choices -->

**Uninstall · Pack both buildings**

After the bench becomes a package, the attached S.A.L. can be packed too.

**Deconstruct · Keep the operator**

Dismantling the bench can leave materials on the floor. The assembler can still be packed unless it has its own demolition order.

**Repair · Leave the pair in place**

A repair only needs temporary access. The operator can reclaim the same bench afterwards.

*What happens at the old interaction cell depends on the removal order.*

<!-- /decision-widget -->

We also had to handle two workers arriving for separate moves. If a worker has already claimed the assembler for hauling, that worker finishes the job. If the first package or returned ingredients fill the last free cell, the map keeps the unplaced item until it can be put down.
