# IsoRim stored item regression

IsoRim draws the map in 3D and bakes an item's model before our patch on `Thing.Print` can hide it. The probe checks that closed storage still hides its contents.

Build this probe with .NET SDK 10 in Release configuration. Enable Harmony, Core, RimFactory Evolved, one IsoRim package (`peren.isorim17` or `zabinga73.isorim3d`) and a local mod containing the built CompatibilityProbe.dll in a private RimWorld 1.7 test game.

Start a fresh isolated profile with `-quicktest -compat-probe -isorim` and an explicit `-savedatafolder`. Do not add `-headless`, because the models need a graphics device. The results.txt file compares the map mesh of a storage unit and two crates holding 4 stacks and many stacks, in the 3D and in the flat view. An ordinary shelf must still show its contents. A control without our patch records the mesh and the rebuild time.

Repeat without IsoRim. The compatibility patch must be absent and the flat view must hide the same contents.
