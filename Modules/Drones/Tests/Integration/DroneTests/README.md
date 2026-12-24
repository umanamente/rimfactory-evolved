# Drone regressions

Build the test-only mod with `dotnet build Modules/Drones/Tests/Integration/DroneTests/DroneTests.csproj -c Release`.
Copy its DLL into a test mod's `Assemblies` directory, enable Harmony, Core and
one RimFactory provider, then enable the test mod after the provider. Use a
separate RimWorld 1.7.5041 game copy and empty save-data directory.

Launch headlessly with `-savedatafolder=<isolated-profile> -quicktest -headless -drone-tests -strip`.
The helper generates a synthetic map, runs the ordinary drone job scheduler,
writes assertions to `results.txt` in the isolated profile and exits.

The strip test designates a human corpse with apparel, equipment and inventory.
It requires a drone to select the ordinary Strip job and release all three
original items with their IDs, counts and hit points preserved.

For the Fabricor regression, enable Biotech and replace `-strip` with `-fabricor`.
The helper prepares a normal brewing bill with hops and a butcher bill, then
checks the actual work-giver eligibility for all Fabricor work types and the
job selected by the vanilla work scheduler. It requires usable permitted work
and excludes work explicitly disabled for mechs, including brewing. Use the
same scenario with Biotech alone for the vanilla reference.

For the battle log regression, replace `-strip` with `-battle`. The helper
records actual damage to a drone and an unrelated pawn, returns the drone
through its station job driver, and saves as `autostart.rws`. Its assertions
require the returned drone's entry to disappear and the unrelated combat log
to remain active. Copy the save into an empty second profile's `Saves`
directory, launch the same mod configuration with `-drone-tests -battle`
without `-quicktest`, and inspect `results.txt` and the game log. The test
checks the exact entry identities and writes `resaved.rws`.
