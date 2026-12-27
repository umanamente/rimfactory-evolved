# Why we started RimFactory Evolved

<!-- summary: We had a small storage fix and three more changes under review. The question was how to let another person check the results in a running colony. -->

Our first proposal to Project RimFactory Revived added seven lines and removed two in the storage class. It dealt with a crash that could occur when a delivery filled the last slot of a digital store. The order of two checks mattered. If the store counted the delivery first, it could decide there was no room to take the stack off the input tray. The same stack was then available for withdrawal while it was still waiting to go in.

We checked the free slot before counting the arrival. We also checked that the requested stack was still in storage when the output port came to collect it. We submitted the change as #957. The maintainer could not reproduce the crash and asked for logs and a way to establish whether it depended on other mods.

[![A later test in Evolved with several deliveries through a shared port](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/duplex-both-frame.jpg?raw=true)](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/videos/decisions/duplex-both.mp4)

*A later test in Evolved with several deliveries through a shared port. The original report involved two ports and one stack.*

In the next two hours we submitted three more proposals. Their reviews raised questions about what someone else could verify from the files we had sent.

<!-- decision-widget: choices -->

**#958 · Tests · Reading definitions outside the game**

A separate XML reader could check the structure of the files. The maintainer wanted to know what that established about loading the same definitions in RimWorld.

**#959 · Drones · Measuring a search**

The change touched 60 files. A faster search on a shared build server left open how quickly the drones could finish a field in a colony.

**#960 · Languages · Reviewing translations**

The submission covered six languages and 379 files. The maintainer raised concerns about its size and our use of a language model for translation.

*The three later submissions on 14 December 2026, in order of submission.*

<!-- /decision-widget -->

Those three proposals closed on 14 December. The storage change remained open as a draft. We could have divided the work into smaller submissions and waited for each review. We also wanted to develop new machines and to release the tests for them alongside the changes. We decided that day to maintain our own version, starting from Revived 3.0.0. We called it RimFactory Evolved.

The request for a repeatable storage case influenced our later migration tests. We used Revived to save a colony with 767 of 768 slots occupied, two carriers, a reserved destination and eight jade in transit. We cut power before saving. Another run could now start from the same instant, restore power and count the goods as they moved.

We asked for the original storage proposal to be closed on 24 December. The [project history](https://umanamente.github.io/rfe/history/) records where these submissions fit into the development of Revived.
