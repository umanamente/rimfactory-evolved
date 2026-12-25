# Keeping the Storage tab open through construction

<!-- summary: Storage settings can be changed and copied while a storage building is still a blueprint or under construction. -->

A wooden crate could already be configured before anyone built it. We selected its blueprint, opened Storage and set it to accept steel. A colonist arrived with wood for the crate. The Storage tab disappeared.

The filter had survived. We checked the object under construction and found the same single allowed item and the same Preferred priority. What we had lost was the way to change them. The commands for copying and pasting storage settings had gone as well.

RimWorld uses a blueprint to reserve the site. When materials arrive it replaces the blueprint with a frame. The frame holds the materials and records the work done so far. Finishing the job replaces the frame with the actual building. To the player these are three views of the same crate.

<!-- decision-figure: build-box.png -->

![The small wooden crate on the plan with steel allowed and Preferred priority](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/build-box.png?raw=true)
![The frame after the first delivery, with the Storage tab still open](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/build-delivery.png?raw=true)
![The frame after loading, with industrial components allowed and Critical priority](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/build-reload.png?raw=true)
![The completed crate with the settings last chosen on the frame](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/build-finish.png?raw=true)
![The first delivery of components to the finished crate](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/build-carry.png?raw=true)

*The same crate on the test map after the change. The first delivery brings construction materials. The last one brings goods for storage. Select a stage to compare the tab with the building on the map.*

We could have kept the first choice on the blueprint and applied it when construction finished. That would have worked for the steel in this example. It would also have meant that as soon as a colonist picked up the job, the player had to wait until the end of construction to correct a mistake.

There was a timing problem with waiting. As soon as a crate becomes a storage destination, a hauler can find work for it. With the usual broad filter, a colonist could already be on the way with a stack the player never intended to put there.

We made the frame editable and kept the open tab with the selection through both replacements. We also restored the copy and paste commands on the frame. We left the behaviour of a fresh selection alone. Someone clicking a finished crate usually wants to see what it contains, so the **Items** tab still opens first.

To test the handover we deliberately changed the order halfway through. The builder delivered 40 wood. On the frame we cleared steel, allowed only industrial components and raised the priority from Preferred to Critical. We saved before the crate was finished and restarted the game.

The frame still had the new settings. We checked the crate as soon as it appeared. It accepted components and rejected steel. We put four steel and six components nearby and let a colonist choose a hauling job. All six components went into the crate. The four steel stayed on the floor.

<!-- decision-figure: build-archive.png -->

![An archival storage unit with the Storage tab available on its blueprint](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/build-archive.png?raw=true)
![The storage settings of a completed digital storage unit on the test map](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/artwork/decisions/build-electric.png?raw=true)

*The same controls on two larger stores. The archival unit originally used an ordinary construction blueprint with no storage filter.*

Electric storage gave us a second opportunity to check the timing. A finished building can wait for power before it accepts its first load. We connected the stores to generators by cable and switched off the test map’s unlimited power. At **4,999 of 5,000** work units we changed the filter from steel to components.

In that run one store received power after 20 ticks and the other two after 200. All three already had the new filter when they appeared. When power arrived they could accept the components without another edit.

We also tried a failed construction attempt and a cancellation. After a failure the builder can try again with the same settings. Cancelling the order and placing another crate on that spot starts a new set of instructions.
