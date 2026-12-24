using RimWorld;
using Verse;
using Verse.AI;

public sealed partial class DroneTests : GameComponent
{
    private bool pending;
    private bool loaded;

    public DroneTests(Game game) { }
    public override void StartedNewGame() =>
        pending = GenCommandLine.CommandLineArgPassed("drone-tests")
            && (GenCommandLine.CommandLineArgPassed("strip") || GenCommandLine.CommandLineArgPassed("fabricor") || GenCommandLine.CommandLineArgPassed("battle"))
            && GenCommandLine.CommandLineArgPassed("quicktest")
            && GenCommandLine.TryGetCommandLineArg("savedatafolder", out var folder)
            && !string.IsNullOrWhiteSpace(folder);

    public override void LoadedGame()
    {
        loaded = true;
        pending = GenCommandLine.CommandLineArgPassed("drone-tests")
            && GenCommandLine.CommandLineArgPassed("battle")
            && GenCommandLine.TryGetCommandLineArg("savedatafolder", out var folder)
            && !string.IsNullOrWhiteSpace(folder);
    }

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        pending = false;
        Find.TickManager.Pause();
        try
        {
            if (loaded) LoadLog();
            else
            {
                var map = Find.CurrentMap;
                DebugSettings.unlimitedPower = true;
                bool battle = GenCommandLine.CommandLineArgPassed("battle");
                // Keep the original pawns in the world so their save references remain valid.
                if (!battle)
                    foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray()) pawn.DeSpawn();
                foreach (var cell in CellRect.CenteredOn(map.Center, 24))
                {
                    map.roofGrid.SetRoof(cell, null);
                    map.fogGrid.Unfog(cell);
                    foreach (var thing in cell.GetThingList(map).ToArray())
                        if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                        {
                            if (battle) thing.Destroy();
                            else thing.DeSpawn();
                        }
                    map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
                }
                if (GenCommandLine.CommandLineArgPassed("strip")) Strip(map);
                if (GenCommandLine.CommandLineArgPassed("fabricor")) Fabricor(map);
                if (battle) Battle(map);
            }
            Report("PASS");
        }
        catch (Exception ex) { Report("FAIL " + ex); }
        UnityEngine.Application.Quit();
    }
    private static void Report(string line) => File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), line + Environment.NewLine);
    private static void Check(bool valid, string description)
    {
        Report($"{valid}: {description}");
        if (!valid) throw new InvalidOperationException(description);
    }
    private static Thing Place(string name, Map map, IntVec3 cell, ThingDef stuff = null)
    {
        var def = ThingDef.Named(name);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff ?? ThingDefOf.Steel : null);
        if (thing is Building)
        {
            thing.SetFactionDirect(Faction.OfPlayer);
            if (thing.TryGetComp<CompPowerTrader>() != null) Place("PowerConduit", map, cell);
        }
        GenSpawn.Spawn(thing, cell, map);
        if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return thing;
    }
    private static Thing Station(Map map)
    {
        var station = Place("PRF_MiniHelper", map, map.Center);
        var settings = (Dictionary<WorkTypeDef, bool>)station.GetType().GetProperty("GetWorkSettings").GetValue(station);
        foreach (var key in settings.Keys.ToArray()) settings[key] = key == WorkTypeDefOf.Hauling;
        return station;
    }
    private static Corpse Corpse(Map map, IntVec3 cell, out Thing[] gear)
    {
        var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, null);
        pawn.apparel.DestroyAll();
        pawn.equipment.DestroyAllEquipment();
        pawn.inventory.DestroyAll();
        var shirt = (Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_BasicShirt"), ThingDefOf.Cloth);
        shirt.HitPoints = shirt.MaxHitPoints - 11;
        pawn.apparel.Wear(shirt);
        GenSpawn.Spawn(pawn, cell, map);
        pawn.Kill(null);
        var corpse = pawn.Corpse;
        corpse.SetForbidden(false);
        var weapon = (ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_Revolver"));
        var silver = ThingMaker.MakeThing(ThingDefOf.Silver);
        silver.stackCount = 13;
        Check(pawn.equipment.GetDirectlyHeldThings().TryAdd(weapon, false), "weapon stored");
        Check(pawn.inventory.innerContainer.TryAdd(silver, false), "silver stored");
        gear = [shirt, weapon, silver];
        map.designationManager.AddDesignation(new Designation(corpse, DesignationDefOf.Strip));
        Check(corpse.InnerPawn.AnythingToStrip(), "corpse has gear");
        return corpse;
    }
    private static void Strip(Map map)
    {
        var station = Station(map);
        var corpse = Corpse(map, map.Center + IntVec3.East * 2, out var gear);
        Report($"station power={station.TryGetComp<CompPowerTrader>().PowerOn} fuel={station.TryGetComp<CompRefuelable>().Fuel}");
        var ids = gear.Select(t => t.ThingID).ToArray();
        var original = gear.Select(t => t.stackCount).ToArray();
        var hp = gear.Select(t => t.HitPoints).ToArray();
        Report("strip flag=" + DefDatabase<WorkGiverDef>.GetNamed("Strip").canBeDoneByMechs);
        bool standardJob = false;
        int elapsed;
        for (elapsed = 0; elapsed < 3600; elapsed++)
        {
            Find.TickManager.DoSingleTick();
            foreach (var pawn in map.mapPawns.AllPawnsSpawned.Where(p => p.def.defName == "PRFDrone"))
                if (pawn.CurJobDef == JobDefOf.Strip && pawn.CurJob.targetA.Thing == corpse) standardJob = true;
            if (!corpse.InnerPawn.AnythingToStrip()) break;
        }
        Report($"station final power={station.TryGetComp<CompPowerTrader>().PowerOn} fuel={station.TryGetComp<CompRefuelable>().Fuel}");
        Report($"strip +{elapsed+1} job={standardJob} remaining={corpse.InnerPawn.AnythingToStrip()} designated={map.designationManager.DesignationOn(corpse,DesignationDefOf.Strip)!=null}");
        for (int i = 0; i < gear.Length; i++)
            Report($"{ids[i]} spawned={gear[i].Spawned} destroyed={gear[i].Destroyed} count={gear[i].stackCount} hp={gear[i].HitPoints}");
        Check(standardJob && !corpse.InnerPawn.AnythingToStrip() && !corpse.Destroyed &&
            gear.Select((t, i) => t.Spawned && !t.Destroyed && t.stackCount == original[i] && t.HitPoints == hp[i] &&
                map.listerThings.AllThings.Count(x => x.ThingID == ids[i]) == 1).All(x => x), "autonomous Strip releases all original gear once");
    }
}
