using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

// Bills and meals supplied by a storage unit the pawn can only use through a port.
// The game chooses and runs the jobs. Expectations describe the intended behavior.
// Add -ports-case=<group>[,<group>] to -ports-probe to run some groups only:
// reach, food, near, denied, bill1, bill2, ports, interrupted, bypass.
internal sealed partial class RemotePortJobs(Map map, Action<bool, string> check, Action<string> report)
{
    private const string FoodPatch = "ProjectRimFactory.Common.HarmonyPatches.Patch_FoodUtility_SpawnedFoodSearchInnerScan";

    private sealed record Setup(string Name, bool Sealed, bool Option)
    {
        // The nearest port in a straight line is walled in or belongs to another storage unit.
        public bool NearSealed, NearForeign;
        public string PortFault;
        // Build the bill job without the ingredient search.
        public bool Bypass;
        // A second free port of the same unit, a bench next to the port, two stacks of one kind.
        public bool SecondPort, BenchAtPort, TwoStacks;
        public string Interrupt;
        // A less preferred food that the search visits after the meal.
        public bool ExtraFood;
    }

    private readonly Dictionary<string, int> stocked = [];
    private readonly List<Thing> stock = [];
    private readonly HashSet<Building_AdvancedStorageUnitIOPort> visited = [];
    private readonly HashSet<string> jobs = [];
    private readonly List<string> ends = [];
    private readonly List<string> deliveries = [];
    private Setup setup;
    private Pawn pawn;
    private Building_MassStorageUnitPowered store;
    private Building_AdvancedStorageUnitIOPort near, port;
    private int started;
    private string lastJob;

    private static string TracePath => Path.Combine(GenFilePaths.SaveDataFolderPath, "ports-jobs.txt");
    private int Age => Find.TickManager.TicksGame - started;
    private IntVec3 At(int x, int z) => map.Center + new IntVec3(x, 0, z);
    private static ThingDef Rice => ThingDef.Named("RawRice");
    private static ThingDef Meat => ThingDef.Named("Meat_Cow");
    private static ThingDef Meal => ThingDef.Named("MealSimple");
    private void Trace(string text) => File.AppendAllText(TracePath, $"[{setup.Name}] +{Age} {text}{Environment.NewLine}");

    internal static bool Selected(string group) =>
        !GenCommandLine.TryGetCommandLineArg("ports-case", out var only) || only.Split(',').Contains(group);

