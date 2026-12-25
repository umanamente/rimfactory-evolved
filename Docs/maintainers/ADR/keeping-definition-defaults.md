# Why two settings produced the same key

<!-- summary: How a mix-up of saved default values was found when switching between the full factory and Lite mode. For programmers. -->

When we switched from the full factory to Lite mode, the game changed the costs of sixteen definitions in our test. Switching back meant putting the original lists of ingredients back. The settings code also needed to remember research requirements and the facilities each project used.

The class that kept these values was called `DefChangeTracker`. We had decided to replace it during the [licence review](checking-the-licenses.md). Before changing it we wrote five tests against the existing assembly. Three passed. The other two failed with names short enough to check by hand.

We stored the value 1 for property `c` on a definition called `a_b`. We then stored 2 for property `b_c` on a definition called `a`. Reading the first value back gave us 2.

<!-- decision-figure: default-keys.svg -->

![How two different pairs became a single key in the original tracker](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/default-keys.svg?raw=true)

*The actual names and values from the test. Switch between the two versions to follow the writes and the first lookup.*

The old tracker joined the two names with an underscore. Both pairs produced `a_b_c`. By the time we asked for the first value the second write had replaced it.

There was another way to read the data. A caller could ask for all the defaults for one property. The old code split each stored name at every underscore and checked the last piece. Asking for `b_c` returned nothing. The only piece it compared was `c`.

We kept the two names separate. The first lookup now finds the table for the complete property name. Inside that table the second lookup finds the definition. Asking for every value of `work_speed` reads just that table. The tests also use `Work_speed` and `speed` to check that neither joins it.

We kept the existing constructor, method names and parameter types. Two callers opening the tracker still see the same defaults. If a caller records a null value, a later lookup returns null. A fallback is for a missing entry.

For a cost list we needed a copy made before the caller changed the live list. For the definition itself we needed the original object, since other parts of the game already held references to it. We let the caller decide which kind of value to store. We verified both cases over two changes of price and two returns to the full settings.

<!-- decision-figure: default-runs.svg -->

![Recorded results from the original tracker, the replacement and the subsequent Lite change](https://github.com/umanamente/rfe/blob/405040306748b5b3b034f01433013328c3c5412e/assets/diagrams/decisions/default-runs.svg?raw=true)

*The same checks in three test builds. The lookup counts refer to definitions the game could no longer find by name after returning from Lite.*

We ran the switch twice on a test map and started a fresh process as well. Both examples with underscores now worked. All sixteen cost lists came back correctly. When we counted the definitions, the game had all 1,892 things and 121 research projects again.

Looking them up by name gave a different result. The game could no longer find **76 things and 37 research projects**. We checked the earlier build and got exactly the same numbers. Restoring the contents of a list had left another part of the game’s registration data out of step.

We made a separate change to Lite. We kept those definitions registered and hid the unavailable choices from the player. After the same two round trips every original name resolved again. We kept both checks in the test, since counting the entries alone had passed in all three builds.
