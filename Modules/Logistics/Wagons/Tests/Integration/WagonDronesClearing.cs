using ProjectRimFactory.Wagons;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// Drones of a construction wagon cut the trees that stand on blueprints.
public sealed partial class MachineTests
{
    private void WagonDronesClearing()
    {
        Section("Clearing", WagonDronesClearAndDeliver);
        Section("Share", WagonKeepsDroneForDeliveries);
        Section("Exceptions", WagonDronesLeaveTrees);
        Section("Cancel", WagonDroneStopsCutting);
        Section("Departure", WagonWaitsForCutter);
    }

    private Plant Tree(IntVec3 cell)
    {
        var tree = (Plant)ThingMaker.MakeThing(ThingDef.Named("Plant_TreeOak"));
        tree.Growth = 1;
        return (Plant)GenSpawn.Spawn(tree, cell, map);
    }

    private Blueprint_Build WallPlan(IntVec3 cell) =>
        GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall, cell, map, Rot4.North, Faction.OfPlayer, ThingDefOf.Steel);

    private Wagon DroneWagon(int drones, int steel)
    {
        var wagon = Park("RFE_WagonCourier", At(0, 0), charge: 20);
        for (int i = 0; i < drones; i++) wagon.Installed.Add(ProjectRimFactory.Wagons.Module.DroneBay);
        if (steel > 0) GenSpawn.Spawn(Stack(ThingDefOf.Steel, steel), wagon.Position, map);
        return wagon;
    }

    private static bool Cutting(Wagon wagon) => wagon.LaunchedDrones.Any(d => d.CurJobDef == WagonDefs.RFE_WagonDroneClear);

    private int Delivered(IEnumerable<IntVec3> cells) =>
        cells.Count(c => c.GetThingList(map).Any(t => t is Frame f && f.resourceContainer.TotalStackCountOfDef(ThingDefOf.Steel) == ThingDefOf.Wall.CostStuffCount));

    private void WagonDronesClearAndDeliver()
    {
        PrepareMap();
        int wood = OnMap(ThingDefOf.WoodLog);
        var cells = new[] { At(5, 3), At(6, 3), At(7, 3) };
        var other = Tree(At(6, 6));
        foreach (var cell in cells) { Tree(cell); WallPlan(cell); }
        var wagon = DroneWagon(1, 75);
        Advance(120);
        Record(Cutting(wagon), "Clearing: a drone begins at once");
        Advance(6880);
        int plants = cells.Count(c => c.GetPlant(map) != null);
        Record(plants == 0, $"Clearing: no tree or stump is left on the blueprints ({plants} left)");
        Record(OnMap(ThingDefOf.WoodLog) > wood, $"Clearing: the wood stays on the ground ({OnMap(ThingDefOf.WoodLog) - wood})");
        Record(!cells.Any(c => c.GetThingList(map).Any(t => t.def == ThingDefOf.WoodLog)), "Clearing: no wood lies on the blueprints");
        Record(Delivered(cells) == 3, $"Clearing: the drone then brings the steel ({Delivered(cells)} of 3)");
        Record(other.Spawned, "Clearing: a tree without a blueprint stays");
        wagon.Destroy();
    }

    private void WagonKeepsDroneForDeliveries()
    {
        PrepareMap();
        for (int x = 5; x < 9; x++) { Tree(At(x, 3)); WallPlan(At(x, 3)); }
        var free = new[] { At(5, -3), At(6, -3) };
        foreach (var cell in free) WallPlan(cell);
        var wagon = DroneWagon(3, 75);
        int most = 0;
        for (int i = 0; i < 1000; i++)
        {
            Advance(1);
            if (Delivered(free) < 2) most = Math.Max(most, wagon.LaunchedDrones.Count(d => d.CurJobDef == WagonDefs.RFE_WagonDroneClear));
        }
        Record(most == 2 && Delivered(free) == 2, $"Share: two drones cut and one delivers ({most} cut, {Delivered(free)} of 2 supplied)");
        wagon.Destroy();
    }

    private void WagonDronesLeaveTrees()
    {
        PrepareMap();
        var extracted = Tree(At(6, 3));
        var plain = Tree(At(7, 3));
        foreach (var tree in new[] { extracted, plain }) WallPlan(tree.Position);
        map.designationManager.AddDesignation(new Designation(extracted, DesignationDefOf.ExtractTree));
        var wagon = DroneWagon(1, 0);
        wagon.DronesEnabled = false;
        Advance(500);
        Record(plain.Spawned && wagon.DronesAway == 0, "Exceptions: switched-off drones stay on board");
        wagon.DronesEnabled = true;
        Advance(4000);
        Record(!plain.Spawned && wagon.DronesAway == 0, "Exceptions: an empty wagon clears too");
        Record(extracted.Spawned, "Exceptions: a tree marked for extraction stays");
        wagon.Destroy();
    }

    private void WagonDroneStopsCutting()
    {
        PrepareMap();
        var tree = Tree(At(5, 3));
        var plan = WallPlan(tree.Position);
        var wagon = DroneWagon(1, 0);
        Advance(200);
        bool began = Cutting(wagon);
        plan.Destroy(DestroyMode.Cancel);
        Advance(800);
        Record(began && tree.Spawned && wagon.DronesAway == 0 && wagon.DronesLost == 0, "Cancel: the drone returns and the tree stays");
        wagon.Destroy();
    }

    private void WagonWaitsForCutter()
    {
        PrepareMap();
        foreach (int x in new[] { 5, 9 }) { Tree(At(x, 3)); WallPlan(At(x, 3)); }
        var wagon = DroneWagon(1, 0);
        Advance(200);
        bool began = Cutting(wagon), left = false;
        map.GetComponent<WagonFleet>().Order(wagon, At(-12, -8));
        for (int i = 0; i < 2800; i++)
        {
            Advance(1);
            // The route is found on another thread, and these ticks run faster than the game.
            if (wagon.Spawned && wagon.Status == "RFE_WagonRouting") Thread.Sleep(5);
            left |= !wagon.Spawned && wagon.DronesAway > 0;
        }
        int trees = new[] { 5, 9 }.Count(x => At(x, 3).GetPlant(map) != null);
        Record(began && !left && wagon.DronesLost == 0, "Departure: the wagon waits for its drone");
        Record(trees == 1 && !(wagon.Spawned && wagon.Position == At(0, 0)), $"Departure: no new tree is started and the wagon leaves ({trees} of 1 left)");
        wagon.Destroy();
    }
}
