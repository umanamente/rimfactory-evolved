using System.Reflection;
using System.Text.Json;
using HarmonyLib;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;
using Verse.AI;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
internal static class MigrationMap
{
    internal const int Seed = 3005041;
    static MigrationMap()
    {
        if (!GenCommandLine.TryGetCommandLineArg("rfe-migration", out _) ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out _) ||
            !GenCommandLine.CommandLineArgPassed("quicktest")) return;
        new Harmony("umanamente.rfe.migrationtests.map").Patch(
            AccessTools.Method(typeof(Root_Play), nameof(Root_Play.SetupForQuickTestPlay)),
            prefix: new HarmonyMethod(typeof(MigrationMap), nameof(SeedWorld)),
            postfix: new HarmonyMethod(typeof(MigrationMap), nameof(Resize)));
    }

    private static void SeedWorld() => Rand.PushState(Seed);
    private static void Resize()
    {
        Find.GameInitData.mapSize = 101;
        Rand.PopState();
    }
}

public sealed partial class MigrationProbe : GameComponent
{
    private readonly bool seeded;
    private bool ready, loaded;
    private string run;
    private Migration plan;
    private readonly MigrationResult result = new();
    private static Map Map => Find.CurrentMap;
    private static int Tick => Find.TickManager.TicksGame;
    private static string Profile => GenFilePaths.SaveDataFolderPath;
    private static IntVec3 At(int x, int z) => Map.Center + new IntVec3(x, 0, z);
    private int start;
    private int Age => Tick - start;
    private bool Has(int n) => plan.Has(n);
    private bool NewOrder => plan.Stage == "restart2";
    private void Note(string detail) => result.Events.Add($"+{Age} {detail}");
    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidDataException(detail);
    }
    private readonly HashSet<string> failed = [];
    private void Check(bool ok, string detail)
    {
        if (!ok && failed.Add(detail)) result.Failures.Add($"+{Age} {detail}");
    }

    public MigrationProbe(Game game)
    {
        seeded = Current.Game == game && Scribe.mode == LoadSaveMode.LoadingVars &&
            GenCommandLine.TryGetCommandLineArg("rfe-migration", out _);
        if (seeded) Rand.PushState(MigrationMap.Seed);
    }

    public override void StartedNewGame() => Enter(false);
    public override void LoadedGame()
    {
        if (seeded) Rand.PopState();
        Enter(true);
    }

    private void Enter(bool resume)
    {
        if (!GenCommandLine.TryGetCommandLineArg("rfe-migration", out run) ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) ||
            string.IsNullOrEmpty(path) || !Guid.TryParseExact(run, "N", out _)) return;
        ready = true;
        loaded = resume;
        if (resume) Find.TickManager.Pause();
    }

    public override void GameComponentUpdate()
    {
        if (!ready || LongEventHandler.AnyEventNowOrWaiting || Map == null) return;
        ready = false;
        result.Events.Add($"Startup tick={Tick} speed={Find.TickManager.CurTimeSpeed} forcePaused={Find.TickManager.ForcePaused} " +
            $"windows={string.Join(",", Find.WindowStack.Windows.Select(w => w.GetType().Name))}");
        Find.TickManager.Pause();
        try
        {
            var request = Read<RunRequest>("request.json");
            plan = Read<Migration>("migration.json");
            var assembly = typeof(ProjectRimFactory_ModSettings).Assembly;
            result.Build = new LoadedBuild(run, Environment.ProcessId, VersionControl.CurrentVersionStringWithRev,
                LoadedModManager.RunningModsListForReading.Select(m => m.PackageId).ToArray(), Profile,
                assembly.Location, Hash(assembly.Location), Hash(typeof(MigrationProbe).Assembly.Location),
                assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
            result.Runtime = new()
            {
                ["RimWorld.exe"] = Hash(Environment.ProcessPath),
                ["Assembly-CSharp.dll"] = Hash(typeof(Game).Assembly.Location),
                ["Mods/Harmony/1.7/Assemblies/0Harmony.dll"] = Hash(typeof(Harmony).Assembly.Location)
            };
            plan.Verify(request, result.Build, Environment.ProcessId, result.Runtime);
            Require(loaded == (plan.Stage != "original") && (Migration.Cases.Contains(plan.Colony) || plan.Colony == Migration.Stone) &&
                Map.Size.x == 101 && Map.Size.z == 101, "Wrong entry, colony or map");
            if (loaded)
            {
                result.Input = Hash(RestartPlan.InputPath(Profile));
                Require(result.Input == plan.Input, "Unexpected save");
            }
            result.ProfileSettings = $"lite={ProjectRimFactory_ModSettings.PRF_LiteMode} " +
                $"fuzzy={ProjectRimFactory_ModSettings.PRF_UseFuzzySearch} cable={ProjectRimFactory_ModSettings.PRF_PlaceConveyorCable}";
            Check(result.ProfileSettings == "lite=False fuzzy=True cable=True", "Unexpected fresh profile defaults");
            DebugSettings.enableStoryteller = false;
            DebugSettings.unlimitedPower = false;
            Rand.PushState(MigrationMap.Seed);
            try { Execute(); }
            finally { Rand.PopState(); }
        }
        catch (Exception e) { result.Error = e.ToString(); }
        finally
        {
            Write(Path.Combine(Profile, "observed.json"), result);
            UnityEngine.Application.Quit();
        }
    }

    private static T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(Profile, name)));
    private static T Field<T>(object obj, string name) => (T)AccessTools.Field(obj.GetType(), name).GetValue(obj);

    private void Execute()
    {
        start = Tick;
        if (!loaded)
        {
            Prepare();
            if (Has(1)) BuildBase();
            BuildOther();
            Map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
            Map.reachability.ClearCache();
            Map.powerNetManager.UpdatePowerNetsAndConnections_First();
            for (int i = 0; i < 1600 && !Live(); i++) Step();
            Require(Live(), "Grid did not power up: " + string.Join(", ", Map.listerBuildings.allBuildingsColonist
                .Where(b => b.GetComp<CompPowerTrader>() is { } p && (p.PowerNet == null || !p.PowerOn))
                .Select(b => b.ThingID + " net=" + (b.GetComp<CompPowerTrader>().PowerNet != null))));
            start = Tick;
            StartWork();
            Save();
            return;
        }
        if (Has(2)) TrackStorage();
        if (Has(4)) TrackFarm();
        Capture("entry");
        Step();
        Capture("first");
        if (plan.Stage == "restart1")
        {
            while (Age < 120) Step();
            FinishOther();
            Save();
            return;
        }
        if (Has(1)) SubmitBase();
        ResumeWork();
        while (Age < (Has(3) ? 7000 : Has(4) ? 4800 : 1500)) Step();
        if (Has(1)) VerifyBase();
        FinishOther();
        Capture("end");
        if (plan.Stage == "migration")
        {
            if (Has(1)) ChangePorts();
            Save();
        }
    }

    private void BuildOther()
    {
        if (Has(2)) BuildStorage();
        if (Has(3)) BuildLine();
        if (Has(4)) BuildFarm();
    }

    private void StartWork()
    {
        if (Has(3)) StartLine();
        if (Has(4)) StartFarm();
        if (Has(2)) StartStorage();
        if (Has(3)) BlockOutput();
    }

    private void ResumeWork()
    {
        if (Has(4) && NewOrder) OrderTree(13);
        if (Has(2)) ResumeStorage();
        if (Has(3)) ResumeLine();
    }

    private void AuditOther()
    {
        if (Has(2)) AuditStorage();
        if (Has(3) && (loaded || Bench.BillStack.Count > 0)) AuditLine();
        if (Has(4) && loaded) AuditFarm();
    }

    private void FinishOther()
    {
        if (Has(2)) FinishStorage();
        if (Has(3)) FinishLine();
        if (Has(4)) FinishFarm();
    }

    private void CaptureOther(Dictionary<string, string> state)
    {
        if (Has(2)) CaptureStorage(state);
        if (Has(3)) CaptureLine(state);
        if (Has(4)) CaptureFarm(state);
    }

    private void Step()
    {
        int tick = Tick;
        Find.TickManager.DoSingleTick();
        Require(Tick == tick + 1, "Simulation stalled");
        AuditOther();
    }

    private void Capture(string name)
    {
        var state = new Dictionary<string, string>
        {
            ["map"] = $"{Find.World.info.seedString}/{Map.uniqueID}/{Map.Tile}/{Map.Size}",
            ["buildings"] = string.Join(",", Map.listerBuildings.allBuildingsColonist
                .Where(b => b.def.defName is not "HiddenConduit").OrderBy(b => b.thingIDNumber)
                .Select(b => $"{b.ThingID}@{b.Position}/{b.Rotation.AsInt}")),
            ["fuel"] = string.Join(",", Generators.Select(g => g.GetComp<CompRefuelable>().Fuel.ToString("R")))
        };
        if (Has(1)) CaptureBase(state);
        CaptureOther(state);
        result.Samples.Add(new Snapshot(name, Tick, state));
    }

    private void Save()
    {
        Capture("saved");
        var components = Current.Game.components;
        int index = components.IndexOf(this);
        components.RemoveAt(index);
        try { GameDataSaveLoader.SaveGame("checkpoint"); }
        finally { components.Insert(index, this); }
        result.Output = Hash(Migration.Save(Profile));
        Require(Tick == result.Samples.Last().Tick, "Tick changed during save");
    }

    private static IEnumerable<Building> Generators => Map.listerBuildings.allBuildingsColonist
        .Where(b => b.def.defName == "ChemfuelPoweredGenerator").OrderBy(b => b.thingIDNumber);
    private static bool Live() => Map.listerBuildings.allBuildingsColonist.Where(b => b.def.defName.StartsWith("PRF_"))
        .All(b => b.GetComp<CompPowerTrader>() is not { } power || power.PowerNet != null && power.PowerOn);

    private static T Build<T>(string defName, int x, int z, Rot4? facing = null) where T : Building
    {
        var def = ThingDef.Named(defName);
        var b = (T)ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        b.SetFactionDirect(Faction.OfPlayer);
        if (defName != "HiddenConduit" && b.GetComp<CompPowerTrader>() != null)
            for (int j = z; j <= 32; j++) Wire(x, j);
        return (T)GenSpawn.Spawn(b, At(x, z), Map, facing ?? Rot4.North);
    }

    private static void Wire(int x, int z)
    {
        if (At(x, z).GetFirstThing(Map, ThingDef.Named("HiddenConduit")) == null)
            Build<Building>("HiddenConduit", x, z);
    }

    private static T At<T>(int x, int z) where T : Thing =>
        At(x, z).GetThingList(Map).OfType<T>().Single(t => t.Position == At(x, z));
    private static Thing Item(string name, int count, IntVec3 cell)
    {
        var thing = ThingMaker.MakeThing(ThingDef.Named(name));
        thing.stackCount = count;
        return GenSpawn.Spawn(thing, cell, Map);
    }

    private void Prepare()
    {
        Map.Biome.constantOutdoorTemperature = 21;
        Find.TickManager.DebugSetTicksGame(Tick + (int)(UnityEngine.Mathf.Repeat(0.5f - GenLocalDate.DayPercent(Map), 1f) * 60000));
        foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray())
        {
            if (pawn.Faction?.HostileTo(Faction.OfPlayer) == true) { pawn.Destroy(); continue; }
            pawn.Position = At(-35 + pawn.thingIDNumber % 70, 42);
            pawn.Notify_Teleported(false);
            if (pawn.Faction != Faction.OfPlayer) continue;
            pawn.workSettings?.DisableAll();
            var job = JobMaker.MakeJob(JobDefOf.Wait);
            job.expiryInterval = 30000;
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
        }
        foreach (var zone in Map.zoneManager.AllZones.ToArray()) zone.Delete();
        foreach (var c in CellRect.CenteredOn(Map.Center, 38))
        {
            Map.roofGrid.SetRoof(c, null);
            Map.fogGrid.Unfog(c);
            foreach (var t in c.GetThingList(Map).ToArray())
                if (t.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                    t.DeSpawn();
            if (c.GetTerrain(Map).layerable) Map.terrainGrid.RemoveTopLayer(c, false);
            Map.terrainGrid.SetTerrain(c, TerrainDefOf.Soil);
            Map.snowGrid.SetDepth(c, 0);
            Map.areaManager.Home[c] = true;
        }
        foreach (var t in Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToArray())
            if (t.def.category == ThingCategory.Item) t.DeSpawn();
        Map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
        for (int x = -33; x <= 33; x++) Wire(x, 32);
        for (int x = -24; x <= 24; x += 4)
            Build<Building>("ChemfuelPoweredGenerator", x, 33).GetComp<CompRefuelable>().Refuel(30);
    }
}
