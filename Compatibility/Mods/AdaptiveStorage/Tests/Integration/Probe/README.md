# Adaptive Storage Framework capacity regression

Build this probe with .NET SDK 10 in Release configuration. Enable Harmony, Core, RimFactory Evolved, Adaptive Storage Framework and a local mod containing the built CompatibilityProbe.dll in a private RimWorld 1.7 test game. The probe supports the original ASF 1.2.4 package for game version 1.6 if the game actually loads its assemblies.

Start a fresh isolated profile with `-quicktest -headless -compat-probe -storage` and an explicit `-savedatafolder`. The results.txt file records the capacity returned by the framework's Contents tab helper, acceptance of twelve complete steel stacks and their total quantity for each of three mass-storage buildings. An ordinary shelf is an adjacent capacity check.

Repeat without ASF to verify native storage acceptance.
