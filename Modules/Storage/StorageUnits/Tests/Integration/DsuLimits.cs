using System.Reflection;
using System.Security.Cryptography;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

// Run only in a new disposable profile with -rfe-dsu-limits.
public sealed class DsuLimits : GameComponent
{
    private bool pending;
    private bool loaded;
    private bool correct = true;
    private Map Map => Find.CurrentMap;
    private static ThingDef Cloth => ThingDefOf.Cloth;
    private static ThingDef Hat => ThingDef.Named("Apparel_Tuque");
    private static RecipeDef Recipe => DefDatabase<RecipeDef>.GetNamed("Make_Apparel_Tuque");
    private static FieldInfo SmartAccess => typeof(Building_AdvancedStorageUnitIOPort)
        .GetField("machineAccess", BindingFlags.Instance | BindingFlags.NonPublic);
    private static int Tick => Find.TickManager.TicksGame;
    private static void LogLine(string line) => File.AppendAllText(
        Path.Combine(GenFilePaths.SaveDataFolderPath, "dsu-results.txt"), line + Environment.NewLine);

    public DsuLimits(Game game) { }
    public override void StartedNewGame() => pending = Enabled && GenCommandLine.CommandLineArgPassed("quicktest");
    public override void LoadedGame()
    {
        if (Enabled) { Find.TickManager.Pause(); pending = loaded = true; }
    }
    private static bool Enabled => GenCommandLine.CommandLineArgPassed("rfe-dsu-limits") &&
        GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) && !string.IsNullOrWhiteSpace(path);

    public override void GameComponentUpdate()
    {
        if (!pending || LongEventHandler.AnyEventNowOrWaiting || Map == null) return;
        pending = false;
        try
        {
            Find.TickManager.Pause();
            DebugSettings.unlimitedPower = true;
            DebugSettings.enableStoryteller = false;
            LogLine($"PID={Environment.ProcessId} tick={Tick} loaded={loaded} game={VersionControl.CurrentVersionStringWithRev}");
            foreach (var assembly in new[] { typeof(Building_MassStorageUnit).Assembly, typeof(HarmonyLib.Harmony).Assembly, GetType().Assembly })
                LogLine($"{assembly.Location} SHA256={Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location)))}");
            LogLine(string.Join(",", LoadedModManager.RunningModsListForReading.Select(m => m.PackageId)));
            if (!loaded)
            {
                Prepare();
                foreach (var lane in Lanes) Setup(lane);
                Save("initial");
                foreach (var lane in Lanes) Stage(lane, 40, 20, 1);
                Save();
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-dsu-first"))
            {
                foreach (var lane in Lanes) Stage(lane, 40, 20, 1);
                Save();
            }
            else if (GenCommandLine.CommandLineArgPassed("rfe-dsu-final"))
            {
                foreach (var lane in Lanes)
                {
                    Measure(lane, "second reload", 0);
                    Products(lane, 2);
                }
                Advance(120);
                foreach (var lane in Lanes) Measure(lane, "second reload +120", 0);
            }
            else
            {
                foreach (var lane in Lanes)
                {
                    Measure(lane, "first reload", 20);
                    Products(lane, 1);
                    Stage(lane, 20, 0, 2);
                }
                Save();
            }
            LogLine(correct ? "PASS" : "FAIL: measured warehouse limits or conservation");
        }
        catch (Exception ex) { LogLine("ERROR " + ex); }
        finally { UnityEngine.Application.Quit(); }
    }

    private sealed record Lane(string Name, bool Assembler, bool Smart, int X, int Z);
    private static IEnumerable<Lane> Lanes
    {
        get
        {
            yield return new("SAL/direct", false, false, -16, -14);
            yield return new("assembler/direct", true, false, 14, -14);
            if (SmartAccess == null) yield break;
            yield return new("SAL/smart", false, true, -16, 14);
            yield return new("assembler/smart", true, true, 14, 14);
        }
    }
    private IntVec3 At(Lane lane) => Map.Center + new IntVec3(lane.X, 0, lane.Z);
    private Building_MassStorageUnit Store(Lane lane) => Map.listerBuildings.AllBuildingsColonistOfClass<Building_MassStorageUnit>()
        .Single(b => b.RenamableLabel == lane.Name);
    private Building Workbench(Lane lane) => At(lane).GetThingList(Map)
        .OfType<Building>().Single(b => b is Building_WorkTable || b is Building_DynamicBillGiver);
    private BillStack Bills(Lane lane) => ((IBillGiver)Workbench(lane)).BillStack;

    private void Prepare()
    {
        // The starting colonists are referenced by GameInfo. Keep them alive
        // but outside all pickup ranges throughout the checkpoints.
        int column = 0;
        foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray())
        {
            if (pawn.Faction?.HostileTo(Faction.OfPlayer) == true)
            {
                pawn.Destroy(DestroyMode.Vanish);
                continue;
            }
            pawn.Position = Map.Center + new IntVec3(-30 + column++ % 60, 0, 34);
            pawn.Notify_Teleported(false);
            if (pawn.Faction != Faction.OfPlayer) continue;
            pawn.workSettings?.DisableAll();
            var wait = JobMaker.MakeJob(JobDefOf.Wait);
            wait.expiryInterval = 30000;
            pawn.jobs.StartJob(wait, JobCondition.InterruptForced);
        }
        foreach (var cell in CellRect.CenteredOn(Map.Center, 35))
        {
            Map.roofGrid.SetRoof(cell, null);
            Map.fogGrid.Unfog(cell);
            foreach (var thing in cell.GetThingList(Map).ToArray())
                if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                    thing.DeSpawn();
            Map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
        }
        var research = DefDatabase<ResearchProjectDef>.GetNamed("ComplexClothing");
        if (!research.IsFinished) Find.ResearchManager.FinishProject(research, false);
    }

    private Building Place(string name, IntVec3 cell)
    {
        var def = ThingDef.Named(name);
        var building = (Building)ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        building.SetFactionDirect(Faction.OfPlayer);
        if (building.TryGetComp<CompPowerTrader>() != null) Place("PowerConduit", cell);
        GenSpawn.Spawn(building, cell, Map, Rot4.North);
        if (building.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return building;
    }

    private void Setup(Lane lane)
    {
        Building machine;
        IEnumerable<IntVec3> InputCells()
        {
            if (machine is Building_DynamicBillGiver assembler) return assembler.IngredientStackCells;
            return ((IRange)machine).GetAllTargetCells();
        }

        if (lane.Assembler)
        {
            var assembler = (Building_SmartAssembler)Place("PRF_TypeTwoAssembler_I", At(lane));
            assembler.Recipes.Add(Recipe);
            machine = assembler;
        }
        else
        {
            var bench = (Building_WorkTable)Place("ElectricTailoringBench", At(lane));
            machine = Place("PRF_AutoCrafter", bench.InteractionCell);
        }
        var comp = machine.GetComp<CompPowerWorkSetting>();
        comp.SupplyPowerForRange = comp.MaxPowerForRange;
        var range = InputCells().ToHashSet();
        var placeable = range.Where(c => c.InBounds(Map) &&
            GenAdj.OccupiedRect(c, Rot4.North, ThingDef.Named("PRF_DigitalStorageUnit_I").Size).Cells.All(p =>
                p.InBounds(Map) && p.GetEdifice(Map) == null)).OrderBy(c => c.DistanceToSquared(machine.Position)).ToArray();
        var local = placeable.First();
        var remote = At(lane) + new IntVec3(lane.X < 0 ? -11 : 11, 0, 0);
        var store = (Building_MassStorageUnit)Place("PRF_DigitalStorageUnit_I", lane.Smart ? remote : local);
        store.RenamableLabel = lane.Name;
        store.GetStoreSettings().filter.SetAllow(Cloth, true);
        var cargo = ThingMaker.MakeThing(Cloth);
        cargo.stackCount = 40;
        store.GetComp<CompPowerTrader>().PowerOn = true;
        cargo.Position = store.Position;
        store.HandleNewItem(cargo);
        var gold = ThingMaker.MakeThing(ThingDefOf.Gold);
        gold.stackCount = 7;
        gold.Position = store.Position;
        store.HandleNewItem(gold);
        Require(store.StoredItems.Contains(cargo) && cargo.Position == store.Position, lane.Name + " stock placed in DSU centre");
        if (lane.Smart)
        {
            Require(!store.AllSlotCells().Any(range.Contains), lane.Name + " DSU outside pickup range");
            var port = (Building_AdvancedStorageUnitIOPort)Place("PRF_IOPort_II", local);
            SmartAccess.SetValue(port, true);
            port.BoundStorageUnit = store;
        }
        else Require(range.Contains(store.Position), lane.Name + " DSU centre in pickup range");
        Measure(lane, "initial", 40);
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    private void Observe(bool ok, string message)
    {
        correct &= ok;
        LogLine($"{(ok ? "OK" : "MISMATCH")} tick={Tick} {message}");
    }
    private static int Physical(Building_MassStorageUnit store, ThingDef def) => store.AllSlotCells()
        .SelectMany(c => c.GetThingList(store.Map)).Distinct()
        .Where(t => t.def == def).Sum(t => t.stackCount);

    private void Measure(Lane lane, string phase, int expected)
    {
        var store = Store(lane);
        var physical = Physical(store, Cloth);
        var list = store.StoredItems.Where(t => t.def == Cloth).Sum(t => t.stackCount);
        var threshold = store.ItemIsLimit(Cloth, false, expected + 1);
        var at = store.ItemIsLimit(Cloth, false, expected);
        var stacks = store.ItemIsLimit(Cloth, true, 1);
        var raw = typeof(Building_MassStorageUnit).GetField("itemCounts", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(store) as Dictionary<ThingDef, int>;
        string cached = raw == null ? "-" : raw.GetValueOrDefault(Cloth).ToString();
        Observe(physical == expected && list == expected && Physical(store, ThingDefOf.Gold) == 7 && (raw == null || raw.GetValueOrDefault(Cloth) == expected) && !threshold && at && stacks == (expected > 0),
            $"{lane.Name} {phase} physical={physical} listed={list} cache={cached} expected={expected} at{expected}={at} at{expected + 1}={threshold} stack1={stacks}");
    }

    private void Stage(Lane lane, int before, int after, int products)
    {
        var bills = Bills(lane);
        var bill = new Bill_ProductionWithUft(Recipe) { repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1 };
        bill.ingredientFilter.SetDisallowAll();
        bill.ingredientFilter.SetAllow(Cloth, true);
        bills.AddBill(bill);
        var start = Tick;
        while (Physical(Store(lane), Cloth) == before && Tick - start < 1000) Advance(1);
        Require(Physical(Store(lane), Cloth) == after, $"{lane.Name} failed to take {before - after} cloth after {Tick-start} ticks");
        Measure(lane, "immediate take", after);
        Advance(60);
        Measure(lane, "+60 ticks", after);
        while (bill.repeatCount > 0 && Tick - start < 8000) Advance(1);
        Require(bill.repeatCount == 0, lane.Name + " order not completed");
        Advance(100);
        Products(lane, products);
        Measure(lane, "completed", after);
    }

    private void Products(Lane lane, int expected)
    {
        var bench = Workbench(lane);
        var machine = lane.Assembler ? bench : ((Building_WorkTable)bench).InteractionCell.GetFirstThing<Building_AutoMachineTool>(Map);
        // A non-stackable hat can occupy the output cell. The next completed
        // product then remains in the machine's serialized output buffer.
        var field = machine.GetType().GetField(lane.Assembler ? "ThingQueue" : "Products",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var buffer = ((IEnumerable<Thing>)field.GetValue(machine)).Where(t => t.def == Hat).ToArray();
        var floor = Map.listerThings.ThingsOfDef(Hat).Where(t => t.Position.DistanceTo(At(lane)) < 12).ToArray();
        var hats = floor.Concat(buffer).ToArray();
        Observe(hats.Select(t => t.ThingID).Distinct().Count() == hats.Length &&
            hats.Sum(t => t.stackCount) == expected && hats.All(t => t.Stuff == Cloth && !t.Destroyed),
            $"{lane.Name} hats={hats.Sum(t => t.stackCount)} floor={floor.Length} buffered={buffer.Length} expected={expected} cloth={hats.All(t => t.Stuff == Cloth)}");
    }
    private static void Advance(int n)
    {
        for (int i = 0; i < n; i++) Find.TickManager.DoSingleTick();
    }
    private void Save(string name = "checkpoint")
    {
        var components = Current.Game.components;
        int index = components.IndexOf(this);
        components.RemoveAt(index);
        try { GameDataSaveLoader.SaveGame(name); }
        finally { components.Insert(index, this); }
    }

}
