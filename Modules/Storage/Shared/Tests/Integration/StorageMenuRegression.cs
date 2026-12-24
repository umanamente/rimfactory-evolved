using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
public static class StorageMenuMap
{
    static StorageMenuMap()
    {
        if (!GenCommandLine.CommandLineArgPassed("rfe-storage-menu-test") || !GenCommandLine.CommandLineArgPassed("quicktest") || !GenCommandLine.TryGetCommandLineArg("savedatafolder", out _)) return;
        Prefs.RunInBackground = true;
        Application.runInBackground = true;
        new Harmony("umanamente.rfe.storage-menu-test").Patch(AccessTools.Method(typeof(Root_Play), nameof(Root_Play.SetupForQuickTestPlay)),
            postfix: new HarmonyMethod(typeof(StorageMenuMap), nameof(Size)));
    }
    static void Size() => Find.GameInitData.mapSize = 75;
    public static void Note(string value) => File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), value + "\n");
}

public sealed class StorageMenuRegression : GameComponent
{
    public StorageMenuRegression(Game game) { }
    private bool pending;
    private bool success = true;
    Map map;
    Pawn worker;
    static void Note(string s) => StorageMenuMap.Note(s);
    void Check(bool good, string message)
    {
        success &= good;
        Note($"{(good ? "PASS" : "FAIL")} {message}");
    }
    IntVec3 At(int x, int z) => map.Center + new IntVec3(x, 0, z);
    T Spawn<T>(string name, IntVec3 cell, ThingDef stuff = null) where T : ThingWithComps
    {
        var t = (T)ThingMaker.MakeThing(ThingDef.Named(name), stuff);
        t.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(t, cell, map, Rot4.North);
        if (t.GetComp<CompPowerTrader>() is {} power) power.PowerOn = true;
        return t;
    }

