# Dubs Mint Menus machine bill regression

Build this probe in Release with .NET SDK 10. Enable Harmony, Core, RimFactory Evolved and Dubs Mint Menus in a private RimWorld 1.7 game copy. Load the resulting CompatibilityProbe.dll through a local probe mod.

Launch a new isolated profile with `-quicktest -headless -compat-probe -dubs` and an explicit `-savedatafolder`. The results.txt file records learned recipes from two nearby machine databases, the recipes reported by the normal machine bill-list method and the results of the actual Dubs GetBills method. The standard stonecutting table is a control. The test verifies recipe addition, isolation between machines of the same definition and removal of a database.

Repeat without Dubs Mint Menus to verify the normal list.
