using System.Reflection;
using System.Security.Cryptography;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

// Run with -rfe-refund in a fresh quicktest profile or load the transit save.
public sealed class SalRefund : GameComponent
{
    private bool pending, loaded;
    private Map Map => Find.CurrentMap;
    private const string Shell = "Shell_HighExplosive";
    private const string Belt = "PRF_Conveyor_Simple_I";
    private static int Tick => Find.TickManager.TicksGame;
    private static bool Enabled => GenCommandLine.CommandLineArgPassed("rfe-refund") &&
        GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) && !string.IsNullOrWhiteSpace(path);

    public SalRefund(Game game) { }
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

    private IntVec3 Origin => Map.Center + IntVec3.South;
    private IntVec3 Line(int step) => Origin + new IntVec3(0, 0, -step);
    private const int Length = 10;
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

        var recipe = DefDatabase<RecipeDef>.GetNamed("Make_" + Shell);
        if (!recipe.researchPrerequisite.IsFinished) Find.ResearchManager.FinishProject(recipe.researchPrerequisite, false);
        var bench = (Building_WorkTable)Place("TableMachining", Map.Center);
        var machine = (ThingWithComps)Place("PRF_AutoCrafter", bench.InteractionCell);
        var output = machine.AllComps.Single(c => c.GetType().Name == "CompOutputAdjustable");
        var slots = (List<IntVec3>)Field(output, "possibleOutputs");
        output.GetType().GetField("index", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(output, slots.IndexOf(Line(1)));
        Require((IntVec3)machine.GetType().GetMethod("OutputCell").Invoke(machine, null) == Line(1), "Wrong output");
        for (int i = 1; i <= Length; i++) Place(Belt, Line(i), 1, Rot4.South);
        var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, Map.zoneManager);
        Map.zoneManager.RegisterZone(zone);
        zone.settings.filter.SetDisallowAll();
        zone.settings.filter.SetAllow(ThingDef.Named(Shell), true);
        zone.AddCell(Line(Length + 1));
        var bill = new Bill_Production(recipe) { repeatMode = BillRepeatModeDefOf.TargetCount, targetCount = 1 };
        bill.SetIncludeGroup(zone.GetSlotGroup());
        bench.BillStack.AddBill(bill);
        var steel = Place("Steel", Origin + IntVec3.West, 30);
        var fuel = Place("Chemfuel", Origin + IntVec3.East, 30);
        Log($"bench={bench} machine={machine} output={Line(1)} target={Line(Length + 1)} UFT={recipe.UsesUnfinishedThing} inputs={steel.ThingID}:30 {fuel.ThingID}:30");
    }

    private static object Field(object target, string name) => target?.GetType()
        .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(target);
    private static void Require(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }
    private static string Describe(IEnumerable<Thing> items) =>
        string.Join(" ", items.Select(t => $"{t.ThingID}:{t.stackCount}@{t.PositionHeld}"));

    private void Run()
    {
        var sal = Origin.GetFirstThing(Map, ThingDef.Named("PRF_AutoCrafter"));
        var table = (Building_WorkTable)Map.Center.GetFirstThing(Map, ThingDef.Named("TableMachining"));
        var belts = Enumerable.Range(1, Length).Select(i => Line(i).GetFirstThing(Map, ThingDef.Named(Belt))).ToArray();
        var bill = (Bill_Production)table.BillStack.Bills.Single();
        int Count() => bill.recipe.WorkerCounter.CountProducts(bill);
        IEnumerable<Thing> Transit() => belts.SelectMany(b => ((IThingHolder)b).GetDirectlyHeldThings().Cast<Thing>());
        IEnumerable<Thing> Inputs() => Field(Field(sal, "salTarget"), "ingredients") as List<Thing> ?? [];
        IEnumerable<Thing> Floor(string name) => Map.listerThings.ThingsOfDef(ThingDef.Named(name))
            .Where(t => t.Position.InHorDistOf(Origin, 17));
        IEnumerable<Thing> Raw() => Floor("Steel").Concat(Floor("Chemfuel"));
        bool OnLine(Thing t) => belts.Any(b => b.Position == t.Position) || t.Position == Line(Length + 1);
        if (!loaded)
        {
            int deadline = Tick + 12000;
            while (Tick < deadline && (Raw().Any() || !Transit().Any() || !Inputs().Any()))
                Find.TickManager.DoSingleTick();
            Log($"second job inputs={Describe(Inputs())} floor={Describe(Raw())} transit={Describe(Transit())} shell={Describe(Floor(Shell))} count={Count()}");
            Require(!Raw().Any() && Inputs().Count() == 2 && Transit().Single().def.defName == Shell, "No overlap");
            // Occupied input cells leave the outgoing belt as the closest empty tile.
            foreach (var cell in CellRect.CenteredOn(Origin, 1))
                if (cell.z <= Origin.z && cell != Line(1)) Place("Silver", cell);
            Save("transit");
        }
        var full = GenCommandLine.CommandLineArgPassed("rfe-refund-full");
        var component = Map.components.SingleOrDefault(c => c.GetType().Name == "PRFMapComponent");
        IEnumerable<Thing> Pending() => Field(component, "unplacedCargo") as List<Thing> ?? [];
        if (full && loaded && Count() == 1)
        {
            var queued = Pending().ToArray();
            Log($"reloaded pending={Describe(queued)}");
            Require(queued.Length == 2 && !Inputs().Any(), "Missing queued refund");
            Release(queued);
            return;
        }
        if (full)
        {
            // Saturate the entire Near search area except the belt and its destination.
            foreach (var cell in GenRadial.RadialCellsAround(Origin, 13f, true))
                if (cell != Line(Length + 1) && !belts.Any(b => b.Position == cell) && cell.GetItemCount(Map) == 0)
                    Place("Silver", cell);
        }
        var cargo = Transit().Single();
        var inputs = Inputs().ToArray();
        Log($"before={Describe(inputs)} cargo={Describe(Transit())} zone={Count()} shouldDo={bill.ShouldDoNow()}");
        Require(inputs.Length == 2 && inputs.All(t => t.stackCount == 15) &&
            cargo.def.defName == Shell && cargo.stackCount == 1 && Count() == 0 && bill.ShouldDoNow(), "Invalid transit state");
        bool routed = false, delivered = false;
        string last = "";
        for (int i = 0; i < 2400; i++)
        {
            Find.TickManager.DoSingleTick();
            if (!delivered && Count() == 1)
            {
                delivered = true;
                Log($"delivered={Describe(Floor(Shell))} zone={Count()} shouldDo={bill.ShouldDoNow()}");
            }
            routed |= Transit().Any(t => t.def.defName != Shell) || Raw().Any(OnLine);
            string state = $"floor={Describe(Raw())} belt={Describe(Transit())} inputs={Describe(Inputs())}";
            if (state != last) Log(last = state);
        }
        int Total(string name) => Floor(name).Concat(Transit().Concat(Pending()).Where(t => t.def.defName == name))
            .Sum(t => t.stackCount);
        Log($"end zone={Count()} shells={Describe(Floor(Shell))} steel={Total("Steel")} fuel={Total("Chemfuel")} routed={routed}");
        Require(delivered && Count() == 1 && !bill.ShouldDoNow() && Floor(Shell).Single() == cargo &&
            !Inputs().Any(), "Target did not interrupt the next job");
        Require(!routed, "Refunded ingredient entered the product conveyor");
        if (full)
        {
            Log($"pending={Describe(Pending())}");
            Require(Pending().Count() == 2 && inputs.All(Pending().Contains), "Did not retain both refunds");
            Save("blocked");
            Release(inputs);
        }
        else CheckBalance(inputs);

        void Release(Thing[] expected)
        {
            for (int i = 0; i < 180; i++) Find.TickManager.DoSingleTick();
            Require(expected.All(Pending().Contains) && !Transit().Any() && !Raw().Any(), "Premature retry");
            foreach (var cell in new[] { Origin + IntVec3.West, Origin + IntVec3.East })
                cell.GetFirstThing(Map, ThingDef.Named("Silver")).DeSpawn();
            for (int i = 0; i < 600; i++) Find.TickManager.DoSingleTick();
            Log($"released={Describe(Raw())} pending={Describe(Pending())} belt={Describe(Transit())} shells={Describe(Floor(Shell))}");
            CheckBalance(expected);
        }

        void CheckBalance(Thing[] expected)
        {
            Require(!Transit().Any() && !Pending().Any() && Count() == 1 && Floor(Shell).Count() == 1 &&
                Raw().Count() == 2 && expected.All(t => Raw().Contains(t) && t.stackCount == 15) &&
                Floor("Steel").Count() == 1 && Floor("Chemfuel").Count() == 1, "Refund lost or duplicated ingredients");
        }
    }
}
