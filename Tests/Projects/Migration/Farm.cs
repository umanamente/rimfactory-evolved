using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MigrationProbe
{
    private static MigrationProbe farm;
    private static Building_DroneCultivator Station => At<Building_DroneCultivator>(17, -17);
    private static Pawn_Drone[] Drones => Map.mapPawns.AllPawnsSpawned.OfType<Pawn_Drone>().ToArray();
    private static Pawn[] Animals => Map.mapPawns.AllPawnsSpawned.Where(p => p.Faction == Faction.OfPlayer &&
        p.RaceProps.Animal && p is not Pawn_Drone && p.def.defName == "Husky").OrderBy(p => p.thingIDNumber).ToArray();
    private static int DroneCapacity => Field<int>(Station, "dronesLeft");
    private Plant tree;
    private readonly HashSet<string> cuts = [];
    private readonly HashSet<string> flights = [];
    private readonly HashSet<string> returning = [];
    private int capacity;
    private int woodAtEntry, collectedWood;
    private string stumpId;
    private static void BuildFarm()
    {
        var dock = Build<Building_DroneCultivator>("PRF_DroneCultivator_III", 17, -17);
        var field = new Zone_Growing(Map.zoneManager) { allowSow = false };
        Map.zoneManager.RegisterZone(field);
        Require(Map.areaManager.TryMakeNewAllowed(out var area), "No drone area");
        foreach (var cell in CellRect.CenteredOn(dock.Position, 5))
        {
            area[cell] = true;
            if (cell.z != dock.Position.z) field.AddCell(cell);
        }
        dock.DroneAllowedArea = area;
        Require(Map.areaManager.TryMakeNewAllowed(out var kennel), "No animal area");
        foreach (var cell in CellRect.CenteredOn(At(25, -10), 3)) kennel[cell] = true;
        for (int i = 0; i < 2; i++)
        {
            var animal = PawnGenerator.GeneratePawn(DefDatabase<PawnKindDef>.GetNamed("Husky"), Faction.OfPlayer);
            GenSpawn.Spawn(animal, At(25 + i, -10), Map);
            animal.playerSettings.AreaRestrictionInPawnCurrentMap = kennel;
            animal.needs.food.CurLevelPercentage = 1;
        }
    }

    private void OrderTree(int x)
    {
        tree = (Plant)GenSpawn.Spawn(ThingDef.Named("Plant_TreeOak"), At(x, -17), Map);
        tree.Growth = 0.9f;
        Map.designationManager.AddDesignation(new Designation(tree, DesignationDefOf.CutPlant));
        Note($"Ordered {tree.ThingID}");
    }

    private void StartFarm()
    {
        OrderTree(21);
        int deadline = Age + 1000;
        while (!Drones.Any(d => d.pather.Moving && d.Position != Station.Position && d.CurJob?.targetA.Thing == tree &&
            Map.reservationManager.ReservedBy(tree, d, d.CurJob)) && Age < deadline) Step();
        Require(!tree.Destroyed && Drones.Length == 1 && Drones[0].CurJob?.targetA.Thing == tree &&
            Drones[0].pather.Moving && Drones[0].Position != Station.Position, "No active drone in flight");
    }

    private void TrackFarm()
    {
        farm = this;
        capacity = DroneCapacity;
        tree = At(21, -17).GetPlant(Map);
        woodAtEntry = Units("WoodLog");
        var harmony = new Harmony("umanamente.rfe.migrationtests.farm");
        harmony.Patch(AccessTools.Method(typeof(Verse.AI.JobDriver), nameof(Verse.AI.JobDriver.DriverTickInterval)),
            prefix: new HarmonyMethod(typeof(MigrationProbe), nameof(BeginPlantWork)),
            finalizer: new HarmonyMethod(typeof(MigrationProbe), nameof(EndPlantWork)));
        harmony.Patch(AccessTools.Method(typeof(Plant), nameof(Plant.YieldNow)),
            postfix: new HarmonyMethod(typeof(MigrationProbe), nameof(ObserveYield)));
        harmony.Patch(AccessTools.Method(typeof(Plant), nameof(Plant.PlantCollected)),
            prefix: new HarmonyMethod(typeof(MigrationProbe), nameof(Collected)));
        AuditFarm();
    }

    // Plant.YieldNow and the worker's yield multiplier both use stochastic rounding.
    // Give this vanilla job the same random input even when unrelated mod ticks consume
    // different numbers of draws. Never replace a yield, job return value or item.
    private static void BeginPlantWork(Verse.AI.JobDriver __instance, out bool __state)
    {
        __state = farm?.tree != null && __instance is JobDriver_PlantWork &&
            __instance.pawn is Pawn_Drone d && d.BaseStation == Station &&
            d.CurJob?.targetA.Thing is Plant target && farm.IsCrop(target);
        if (__state) Rand.PushState(MigrationMap.Seed + farm.Age);
    }

    private static void EndPlantWork(bool __state)
    {
        if (__state) Rand.PopState();
    }

    // Cutting an oak appends its stump to the same job. The stump also yields wood.
    private bool IsCrop(Plant target) => tree != null && (target == tree ||
        target.def == tree.def.plant.choppedThingDef && target.Position == tree.Position);

    private static void ObserveYield(Plant __instance, int __result)
    {
        if (farm?.IsCrop(__instance) == true)
            farm.Note($"{__instance.ThingID} growth={__instance.Growth:R} hp={__instance.HitPoints} base yield={__result}");
    }

    private static void Collected(Plant __instance, Pawn by, PlantDestructionMode plantDestructionMode)
    {
        if (farm?.IsCrop(__instance) != true) return;
        bool oak = __instance == farm.tree;
        if (!oak)
        {
            farm.Check(farm.stumpId == null && farm.cuts.Contains(farm.tree.ThingID), "Unexpected or duplicate stump");
            farm.stumpId = __instance.ThingID;
        }
        int before = farm.collectedWood;
        farm.collectedWood = Units("WoodLog") - farm.woodAtEntry;
        farm.Note($"Cut {__instance.ThingID} by {by?.ThingID} factor={by?.GetStatValue(StatDefOf.PlantHarvestYield):R} " +
            $"wood={farm.collectedWood - before} total={farm.collectedWood} seed={MigrationMap.Seed + farm.Age}");
        farm.Check(by is Pawn_Drone drone && drone.BaseStation == Station &&
            plantDestructionMode == PlantDestructionMode.Cut && farm.collectedWood > before &&
            (!oak || farm.cuts.Add(__instance.ThingID)), "Invalid or duplicate harvest");
    }

    private void AuditFarm()
    {
        var active = Drones;
        var registered = Field<List<Pawn_Drone>>(Station, "SpawnedDrones");
        Check(DroneCapacity == capacity && active.Length <= 1 && active.Length == registered.Count &&
            active.All(d => d.BaseStation == Station && registered.Contains(d) &&
                d.playerSettings.AreaRestrictionInPawnCurrentMap == Station.DroneAllowedArea), "Orphan, duplicate or misassigned drone");
        foreach (var drone in active)
        {
            if (flights.Add(drone.ThingID)) Note($"Flight {drone.ThingID} at {drone.Position}");
            if (drone.CurJob?.targetA.Thing == Station && drone.CurJobDef.defName.Contains("Return") &&
                returning.Add(drone.ThingID)) Note($"Return {drone.ThingID}");
        }
        if (tree is { Destroyed: true }) Check(cuts.Contains(tree.ThingID), "Tree vanished without a cut");
    }

    private void CaptureFarm(Dictionary<string, string> s)
    {
        var area = Station.DroneAllowedArea;
        var field = Map.zoneManager.AllZones.OfType<Zone_Growing>().Single();
        Check(Animals.Length == 2 && Animals.All(p => !p.Dead && p.playerSettings.AreaRestrictionInPawnCurrentMap?.TrueCount == 49),
            "Animals or assigned area lost");
        s["animals"] = string.Join(",", Animals.Select(p => $"{p.ThingID}/{p.gender}/{p.playerSettings.AreaRestrictionInPawnCurrentMap?.ID}"));
        s["farm"] = $"{field.GetUniqueLoadID()}/{field.allowSow}/{field.GetPlantDefToGrow().defName}/" +
            string.Join(",", field.Cells.Select(c => c.ToString()).Order());
        s["station"] = $"{Station.ThingID}/{DroneCapacity}/{area.ID}/" + string.Join(",", area.ActiveCells.Select(c => c.ToString()).Order());
        s["drones"] = string.Join(",", Drones.Select(d => $"{d.ThingID}/{d.BaseStation?.ThingID}/{d.Position}/" +
            $"{d.CurJob?.GetUniqueLoadID()}/{d.CurJob?.targetA.Thing?.ThingID}/{d.playerSettings.AreaRestrictionInPawnCurrentMap?.ID}/" +
            $"{(d.CurJob != null && Map.reservationManager.ReservedBy(d.CurJob.targetA, d, d.CurJob))}"));
        s["farm.wood"] = Units("WoodLog").ToString();
    }

    private void FinishFarm()
    {
        int expected = plan.Stage == "restart1" ? 0 : 1;
        Check((expected == 0 || collectedWood > 0 && stumpId != null) && Units("WoodLog") == woodAtEntry + collectedWood,
            "Missing or duplicated wood after harvest");
        Check(cuts.Count == expected && flights.Count == expected && flights.SetEquals(returning) &&
            Drones.Length == 0 && (tree == null || tree.Destroyed && !Map.reservationManager.IsReserved(tree)),
            $"Expected {expected} cuts and returns, got cuts={cuts.Count}, flights={flights.Count}, returns={returning.Count}");
    }
}
