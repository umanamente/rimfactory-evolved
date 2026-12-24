using System.Reflection;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Industry;
using ProjectRimFactory.SAL3.Things;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private static readonly string[] Recipes = ["Any", "Granite", "Any", "Marble"];
    private static readonly int[] ImportColumns = [-16, 6];
    private readonly Thing[] inputs = new Thing[4];

    private void RunRestart(RestartPlan plan, LoadedBuild build)
    {
        if (loaded != (plan.Step != 0)) throw new InvalidDataException("Unexpected new game or reload.");
        var inputHash = loaded ? RunRequest.Hash(RestartPlan.InputPath(build.Profile)) : null;
        if (inputHash != plan.InputSha256) throw new InvalidDataException("Unexpected save input.");

        PrepareStoneMap();
        if (!loaded) SetUpImportsAndDrills();
        // The same test-only environment applies in all three processes.
        var config = Drill(0).def.GetModExtension<DeepQuarryDefModExtension>();
        var hours = config.TickCount;
        var manager = map.GetComponent<BreakdownManager>();
        var parts = map.listerBuildings.allBuildingsColonist.Select(b => b.GetComp<CompBreakdownable>())
            .Where(c => c != null).ToList();
        foreach (var part in parts) manager.Deregister(part);
        config.TickCount = 0.01f;
        try
        {
            int start = loaded ? plan.StartTick : Find.TickManager.TicksGame;
            var result = new RestartResult(build, plan.Step, start, inputHash);
            Report($"{plan.Name} PID={build.Pid} start={start} entered={Find.TickManager.TicksGame} input={inputHash}");
            foreach (int offset in plan.Offsets)
            {
                // The first loaded snapshot must precede any manual tick, including a catch-up tick.
                if (!loaded || result.Samples.Count != 0)
                    ObserveUntil(result, offset);
                var sample = Snapshot(offset);
                result.Samples.Add(sample);
                Report($"+{offset} tick={sample.Tick} blocks={sample.BlocksOnMap} fuel={sample.Running.Fuel:R} progress={sample.Running.Progress}");
                if (offset == plan.SaveAt) SaveCheckpoint(plan, result);
                if (offset == 5000) AddOrder(0);
            }
            RunRequest.Write(Path.Combine(build.Profile, "game-result.json"), result);
            Report("COMPLETE");
        }
        finally
        {
            config.TickCount = hours;
            foreach (var part in parts) manager.Register(part);
        }
    }

    private void ObserveUntil(RestartResult result, int offset)
    {
        var watched = Enumerable.Range(0, Recipes.Length).SelectMany(i =>
            Bench(i).BillStack.Bills.Cast<Bill_Production>().Select(bill => (Lane: i + 1, Bill: bill))).ToArray();
        var previous = watched.Select(w => w.Bill.repeatCount).ToArray();
        int ticks = result.StartTick + offset - Find.TickManager.TicksGame;
        for (int tick = 0; tick < ticks; tick++)
        {
            Find.TickManager.DoSingleTick();
            for (int i = 0; i < watched.Length; i++)
            {
                var (lane, bill) = watched[i];
                if (bill.repeatCount == previous[i]) continue;
                var change = new BillChange(Find.TickManager.TicksGame - result.StartTick, lane,
                    bill.GetUniqueLoadID(), previous[i], bill.repeatCount);
                result.Changes.Add(change);
                Report(change.ToString());
                previous[i] = bill.repeatCount;
            }
        }
    }

    private void SaveCheckpoint(RestartPlan plan, RestartResult result)
    {
        SaveWithoutProbe(plan.SaveName);
        result.SaveTick = Find.TickManager.TicksGame;
        result.OutputSha256 = RunRequest.Hash(plan.OutputPath(result.Build.Profile));
        Report($"Saved {plan.SaveName} tick={result.SaveTick} sha256={result.OutputSha256}");
    }

    private void SaveWithoutProbe(string name)
    {
        // RimWorld serializes all game components. Omit the observer for the synchronous save only.
        var components = Current.Game.components;
        int index = components.IndexOf(this);
        components.RemoveAt(index);
        try
        {
            GameDataSaveLoader.SaveGame(name);
        }
        finally
        {
            components.Insert(index, this);
        }
    }

    private void PrepareStoneMap()
    {
        DebugSettings.enableStoryteller = false;
        if (loaded)
        {
            map = Find.CurrentMap;
            DebugSettings.unlimitedPower = true;
            return;
        }
        // Clearing the arena can expose an ancient danger. Remove its defenders only on the fresh map.
        var enemies = Find.CurrentMap.mapPawns.AllPawnsSpawned
            .Where(p => p.Faction?.HostileTo(Faction.OfPlayer) == true).ToArray();
        Report($"Removing {enemies.Length} hostile pawns before setup");
        foreach (var enemy in enemies) enemy.Destroy(DestroyMode.Vanish);
        PrepareMap(keepPawns: true);
        // Starting pawns are referenced by GameInfo and must remain in the save.
        int column = 0;
        foreach (var pawn in map.mapPawns.AllPawnsSpawned.Where(p => p.Faction == Faction.OfPlayer).ToArray())
        {
            pawn.Position = At(column++, 23);
            var wait = JobMaker.MakeJob(JobDefOf.Wait);
            wait.expiryInterval = 20000;
            pawn.jobs.StartJob(wait, JobCondition.InterruptForced);
        }
        for (int i = 0; i < Recipes.Length; i++)
        {
            var table = (Building_WorkTable)Place("TableStonecutter", BenchCell(i));
            Place("PRF_AutoCrafter", table.InteractionCell);
            AddOrder(i);
        }
    }

    private void SetUpImportsAndDrills()
    {
        foreach (int x in ImportColumns)
        {
            var station = At(x, -10);
            if (x < 0) Place("PRF_TypeOneAssembler_I", station);
            var database = (Building_RecipeHolder)Place("PRF_RecipeDatabase", At(x + 3, -10));
            if (x > 0) Place("PRF_TypeOneAssembler_I", station);
            Place("TableStonecutter", At(x + 3, -13));
            foreach (string rock in new[] { "Granite", "Marble" })
                database.QueuedRecipes.Add(StoneRecipe(rock));
        }
        foreach (int x in new[] { 0, 14 })
        {
            var fuel = Place("PRF_DeepQuarry_mkI", At(x, -2)).TryGetComp<CompRefuelable>();
            fuel.ConsumeFuel(fuel.Fuel);
            if (x == 0) fuel.Refuel(70);
        }
    }

    private static RecipeDef StoneRecipe(string suffix) => DefDatabase<RecipeDef>.GetNamed("Make_StoneBlocks" + suffix);
    private IntVec3 BenchCell(int lane) => At(-18 + 12 * lane, 10);
    private T AtCell<T>(IntVec3 cell, string def) where T : Thing
    {
        var things = cell.GetThingList(map);
        var matches = things.OfType<T>().Where(t => t.Position == cell && t.def.defName == def).ToArray();
        if (matches.Length != 1)
            throw new InvalidDataException($"Tick {Find.TickManager.TicksGame} at {cell}: expected one {def}, " +
                $"found {matches.Length}. Cell contents: {string.Join(", ", things.Select(t => t.ThingID))}");
        return matches[0];
    }
    private Building_WorkTable Bench(int lane) => AtCell<Building_WorkTable>(BenchCell(lane), "TableStonecutter");
    private Building_DeepQuarry Drill(int x) => AtCell<Building_DeepQuarry>(At(x, -2), "PRF_DeepQuarry_mkI");

    private void AddOrder(int lane)
    {
        var table = Bench(lane);
        table.BillStack.AddBill(new Bill_Production(StoneRecipe(Recipes[lane]))
        {
            repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1
        });
        inputs[lane] = Place(lane < 2 ? "ChunkGranite" : "ChunkMarble", table.InteractionCell + IntVec3.West);
        Report($"Issued lane={lane + 1} input={inputs[lane].ThingID} tick={Find.TickManager.TicksGame}");
    }

    // Observe the live owners, queues and references. Never reconstruct a missing link on load.
    private static T ReadMember<T>(object owner, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (var type = owner.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetField(name, flags) is { } field) return (T)field.GetValue(owner);
            if (type.GetProperty(name, flags) is { } property) return (T)property.GetValue(owner);
        }
        throw new MissingMemberException(owner.GetType().Name, name);
    }

    private void CheckArena(int offset)
    {
        var enemy = map.mapPawns.AllPawnsSpawned.FirstOrDefault(p =>
            p.Position.InHorDistOf(map.Center, 40) && p.Faction?.HostileTo(Faction.OfPlayer) == true);
        if (enemy != null) throw new InvalidDataException($"+{offset} hostile pawn {enemy.ThingID} at {enemy.Position}");
    }

    private MachineSample Snapshot(int offset)
    {
        CheckArena(offset);
        var items = map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
        var blocks = items.Where(t => t.def.defName.StartsWith("Blocks")).ToArray();
        var stones = new StoneState[4];
        for (int i = 0; i < stones.Length; i++)
        {
            var table = Bench(i);
            var sal = AtCell<Building_AutoMachineTool>(table.InteractionCell, "PRF_AutoCrafter");
            var target = ReadMember<SAL_TargetWorktable>(sal, "salTarget");
            var bills = table.BillStack.Bills.Cast<Bill_Production>().ToArray();
            var bill = bills[0];
            var active = ReadMember<Bill>(target, "bill");
            var held = ReadMember<List<Thing>>(target, "ingredients")?.SingleOrDefault();
            inputs[i] ??= held;
            bool working = held != null;
            bool bound = target.my_workTable == table && ReadMember<Building_AutoMachineTool>(target, "mySAL") == sal &&
                (working ? active == bills.Last() && held == inputs[i] && !held.Spawned && !held.Destroyed && held.stackCount == 1
                         : active == null) &&
                bills.All(b => b.recipe == StoneRecipe(Recipes[i]) && b.repeatMode == BillRepeatModeDefOf.RepeatCount) &&
                bills.Length == (i == 0 && offset > 5000 ? 2 : 1);
            int Count(string name) => blocks.Where(t => t.def.defName == name && t.Position.InHorDistOf(sal.Position, 5))
                .Sum(t => t.stackCount);
            stones[i] = new StoneState(table.ThingID, sal.ThingID, bill.GetUniqueLoadID(), bill.recipe.defName,
                bill.repeatCount, bills.Length == 2 ? bills[1].repeatCount : -1, ReadMember<WorkingState>(sal, "state").ToString(),
                working ? ReadMember<int>(sal, "ElapsedWorkTicks") : 0,
                bound, ReadMember<bool>(target, "HasReservation"),
                held?.ThingID, held?.def.defName, inputs[i]?.Destroyed == true, Count("BlocksGranite"), Count("BlocksMarble"),
                ReadMember<List<Thing>>(sal, "Products").Sum(t => t.stackCount));
        }
        return new MachineSample(offset, Find.TickManager.TicksGame, map.uniqueID, stones,
            ImportColumns.Select(InspectImport).ToArray(), InspectDrill(0), InspectDrill(14),
            blocks.Sum(t => t.stackCount), items.Count(t => inputs.Any(input => input?.ThingID == t.ThingID)));
    }

    private ImportState InspectImport(int x)
    {
        var db = AtCell<Building_RecipeHolder>(At(x + 3, -10), "PRF_RecipeDatabase");
        var assembler = AtCell<Building_SmartAssembler>(At(x, -10), "PRF_TypeOneAssembler_I");
        var listeners = ReadMember<List<IRecipeSubscriber>>(db, "recipeSubscribers");
        static string Names(IEnumerable<RecipeDef> recipes) => string.Join(",", recipes.Select(r => r.defName));
        return new ImportState(db.ThingID, assembler.ThingID, ReadMember<RecipeDef>(db, "workingRecipe")?.defName,
            db.ProgressLearning, Names(db.QueuedRecipes), Names(db.Recipes), Names(assembler.Recipes),
            listeners.Count, listeners.Contains(assembler));
    }

    private DrillState InspectDrill(int x)
    {
        var drill = Drill(x);
        return new DrillState(drill.ThingID, drill.GetComp<CompRefuelable>().Fuel, ReadMember<int>(drill, "productionTime"),
            ReadMember<int>(drill, "producedChunksTotal"));
    }
}
