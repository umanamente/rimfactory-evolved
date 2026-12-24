using System.Reflection;
using System.Security.Cryptography;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

// Run with -rfe-puller in a fresh quicktest profile or load a copy of the initial or blocked save.
public sealed class PullerDelivery : GameComponent
{
    private bool pending, loaded;
    private Map Map => Find.CurrentMap;
    private const string Puller = "PRF_SimplePuller_I";
    private const string Belt = "PRF_Conveyor_Simple_I";
    private static int Tick => Find.TickManager.TicksGame;
    private static bool Enabled => GenCommandLine.CommandLineArgPassed("rfe-puller") &&
        GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) && !string.IsNullOrWhiteSpace(path);

    public PullerDelivery(Game game) { }
    public override void StartedNewGame() => pending = Enabled && GenCommandLine.CommandLineArgPassed("quicktest");
    public override void LoadedGame()
    {
        if (Enabled) { Find.TickManager.Pause(); pending = loaded = true; }
    }

    private static void Log(string line) => File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath,
        "results.txt"), $"{Tick} {line}{Environment.NewLine}");

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Map == null) return;
        pending = false;
        try
        {
            Find.TickManager.Pause();
            DebugSettings.unlimitedPower = true;
            DebugSettings.enableStoryteller = false;
            Log($"pid={Environment.ProcessId} loaded={loaded} game={VersionControl.CurrentVersionStringWithRev}");
            Log(string.Join(",", LoadedModManager.RunningModsListForReading.Select(m => m.PackageId)));
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a =>
                a.GetName().Name is "ProjectRimFactory" or "0Harmony" || a == GetType().Assembly))
                Log($"{assembly.Location} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location)))}");
            if (!loaded) Prepare();
            Run();
            Log("PASS");
        }
        catch (Exception e) { Log("FAIL " + e); }
        finally { UnityEngine.Application.Quit(); }
    }

    private void Save(string name)
    {
        var components = Current.Game.components;
        int index = components.IndexOf(this);
        components.RemoveAt(index);
        try { GameDataSaveLoader.SaveGame(name); }
        finally { components.Insert(index, this); }
    }

    private Thing Place(string name, IntVec3 cell, int count = 1, Rot4? rotation = null)
    {
        var def = ThingDef.Named(name);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        thing.stackCount = count;
        if (thing is Building)
        {
            thing.SetFactionDirect(Faction.OfPlayer);
            if (thing.TryGetComp<CompPowerTrader>() != null) Place("PowerConduit", cell);
        }
        GenSpawn.Spawn(thing, cell, Map, rotation ?? Rot4.North);
        if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return thing;
    }

    private IntVec3 Cell(int row, int x = 0) => Map.Center + new IntVec3(x, 0, row * 8 - 8);
    // Full belt, partial merge, then a plain output cell as the control.
    private static readonly int[] Loads = [75, 70, 0];

    private void Prepare()
    {
        // Keep the starting colonists in the save, outside the test area.
        int x = -15;
        foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray())
        {
            if (pawn.Faction?.HostileTo(Faction.OfPlayer) == true)
            {
                pawn.Destroy(DestroyMode.Vanish);
                continue;
            }
            pawn.Position = Map.Center + new IntVec3(x++ % 30, 0, 25);
            pawn.Notify_Teleported(false);
            if (pawn.Faction != Faction.OfPlayer) continue;
            pawn.workSettings?.DisableAll();
            var wait = JobMaker.MakeJob(JobDefOf.Wait);
            wait.expiryInterval = 30000;
            pawn.jobs.StartJob(wait, JobCondition.InterruptForced);
        }
        foreach (var cell in CellRect.CenteredOn(Map.Center, 18))
        {
            Map.roofGrid.SetRoof(cell, null);
            Map.fogGrid.Unfog(cell);
            foreach (var t in cell.GetThingList(Map).ToArray())
                if (t.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                    t.DeSpawn();
            Map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
        }

        for (int row = 0; row < Loads.Length; row++)
        {
            var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, Map.zoneManager);
            Map.zoneManager.RegisterZone(zone);
            zone.AddCell(Cell(row, -1));
            zone.settings.filter.SetDisallowAll();
            zone.settings.filter.SetAllow(ThingDefOf.Steel, true);
            var arm = Place(Puller, Cell(row), 1, Rot4.East);
            var settings = ((IStoreSettingsParent)arm).GetStoreSettings();
            settings.filter.SetDisallowAll();
            settings.filter.SetAllow(ThingDefOf.Steel, true);
            if (Loads[row] == 0) continue;
            Place(Belt, Cell(row, 1), 1, Rot4.East);
            Place("Steel", Cell(row, 1), Loads[row]);
            Place("WoodLog", Cell(row, 2), 75);
        }
        Advance(300);
        for (int row = 0; row < Loads.Length; row++)
        {
            var arm = Cell(row).GetFirstThing(Map, ThingDef.Named(Puller));
            var item = Place("Steel", Cell(row, -1), 37);
            arm.GetType().GetField("active", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(arm, true);
            var output = (IntVec3)arm.GetType().GetMethod("OutputCell").Invoke(arm, null);
            Require(output == Cell(row, 1), "Wrong output");
            Log($"row={row} arm={arm.ThingID} source={item.ThingID}:37 output={output}");
        }
        Save("initial");
    }

    private static void Advance(int ticks)
    {
        for (int i = 0; i < ticks; i++) Find.TickManager.DoSingleTick();
    }
    private static void Require(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    private static object Field(Thing thing, string name) => thing.GetType()
        .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(thing);
    private static string Describe(IEnumerable<Thing> items) =>
        string.Join(" ", items.Select(t => $"{t.ThingID}:{t.stackCount}@{t.PositionHeld}"));

    private void Run()
    {
        var last = new string[Loads.Length];
        var spilled = new bool[Loads.Length];
        var delivered = new int[Loads.Length];
        var previous = new Thing[Loads.Length];
        var arms = Loads.Select((_, row) => Cell(row).GetFirstThing(Map, ThingDef.Named(Puller))).ToArray();
        var belts = Loads.Select((_, row) => Cell(row, 1).GetFirstThing(Map, ThingDef.Named(Belt)) as IThingHolder).ToArray();
        IEnumerable<Thing> Held(int row) => Field(arms[row], "working") is Thing t ? [t] :
            (List<Thing>)Field(arms[row], "Products");
        IEnumerable<Thing> BeltItems(int row) => belts[row]?.GetDirectlyHeldThings().Cast<Thing>() ?? [];
        IEnumerable<Thing> Floor(int row) => Map.listerThings.ThingsOfDef(ThingDefOf.Steel)
            .Where(t => t.Position.InHorDistOf(Cell(row), 3));
        void Observe(bool blocked)
        {
            for (int row = 0; row < Loads.Length; row++)
            {
                var held = Held(row).ToArray();
                var belt = BeltItems(row).ToArray();
                var floor = Floor(row).ToArray();
                var phase = arms[row].GetType().GetProperty("State", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(arms[row]);
                string state = $"row={row} state={phase} arm={Describe(held)} belt={Describe(belt)} floor={Describe(floor)}";
                if (last[row] != state) Log(last[row] = state);
                var all = held.Concat(belt).Concat(floor).ToArray();
                Require(all.Sum(t => t.stackCount) == 37 + Loads[row] &&
                    all.Distinct().Count() == all.Length && all.All(t => !t.Destroyed), "Lost or duplicated steel: " + state);
                if (Loads[row] == 0) continue;
                if (floor.Any(t => t.Position == Cell(row, 1) || t.Position == Cell(row))) spilled[row] = true;
                if (blocked) continue;
                var output = floor.SingleOrDefault(t => t.Position == Cell(row, 2));
                if (output == null || previous[row] == output) continue;
                previous[row] = output;
                delivered[row]++;
                // Collect the first delivery so that the remainder can exit.
                if (delivered[row] == 1)
                {
                    output.DeSpawn();
                    GenSpawn.Spawn(output, Cell(row, 3), Map);
                }
            }
        }

        Observe(true);
        bool restart = loaded && GenCommandLine.CommandLineArgPassed("rfe-puller-restart");
        if (!restart)
        {
            for (int i = 0; i < 2000; i++)
            {
                Advance(1);
                Observe(true);
            }
            Save("blocked");
        }
        for (int i = 0; i < 240; i++)
        {
            Advance(1);
            Observe(true);
        }
        bool retained = true;
        for (int row = 0; row < 2; row++)
        {
            int buffered = Held(row).Sum(t => t.stackCount);
            int carried = BeltItems(row).Sum(t => t.stackCount);
            Log($"blocked row={row} held={buffered} carried={carried} loose={Describe(Floor(row))} spill={spilled[row]}");
            retained &= carried == 75 && buffered == Loads[row] + 37 - carried && !Floor(row).Any();
            Cell(row, 2).GetFirstThing(Map, ThingDef.Named("WoodLog")).DeSpawn();
        }
        for (int i = 0; i < 1500; i++)
        {
            Advance(1);
            Observe(false);
        }
        for (int row = 0; row < 2; row++)
        {
            Log($"released row={row} deliveries={delivered[row]} floor={Describe(Floor(row))} spill={spilled[row]}");
            Require(delivered[row] == 2 && !Held(row).Any() && !BeltItems(row).Any() &&
                Floor(row).Single(t => t.Position == Cell(row, 3)).stackCount == 75 &&
                Floor(row).Single(t => t.Position == Cell(row, 2)).stackCount == 37 + Loads[row] - 75,
                "Unexpected delivery count or amount");
        }
        Require(Floor(2).Single().Position == Cell(2, 1) && Floor(2).Single().stackCount == 37,
            "Plain ground output did not deliver");
        Require(!spilled.Any(v => v), "Pulled steel dropped on the occupied belt cell");
        Require(retained, "Puller did not retain the rejected stack");
    }
}