    internal void Run()
    {
        bool unlimited = DebugSettings.unlimitedPower;
        var observer = new Harmony("umanamente.rfe.machinetests.portjobs");
        observer.Patch(AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob)),
            prefix: new HarmonyMethod(typeof(RemotePortJobs), nameof(JobStarts)) { priority = Priority.First });
        observer.Patch(AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.EndCurrentJob)),
            prefix: new HarmonyMethod(typeof(RemotePortJobs), nameof(JobEnds)) { priority = Priority.First });
        observer.Patch(AccessTools.Method(typeof(Building_AdvancedStorageUnitIOPort), "PlaceThingNow", [typeof(Thing), typeof(Pawn), typeof(Job)]),
            prefix: new HarmonyMethod(typeof(RemotePortJobs), nameof(PortDelivers)) { priority = Priority.First });
        active = this;
        DebugSettings.unlimitedPower = true;
        try
        {
            RunBills();
            if (Selected("food"))
            {
                Injected();
                Matrix("food", Eat);
                Case(new Setup("food: second kind in stock, sealed, option on", true, true) { ExtraFood = true }, Eat);
                Case(new Setup("food: for a patient, sealed, option on", true, true), Fetch);
            }
            if (Selected("near"))
            {
                Matrix("near", s => Eat(s with { NearSealed = true }));
                Case(new Setup("near: other unit's port, sealed, option on", true, true) { NearForeign = true }, Eat);
                Case(new Setup("near: second kind in stock, sealed, option on", true, true) { NearSealed = true, ExtraFood = true }, Eat);
                Case(new Setup("near: second kind in stock, open, option off", false, false) { NearSealed = true, ExtraFood = true }, Eat);
            }
            if (Selected("denied"))
                foreach (string fault in new[] { "unpowered", "occupied", "forbidden" })
                    Case(new Setup($"denied: food, {fault} port", true, true) { PortFault = fault }, Eat);
        }
        finally
        {
            ConditionalPatchHelper.PatchReachabilityCanReach.PatchHandler(false);
            DebugSettings.unlimitedPower = unlimited;
            active = null;
            observer.UnpatchAll(observer.Id);
        }
    }

    private void Matrix(string group, Action<Setup> body)
    {
        Case(new Setup(group + ": sealed, option on", true, true), body);
        Case(new Setup(group + ": open, option on", false, true), body);
        Case(new Setup(group + ": open, option off", false, false), body);
        Case(new Setup(group + ": sealed, option off", true, false), body);
    }

    private void Case(Setup value, Action<Setup> body)
    {
        setup = value;
        try
        {
            body(value);
        }
        catch (Exception ex)
        {
            check(false, $"[{value.Name}] TEST ERROR {ex}");
        }
        finally
        {
            ConditionalPatchHelper.PatchReachabilityCanReach.PatchHandler(false);
        }
    }

    private void Check(bool condition, string text) => check(condition, $"[{setup.Name}] {text}");
    private void Note(string text) => report($"NOTE [{setup.Name}] {text}");

    // --- Map ---------------------------------------------------------------

    private T Place<T>(string name, IntVec3 cell) where T : Thing
    {
        var def = ThingDef.Named(name);
        var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
        if (thing is Building)
        {
            thing.SetFactionDirect(Faction.OfPlayer);
            if (thing.TryGetComp<CompPowerTrader>() != null) Place<Building>("PowerConduit", cell);
        }
        GenSpawn.Spawn(thing, cell, map, Rot4.North);
        // The storage unit accepts stock only while powered. Finish() waits for the real network.
        if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = true;
        return (T)thing;
    }

    private void Seal(IntVec3 center, int radius)
    {
        foreach (var cell in CellRect.CenteredOn(center, radius).EdgeCells) Place<Building>("Wall", cell);
    }

    private Building_AdvancedStorageUnitIOPort Port(IntVec3 cell, Building_MassStorageUnitPowered owner)
    {
        var result = Place<Building_AdvancedStorageUnitIOPort>("PRF_IOPort_II", cell);
        result.BoundStorageUnit = owner;
        return result;
    }

    private Building_MassStorageUnitPowered Store(IntVec3 cell, params ThingDef[] allowed)
    {
        var result = Place<Building_MassStorageUnitPowered>("PRF_DigitalStorageUnit_I", cell);
        result.PostMapInit();
        result.GetStoreSettings().filter.SetDisallowAll();
        foreach (var def in allowed) result.GetStoreSettings().filter.SetAllow(def, true);
        return result;
    }

    private void Prepare(params ThingDef[] allowed)
    {
        foreach (var unit in map.listerBuildings.allBuildingsColonist.OfType<Building_MassStorageUnit>().ToArray())
            foreach (var item in unit.StoredItems.ToArray())
                if (item.Spawned) item.DeSpawn();
        foreach (var other in map.mapPawns.AllPawnsSpawned.ToArray()) other.DeSpawn();
        foreach (var item in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToArray())
            if (item.def.category == ThingCategory.Item) item.DeSpawn();
        foreach (var cell in CellRect.CenteredOn(map.Center, 25))
        {
            map.roofGrid.SetRoof(cell, null);
            map.fogGrid.Unfog(cell);
            foreach (var thing in cell.GetThingList(map).ToArray())
                if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Filth or ThingCategory.Plant)
                    thing.DeSpawn();
            map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
        }
        map.weatherManager.curWeather = map.weatherManager.lastWeather = WeatherDefOf.Clear;
        stocked.Clear();
        stock.Clear();
        visited.Clear();
        jobs.Clear();
        ends.Clear();
        deliveries.Clear();
        near = null;
        second = null;
        stove = null;
        bill = null;
        lastJob = null;
        started = Find.TickManager.TicksGame;

        store = Store(At(20, 0), allowed);
        port = Port(setup.NearSealed || setup.NearForeign ? At(0, -9) : setup.TwoStacks ? At(13, 0) : At(3, 0), store);
        if (setup.SecondPort) second = Port(At(0, -9), store);
        if (setup.NearSealed || setup.NearForeign)
            near = Port(At(3, 0), setup.NearForeign ? Store(At(-20, 0), allowed) : store);
    }

    private void Supply(ThingDef def, int amount)
    {
        var item = ThingMaker.MakeThing(def);
        item.stackCount = amount;
        GenSpawn.Spawn(item, At(14, 0), map);
        store.HandleNewItem(item);
        item.SetForbidden(false, false);
        if (!item.Spawned || !store.StoredItems.Contains(item)) throw new InvalidOperationException("Could not stock " + def);
        stock.Add(item);
        stocked[def.defName] = amount;
    }

    // Finish the layout, power it and prove the geometry before any pawn thinks.
    private void Finish()
    {
        if (setup.Sealed) Seal(store.Position, 4);
        if (setup.NearSealed) Seal(near.Position, 1);
        map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
        map.reachability.ClearCache();
        map.powerNetManager.UpdatePowerNetsAndConnections_First();
        var loads = map.listerBuildings.allBuildingsColonist.Where(b => b.GetComp<CompPowerTrader>() != null).ToArray();
        for (int i = 0; i < 300 && loads.Any(b => !b.GetComp<CompPowerTrader>().PowerOn); i++) Find.TickManager.DoSingleTick();
        if (loads.Any(b => !b.GetComp<CompPowerTrader>().PowerOn)) throw new InvalidOperationException("No power");

        pawn = Colonist();
        switch (setup.PortFault)
        {
            case "unpowered":
                port.GetComp<CompFlickable>().SwitchIsOn = false;
                Find.TickManager.DoSingleTick();
                if (port.GetComp<CompPowerTrader>().PowerOn) throw new InvalidOperationException("Port is still powered");
                break;
            case "occupied":
                Place<Thing>("WoodLog", port.Position);
                if (port.CanGetNewItem) throw new InvalidOperationException("Tray is free");
                break;
            case "forbidden":
                if (!map.areaManager.TryMakeNewAllowed(out var area)) throw new InvalidOperationException("No area");
                foreach (var cell in CellRect.CenteredOn(map.Center, 25)) area[cell] = cell != port.Position;
                pawn.playerSettings.AreaRestrictionInPawnCurrentMap = area;
                if (!port.Position.IsForbidden(pawn) || stock[0].IsForbidden(pawn))
                    throw new InvalidOperationException("Only the port must be forbidden");
                break;
        }

        bool Walk(IntVec3 cell) => map.reachability.CanReach(pawn.Position, cell, PathEndMode.Touch, TraverseParms.For(pawn));
        if (Walk(store.Position) == setup.Sealed || !Walk(port.Position) || (near != null && Walk(near.Position) == setup.NearSealed))
            throw new InvalidOperationException("Wrong geometry");
        if (setup.PortFault == null && !port.CanGetNewItem) throw new InvalidOperationException("Port cannot deliver");
        ConditionalPatchHelper.PatchReachabilityCanReach.PatchHandler(setup.Option);
        started = Find.TickManager.TicksGame;
    }

    private Pawn Colonist()
    {
        var cooking = DefDatabase<WorkTypeDef>.GetNamed("Cooking");
        for (int attempt = 0; attempt < 80; attempt++)
        {
            var p = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
            if (p.Downed || p.WorkTypeIsDisabled(cooking) || !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) ||
                p.GetStatValue(StatDefOf.MoveSpeed) < 4f || !p.WillEat(Meal)) continue;
            GenSpawn.Spawn(p, map.Center, map);
            p.inventory.innerContainer.ClearAndDestroyContents();
            foreach (var need in p.needs.AllNeeds) need.CurLevelPercentage = 0.95f;
            for (int hour = 0; hour < 24; hour++) p.timetable.SetAssignment(hour, TimeAssignmentDefOf.Work);
            p.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
            p.workSettings.DisableAll();
            return p;
        }
        throw new InvalidOperationException("No able colonist");
    }

    // --- Observation -------------------------------------------------------

    private static RemotePortJobs active;

    private bool Uses(Job job) => job != null && (bill != null && job.bill == bill || stock.Contains(job.targetA.Thing));

    // A job can start and fail within one tick, so watch the tracker itself.
    private static void JobStarts(Pawn ___pawn, Job newJob)
    {
        if (active is not { } test || ___pawn != test.pawn || !test.Uses(newJob)) return;
        test.jobs.Add($"{newJob.def.defName}#{newJob.loadID}");
        test.Trace($"START {newJob.def.defName}#{newJob.loadID} A={newJob.targetA}");
    }

    private static void JobEnds(Pawn_JobTracker __instance, Pawn ___pawn, JobCondition condition)
    {
        if (active is not { } test || ___pawn != test.pawn || !test.Uses(__instance.curJob)) return;
        var job = __instance.curJob;
        test.ends.Add(condition.ToString());
        test.Trace($"END {job.def.defName}#{job.loadID} {condition} toil={__instance.curDriver?.CurToilString} B={job.targetB}");
    }

    private static void PortDelivers(Building_AdvancedStorageUnitIOPort __instance, Thing thing, Job job)
    {
        if (active is not { } test || !test.stock.Contains(thing)) return;
        string by = job == null ? "search" : "job";
        string to = __instance == test.near ? "near port" : __instance == test.second ? "second port" : "port";
        test.deliveries.Add($"{by} -> {to}");
        test.Trace($"DELIVER {thing.def.defName} x{thing.stackCount} by {by} to {to}, free={__instance.CanGetNewItem}");
    }

    private string Summary => $"jobs={jobs.Count} [{Tally(ends)}], deliveries=[{Tally(deliveries)}]";
    private static string Tally(List<string> values) =>
        string.Join(", ", values.GroupBy(v => v).Select(g => $"{g.Key} x{g.Count()}"));

    private int Count(ThingDef def) => map.listerThings.ThingsOfDef(def).Sum(t => t.stackCount) +
        (pawn.carryTracker.CarriedThing is { } held && held.def == def ? held.stackCount : 0) +
        pawn.inventory.innerContainer.Where(t => t.def == def).Sum(t => t.stackCount);

    private string Where(ThingDef def)
    {
        string Place(Thing t) => t.Position == port.Position ? "port" : second != null && t.Position == second.Position ? "second port" : near != null && t.Position == near.Position ? "near port" :
            store.StoredItems.Contains(t) ? "store" : $"ground {t.Position - map.Center}";
        var parts = map.listerThings.ThingsOfDef(def).Select(t => $"{t.stackCount} {Place(t)}").ToList();
        if (pawn.carryTracker.CarriedThing is { } held && held.def == def) parts.Add($"{held.stackCount} carried");
        int packed = pawn.inventory.innerContainer.Where(t => t.def == def).Sum(t => t.stackCount);
        if (packed > 0) parts.Add($"{packed} inventory");
        return $"{def.defName}: {(parts.Count == 0 ? "none" : string.Join(" + ", parts))}";
    }

    private void Tick()
    {
        Find.TickManager.DoSingleTick();
        foreach (var p in new[] { near, port, second })
            if (p != null && p.Position.GetFirstItem(map) is { } item && stocked.ContainsKey(item.def.defName) && visited.Add(p))
                Trace($"{item.def.defName} x{item.stackCount} on {(p == near ? "near port" : p == second ? "second port" : "port")}");
        var job = pawn.CurJob;
        string name = job == null ? "none" : $"{job.def.defName}#{job.loadID} toil={pawn.jobs.curDriver?.CurToilString} A={job.targetA} B={job.targetB}";
        if (name == lastJob) return;
        lastJob = name;
        Trace($"{name} at {pawn.Position - map.Center}");
    }

    private bool Until(Func<bool> ready, int limit)
    {
        for (int i = 0; i < limit && !ready(); i++) Tick();
        return ready();
    }

    private bool InStore => stock.All(t => t.Spawned && store.StoredItems.Contains(t));
    private bool Granted => (setup.PortFault == null || setup.SecondPort) && (setup.Option || !setup.Sealed);

    private void CheckDenied(int ticks)
    {
        bool moved = false;
        for (int i = 0; i < ticks; i++)
        {
            Tick();
            moved |= !InStore;
        }
        Check(jobs.Count == 0 && !moved && stocked.All(s => Count(ThingDef.Named(s.Key)) == s.Value),
            $"no access in {ticks} ticks: {Summary}, moved={moved}, {string.Join(", ", stock.Select(t => Where(t.def)))}");
    }

    // The unused remainder must go back from the tray within the usual refresh interval.
    private void CheckBalance(params (ThingDef Def, int Expected)[] expected)
    {
        for (int i = 0; i < 60; i++) Tick();
        Check(expected.All(e => Count(e.Def) == e.Expected),
            $"balance: {string.Join(", ", expected.Select(e => $"{Where(e.Def)} (expected {e.Expected})"))}");
        bool trays = new[] { near, port, second }.All(p =>
            p?.Position.GetFirstItem(map) is not { } left || !stocked.ContainsKey(left.def.defName));
        Check(trays && !stock.Any(t => t.Spawned && map.reservationManager.IsReserved(t)), "trays are empty and the stock is unclaimed");
    }

    // --- Food --------------------------------------------------------------

    private void Eat(Setup value)
    {
        setup = value;
        Prepare(Meal, Rice);
        Supply(Meal, 5);
        if (setup.ExtraFood) Supply(Rice, 50);
        Finish();
        pawn.needs.food.CurLevelPercentage = 0.2f;
        if (!Granted)
        {
            CheckDenied(1000);
            return;
        }
        bool done = Until(() => Count(Meal) == 4 && pawn.needs.food.CurLevelPercentage > 0.6f, 2500);
        Check(done, $"hungry pawn ate one meal: {Summary}, ticks={Age}, food={pawn.needs.food.CurLevelPercentage:F2}, {Where(Meal)}");
        if (near != null) Check(!visited.Contains(near), "nothing was sent to the unusable near port");
        CheckBalance(setup.ExtraFood ? [(Meal, done ? 4 : 5), (Rice, 50)] : [(Meal, done ? 4 : 5)]);
    }

    // The port has to suit the pawn that fetches the food. The patient is walled in.
    private void Fetch(Setup _)
    {
        Prepare(Meal);
        Supply(Meal, 5);
        Finish();
        var patient = Colonist();
        patient.Position = At(-10, -10);
        Seal(patient.Position, 1);
        map.regionAndRoomUpdater.RebuildAllRegionsAndRooms();
        map.reachability.ClearCache();
        patient.needs.food.CurLevelPercentage = 0.2f;
        bool found = FoodUtility.TryFindBestFoodSourceFor(pawn, patient, false, out var food, out ThingDef _);
        Check(found && food == stock[0] && food.Position == port.Position, $"meal for a patient waits on the port: {Where(Meal)}");
        CheckBalance((Meal, 5));
    }

    // The search patch depends on the shape of a game method.
    private void Injected()
    {
        setup = new Setup("food: patch", true, true);
        var scan = AccessTools.Method(typeof(FoodUtility), "SpawnedFoodSearchInnerScan");
        var calls = PatchProcessor.GetCurrentInstructions(scan).Select(i => i.operand).OfType<System.Reflection.MethodInfo>()
            .Where(m => m.DeclaringType?.FullName == FoodPatch).Select(m => m.Name).ToArray();
        Check(calls.Length == 3, $"the food search asks for a port: {string.Join(", ", calls)}");
    }
}