    void Setup()
    {
        DebugSettings.enableStoryteller = false;
        DebugSettings.unlimitedPower = true;
        foreach (var c in CellRect.CenteredOn(map.Center, 24))
        {
            map.roofGrid.SetRoof(c, null);
            map.fogGrid.Unfog(c);
            foreach (var t in c.GetThingList(map).ToArray())
                if (t.def.category is ThingCategory.Filth or ThingCategory.Plant or ThingCategory.Item or ThingCategory.Building) t.DeSpawn();
            map.terrainGrid.SetTerrain(c, TerrainDefOf.Soil);
            map.areaManager.Home[c] = true;
            map.deepResourceGrid.SetAt(c, null, 0);
        }
        worker = map.mapPawns.FreeColonistsSpawned.FirstOrDefault(p => !p.Downed && !p.WorkTypeIsDisabled(WorkTypeDefOf.Construction));
        if (worker == null)
        {
            do { worker = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer); }
            while (worker.Downed || worker.WorkTypeIsDisabled(WorkTypeDefOf.Construction));
            GenSpawn.Spawn(worker, At(-6, 0), map);
        }
        worker.jobs.StopAll();
        worker.Position = At(-6, 0);
        worker.skills.GetSkill(SkillDefOf.Construction).Level = 16;
        worker.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
        worker.workSettings.DisableAll();
        worker.workSettings.SetPriority(WorkTypeDefOf.Construction, 1);
        int z = -15;
        foreach (var p in map.mapPawns.AllPawnsSpawned.ToArray())
            if (p != worker) p.Position = At(-23, z++);
        map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
        map.reachability.ClearCache();
        map.itemAvailability.Tick();
    }

    void Fill(Building_MassStorageUnit store, int count)
    {
        store.GetStoreSettings().filter.SetAllow(ThingDefOf.Steel, true);
        for (int n = 0; n < count; n++)
        {
            var stack = ThingMaker.MakeThing(ThingDefOf.Steel);
            stack.stackCount = ThingDefOf.Steel.stackLimit;
            GenSpawn.Spawn(stack, At(-9, 6), map);
            stack.SetForbidden(false, false);
            store.HandleNewItem(stack);
        }
    }
    (List<FloatMenuOption> Options, FloatMenuContext Context) Menu(IntVec3 cell, string label)
    {
        var options = FloatMenuMakerMap.GetOptions([worker], cell.ToVector3Shifted(), out var context);
        Note($"{label} options={options.Count} itemTargets={context?.ClickedThings.Count(t=>t.def.category==ThingCategory.Item) ?? -1}");
        foreach (var option in options.Take(10)) Note($"option action={!option.Disabled} icon={option.iconThing?.ThingID} label={option.Label}");
        return (options, context);
    }
    void Storage()
    {
        var store = Spawn<Building_MassStorageUnit>("PRF_DigitalStorageUnit_I", At(0,0));
        store.PostMapInit();
        Fill(store,280);
        var crateDef = ThingDef.Named("PRF_WoodCrate_I");
        var crate = Spawn<Building_MassStorageUnit>(crateDef.defName,At(8,0));
        crate.PostMapInit();
        Fill(crate,2);
        foreach(var b in new Building[]{store,crate})
        {
            b.HitPoints = b.MaxHitPoints/2;
            map.listerBuildingsRepairable.Notify_BuildingTookDamage(b);
        }
        map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
        map.reachability.ClearCache();
        DebugViewSettings.showFloatMenuWorkGivers = true;
        var repair = DefDatabase<WorkGiverDef>.AllDefsListForReading.First(d => d.giverClass == typeof(WorkGiver_Repair));
        Note($"setup worker={worker.ThingID} construction={worker.workSettings.GetPriority(WorkTypeDefOf.Construction)} def={repair.defName} damaged={store.HitPoints}/{store.MaxHitPoints} stored={store.StoredItems.Count} units={store.StoredItems.Sum(t=>t.stackCount)} hidden={store.HideRightClickMenus} crateHidden={crate.HideRightClickMenus}");
        Check(store.StoredItems.Count == 280, "280 full stacks");
        var hidden = Menu(store.Position,"606 hidden");
        var edge = Menu(store.Position + IntVec3.East, "606 footprint edge");
        Check(edge.Context != null && edge.Context.ClickedThings.All(t => t.def.category != ThingCategory.Item), "606 edge has no hidden item targets");
        Check(edge.Options.Any(o => !o.Disabled && o.Label.Contains(repair.defName)), "606 enabled repair option at footprint edge");
        var normal = Menu(crate.Position,"606 not hidden");
        FloatMenuOption repairOption = hidden.Options.FirstOrDefault(o=>!o.Disabled && o.Label.Contains(repair.defName));
        Check(repairOption != null,"606 enabled repair option on hidden DSU");
        Check(hidden.Context != null && hidden.Context.ClickedThings.All(t=>t.def.category!=ThingCategory.Item),"606 no hidden stock targets");
        Check(normal.Options.Any(o=>!o.Disabled && o.Label.Contains(repair.defName)),"606 enabled repair on non-hidden crate");
        Check(normal.Context?.ClickedThings.Any(t=>t.def.category==ThingCategory.Item)==true,"606 visible stock targets retained");
        if(repairOption != null)
        {
            repairOption.action();
            Check(worker.CurJobDef == JobDefOf.Repair && worker.CurJob.targetA.Thing == store,"606 command creates actual repair job on store");
        }
        Check(store.StoredItems.Count == 280 && store.StoredItems.Sum(t=>t.stackCount)==21000,"606 stock unchanged");
    }

    public override void StartedNewGame() => pending = GenCommandLine.CommandLineArgPassed("rfe-storage-menu-test") &&
        GenCommandLine.CommandLineArgPassed("quicktest") && GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) &&
        !string.IsNullOrWhiteSpace(path);

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        try
        {
            Find.TickManager.Pause();
            map = Find.CurrentMap;
            Note($"game={VersionControl.CurrentVersionStringWithRev} mod={typeof(Building_MassStorageUnit).Assembly.Location} packages={string.Join(",", LoadedModManager.RunningModsListForReading.Select(m => m.PackageId))}");
            Setup();
            Storage();
            Note(success ? "PASS" : "FAIL");
        }
        catch (Exception e) { Note("FAIL " + e); }
        Application.Quit();
    }
}
