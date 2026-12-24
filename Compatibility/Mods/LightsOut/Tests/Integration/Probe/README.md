# LightsOut power regression

Build the probe with .NET SDK 10 in Release configuration. Create a private RimWorld 1.7 test installation and a new save-data folder. Enable Harmony, Core, LightsOut (1.7 build), RimFactory Evolved and a local probe mod containing the built CompatibilityProbe.dll. Do not include the probe in a distribution.

Start the isolated game with `-quicktest -headless -compat-probe -lights` and the explicit `-savedatafolder` argument. The probe records loaded assemblies, idle power draw and the maximum draw while completing a drill and cooking order over 3,000 ticks in results.txt in the save-data folder. It also checks that LightsOut reduces an ordinary electric stove's idle power. Repeat without LightsOut for the ordinary baseline.

The probe enables developer unlimited power so it can measure the power trader's accounting independent of generator capacity. The test fails if either automated machine's power draw is reduced to standby levels despite completing its order.
