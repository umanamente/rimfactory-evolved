using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed class RemotePortReachability : GameComponent
{
    private bool pending;
    private bool failed;
    private Map map;
    private Pawn pawn;
    private Building_MassStorageUnitPowered store;
    private Building_AdvancedStorageUnitIOPort port;
    private Thing stock;
    private Blueprint_Build blueprint;

    public RemotePortReachability(Game game) { }

    public override void StartedNewGame()
    {
        pending = GenCommandLine.CommandLineArgPassed("ports-probe")
            && GenCommandLine.CommandLineArgPassed("quicktest")
            && GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path)
            && !string.IsNullOrWhiteSpace(path);
    }

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        try
        {
            map = Find.CurrentMap;
            Find.TickManager.Pause();
            if (RemotePortJobs.Selected("reach"))
            {
                Setup();
                Run();
            }
            new RemotePortJobs(map, Check, Report).Run();
        }
        catch (Exception ex)
        {
            failed = true;
            Report(ex.ToString());
        }
        finally
        {
            ConditionalPatchHelper.PatchReachabilityCanReach.PatchHandler(false);
            Report(failed ? "FAIL" : "PASS");
            UnityEngine.Application.Quit();
        }
    }

    private static void Report(string message) =>
        File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), message + Environment.NewLine);

    private void Check(bool condition, string message)
    {
        failed |= !condition;
        Report($"{(condition ? "PASS" : "FAIL")} {message}");
    }

    private IntVec3 At(int x, int z) => map.Center + new IntVec3(x, 0, z);

    private Thing Place(string name, IntVec3 cell)
    {
        var def = DefDatabase<ThingDef>.GetNamed(name);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        if (thing is Building) thing.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(thing, cell, map);
        if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        if (thing is Building_MassStorageUnitPowered dsu) dsu.PostMapInit();
        return thing;
    }

    private void Setup()
    {
        pawn = map.mapPawns.FreeColonistsSpawned.First(p => p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation));
        foreach (var other in map.mapPawns.AllPawnsSpawned.ToArray())
            if (other != pawn) other.DeSpawn();
        pawn.jobs.StopAll();
        pawn.Position = map.Center;
        foreach (var item in map.listerThings.ThingsOfDef(ThingDefOf.Steel).ToArray()) item.DeSpawn();
        foreach (var cell in CellRect.CenteredOn(map.Center, 25))
        {
            map.roofGrid.SetRoof(cell, null);
            map.fogGrid.Unfog(cell);
            foreach (var thing in cell.GetThingList(map).ToArray())
                if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                    thing.DeSpawn();
            map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
        }

        store = (Building_MassStorageUnitPowered)Place("PRF_DigitalStorageUnit_I", At(20, 0));
        store.GetStoreSettings().filter.SetAllow(ThingDefOf.Steel, true);
        stock = Place("Steel", At(14, 0));
        stock.stackCount = 75;
        stock.SetForbidden(false, false);
        store.HandleNewItem(stock);
        port = (Building_AdvancedStorageUnitIOPort)Place("PRF_IOPort_II", At(3, 0));
        port.BoundStorageUnit = store;
        blueprint = GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall, At(4, 4), map, Rot4.North, Faction.OfPlayer, ThingDefOf.Steel);
        Refresh();
        Report($"{VersionControl.CurrentVersionStringWithRev} DLL={typeof(Building_MassStorageUnitPowered).Assembly.Location} " +
            $"MVID={typeof(Building_MassStorageUnitPowered).Assembly.ManifestModule.ModuleVersionId} stock={stock.stackCount}");
    }

    private void Refresh()
    {
        map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
        map.reachability.ClearCache();
        map.itemAvailability.Tick();
        Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + 1);
    }

    private List<Thing> Seal(IntVec3 center, int radius)
    {
        var walls = CellRect.CenteredOn(center, radius).EdgeCells.Select(cell => Place("Wall", cell)).ToList();
        Refresh();
        return walls;
    }

    private void Open(List<Thing> walls)
    {
        foreach (var wall in walls) wall.DeSpawn();
        Refresh();
    }

    private bool Reach(LocalTargetInfo target) =>
        map.reachability.CanReach(pawn.Position, target, PathEndMode.ClosestTouch, TraverseParms.For(pawn));

    private Job ConstructionJob()
    {
        var worker = new WorkGiver_ConstructDeliverResourcesToBlueprints();
        worker.def = DefDatabase<WorkGiverDef>.AllDefsListForReading.First(w => w.giverClass == worker.GetType()
            && w.workType == WorkTypeDefOf.Construction);
        return (Job)AccessTools.Method(typeof(WorkGiver_ConstructDeliverResources), "ResourceDeliverJobFor")
            .Invoke(worker, [pawn, blueprint, true, false]);
    }

    private void CheckUnavailable(string context)
    {
        Refresh();
        bool reach = Reach(stock);
        var job = ConstructionJob();
        Check(!reach && job == null, $"{context}: reachable={reach}, job={job?.def.defName ?? "none"}");
    }

    private void CheckAvailable(string context)
    {
        Refresh();
        bool reach = Reach(stock);
        var job = ConstructionJob();
        Check(reach && job?.targetA.Thing == stock && job.count == 5,
            $"{context}: reachable={reach}, job={job?.def.defName ?? "none"}, count={job?.count}");
        if (job == null) return;
        pawn.jobs.StartJob(job, JobCondition.InterruptForced);
        using (var path = map.pathFinder.FindPathNow(pawn.Position, stock, pawn, null, PathEndMode.ClosestTouch))
            Check(pawn.CurJob == job && stock.Position == port.Position && path.Found &&
                  map.reservationManager.IsReserved(stock), $"{context}: job={pawn.CurJobDef}, source={stock.Position}, path={path.Found}");
        pawn.jobs.StopAll();
        for (int i = 0; i < 12; i++)
        {
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + 1);
            AccessTools.Method(typeof(Building_AdvancedStorageUnitIOPort), "Tick").Invoke(port, []);
        }
        Check(stock.Position == store.Position && store.StoredItems.Contains(stock) && stock.stackCount == 75,
            $"{context}: cancel returned {stock.stackCount} steel to {stock.Position}");
    }

    private void Run()
    {
        var walls = Seal(store.Position, 4);
        Check(!Reach(store.Position) && Reach(port.Position), "wall separates store and pawn while port is accessible");
        ConditionalPatchHelper.PatchReachabilityCanReach.PatchHandler(false);
        CheckUnavailable("option off");
        ConditionalPatchHelper.PatchReachabilityCanReach.PatchHandler(true);
        CheckAvailable("option on with powered port");
        port.GetComp<CompPowerTrader>().PowerOn = false;
        CheckUnavailable("unpowered port");
        port.GetComp<CompPowerTrader>().PowerOn = true;
        store.GetStoreSettings().filter.SetAllow(ThingDefOf.WoodLog, false);
        var blocker = Place("WoodLog", port.Position);
        Check(blocker.Spawned && blocker.Position == port.Position && !port.CanGetNewItem, "tray is occupied");
        CheckUnavailable("occupied port");
        blocker.DeSpawn();
        Open(walls);

        walls = Seal(pawn.Position, 11);
        Check(!Reach(store.Position) && Reach(port.Position), "pawn is enclosed together with the port");
        CheckAvailable("search in enclosed pawn region");
        var originalPort = port;
        var sealedPortWalls = Seal(originalPort.Position, 1);
        port = (Building_AdvancedStorageUnitIOPort)Place("PRF_IOPort_II", At(0, -6));
        port.BoundStorageUnit = store;
        Refresh();
        Check(!Reach(originalPort.Position) && Reach(port.Position), "one linked port has no physical path");
        CheckAvailable("search with one unreachable port");
        Open(sealedPortWalls);
        Open(walls);
    }
}
