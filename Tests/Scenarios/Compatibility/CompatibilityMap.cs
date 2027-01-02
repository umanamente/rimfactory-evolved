using HarmonyLib;
using ProjectRimFactory.Drones;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;
using Verse.AI;
using static RimFactory.MachineTests.Packages;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
internal static class CompatibilityMap
{
    static CompatibilityMap()
    {
        // This assembly is built against Evolved. Revived has no wagons, so the game cannot read the types of their fields here.
        if (AccessTools.TypeByName("ProjectRimFactory.Wagons.Wagon") == null)
            new Harmony("umanamente.rfe.compatibility.revived").Patch(
                AccessTools.Method(typeof(StaticConstructorOnStartupUtility), nameof(StaticConstructorOnStartupUtility.ReportProbablyMissingAttributes)),
                prefix: new HarmonyMethod(typeof(CompatibilityMap), nameof(Skip)));
        if (!GenCommandLine.TryGetCommandLineArg("rfe-compat", out _) ||
            !GenCommandLine.CommandLineArgPassed("quicktest")) return;
        new Harmony("umanamente.rfe.compatibility.map").Patch(
            AccessTools.Method(typeof(Root_Play), nameof(Root_Play.SetupForQuickTestPlay)),
            prefix: new HarmonyMethod(typeof(CompatibilityMap), nameof(Seed)),
            postfix: new HarmonyMethod(typeof(CompatibilityMap), nameof(Resize)));
    }

    private static bool Skip() => false;
    private static void Seed() => Rand.PushState(3005041);
    private static void Resize() { Find.GameInitData.mapSize = 101; Rand.PopState(); }
}

public sealed partial class MachineTests
{
    private void RunFactory(RunRequest request) => new Factory(this, request).Run();

    private sealed partial class Factory(MachineTests probe, RunRequest request)
    {
        private Map Map => probe.map;
        private IntVec3 P(int x, int z) => probe.At(x, z);
        private static int Tick => Find.TickManager.TicksGame;
        private readonly List<string> passed = [], jobs = [], research = [], failures = [];
        private readonly List<Thing> buildings = [];
        private readonly List<Bill_Production> bills = [];
        private readonly Dictionary<string, int> expected = [];
        private bool Has(string id) => request.Active.Contains(id);
        private static ResearchProjectDef Project(string id) => DefDatabase<ResearchProjectDef>.GetNamed(id);

        internal void Run()
        {
            FactoryState entry = null, exit = null;
            try
            {
                DebugSettings.enableStoryteller = false;
                DebugSettings.unlimitedPower = true;
                Find.TickManager.Pause();
                probe.map = Find.CurrentMap;
                if (probe.loaded != GenCommandLine.CommandLineArgPassed("rfe-resume"))
                    throw new InvalidDataException("Unexpected new map or reload");
                Map.Biome.constantOutdoorTemperature = 21;
                if (!probe.loaded) Prepare();
                if (Has(Evolved)) Runtime.VerifyAddons(request.Active, Require);
                Configure();
                entry = Snapshot();
                if (!probe.loaded)
                {
                    Advance(1);
                    exit = Snapshot();
                    probe.SaveWithoutProbe("checkpoint");
                    Require(exit.Tick == Tick, "Synchronous save at " + Tick);
                }
                else
                {
                    int ticks = Has(Insanity) ? 14000 : Has(Drones) || Has(Atomic) ? 6000 : Has(Combat) || Has(Steelmaking) ? 8000 : 4000;
                    for (int i = 0; i < ticks; i++)
                    {
                        Advance(1);
                        if (Has(Drones) || Has(Atomic)) ObserveDrones();
                        if (Has(Combat)) ObserveReload();
                    }
                    exit = Snapshot();
                    Check(Tick - entry.Tick == ticks, $"Advanced {ticks} ticks");
                    foreach (var pair in expected)
                        Check(Count(pair.Key) == pair.Value, $"{pair.Key} actual={Count(pair.Key)} expected={pair.Value}");
                    foreach (var b in bills)
                        Check(b.repeatCount == 0, $"{b.recipe.defName} remaining={b.repeatCount}");
                    if (Has(Drones) || Has(Atomic)) DroneResults();
                    if (Has(Evolved) && cold != null) Cooling();
                    if (Has(Odyssey)) Cargo();
                    if (Has(Paste)) Pasted();
                    if (Has(NiceBills)) BillLists();
                    if (Has(Combat)) Loaded();
                    if (Has(Biotech)) Check(P(-16, -8).IsPolluted(Map), "Pollution persisted under production line");
                }
                foreach (var check in addons) check();
            }
            catch (Exception e) { failures.Add(e.ToString()); }
            Runtime.Write("factory", new FactoryResult(entry, exit, jobs.ToArray(), passed.ToArray(),
                failures.Count == 0 ? null : string.Join("\n", failures)));
        }

        private void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidDataException(detail);
            passed.Add(detail);
        }

        private void Check(bool ok, string detail)
        {
            if (ok) passed.Add(detail);
            else failures.Add(detail);
        }

        private void Prepare()
        {
            foreach (var pawn in Map.mapPawns.AllPawnsSpawned.ToArray())
            {
                pawn.Position = P(-35 + pawn.thingIDNumber % 70, 42);
                pawn.Notify_Teleported(false);
                if (pawn.Faction != Faction.OfPlayer) continue;
                pawn.workSettings?.DisableAll();
                var wait = JobMaker.MakeJob(JobDefOf.Wait);
                wait.expiryInterval = 30000;
                pawn.jobs.StartJob(wait, JobCondition.InterruptForced);
            }
            foreach (var zone in Map.zoneManager.AllZones.ToArray()) zone.Delete();
            probe.PrepareMap(keepPawns: true, radius: 31);
            foreach (var t in Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).ToArray())
                if (t.def.category == ThingCategory.Item) t.DeSpawn();
            foreach (var cell in CellRect.CenteredOn(Map.Center, 30)) Map.areaManager.Home[cell] = true;
            if (Has(Biotech)) Map.pollutionGrid.SetPolluted(P(-16, -8), true);
        }

        private void Research(params string[] ids)
        {
            foreach (var id in ids)
            {
                research.Add(id);
                if (!probe.loaded) Find.ResearchManager.FinishProject(Project(id), false, null, false);
                Require(Project(id).IsFinished, "Research " + id);
            }
        }

        private T Building<T>(string id, int x, int z) where T : Thing
        {
            var b = (T)(probe.loaded ? P(x, z).GetThingList(Map).Single(t => t.def.defName == id) : probe.Place(id, P(x, z)));
            buildings.Add(b);
            return b;
        }

        private Thing Item(string id, int count, IntVec3 pos)
        {
            var item = ThingMaker.MakeThing(ThingDef.Named(id));
            item.stackCount = count;
            GenSpawn.Spawn(item, pos, Map);
            item.SetForbidden(false, false);
            return item;
        }

        private int Count(string id) => Map.listerThings.ThingsOfDef(ThingDef.Named(id)).Sum(t => t.stackCount);

        private FactoryState Snapshot() => new(Tick, buildings.Select(t => $"{t.ThingID}@{t.Position}").ToArray(),
            research.Select(s => $"{s}={Project(s).IsFinished}").ToArray(),
            bills.Select(b => $"{b.GetUniqueLoadID()}:{b.recipe.defName}={b.repeatCount}").ToArray(),
            expected.Keys.Select(id => $"{id}={Count(id)}").ToArray());

        private void Order(BillStack stack, string id)
        {
            var recipe = DefDatabase<RecipeDef>.GetNamed(id);
            if (!probe.loaded) stack.AddBill(new Bill_Production(recipe) { repeatMode = BillRepeatModeDefOf.RepeatCount, repeatCount = 1 });
            var bill = stack.Bills.OfType<Bill_Production>().Single();
            Require(bill.recipe == recipe && bill.repeatCount == 1 && recipe.AvailableNow, "One active order " + id);
            bills.Add(bill);
        }

        private void Configure()
        {
            Research("Stonecutting", "PRF_SALResearchII");
            var table = Building<Building_WorkTable>("TableStonecutter", -16, -8);
            var cell = table.InteractionCell - Map.Center;
            var sal = Building<Building>("PRF_AutoCrafter", cell.x, cell.z);
            Order(table.BillStack, "Make_StoneBlocksGranite");
            if (!probe.loaded) Item("ChunkGranite", 1, sal.Position + IntVec3.West);
            expected["ChunkGranite"] = 0;
            expected["BlocksGranite"] = 20;

            if (Has(Evolved))
            {
                void Conditional(string name, bool active) =>
                    Require((DefDatabase<ThingDef>.GetNamedSilentFail(name) != null) == active, $"{name} enabled={active}");
                Conditional("PRF_T1_Aquaculture", Has(Odyssey) || Has(Fishing) || Has(FishIndustry));
                Conditional("PRF_IOPort_IFridge", true);
                Conditional("PRF_MiniHelperAtomic", Has(Atomic));
                Conditional("PRF_GlassWall", Has(Materials));
                Conditional("CaretakerDroneStation", Has(Drones));
                Conditional("PRFZComposite", Has(Insanity));
                Require((DefDatabase<ShaderTypeDef>.GetNamedSilentFail("RFE_ContactSparks") != null) == Has(Fuse), "RT Fuse shader gate");
                var waste = DefDatabase<RecipeDef>.GetNamedSilentFail("PRF_Destroy_Wastepack");
                Require(Has(Biotech) ? waste != null && ThingDef.Named("PRF_Recycler").AllRecipes.Contains(waste) : waste == null,
                    "Biotech recycler recipe gate");
            }

            if (Has(Materials)) MaterialsLine();
            if (Has(Insanity)) Composite();
            if (Has(Drones) || Has(Atomic)) Stations();
            if (Has(Evolved)) Refrigerate();
            if (Has(Odyssey)) Move();
            if (Has(Paste)) Grinders();
            if (Has(NiceBills) || Has(Mint)) Learners();
            if (Has(Combat)) Ammunition();
            if (Has(Fuse)) Building<Building>("Building_RTCircuitBreaker", 0, 12);
            WorkshopAddons();
            DeclaredMods();
        }

        private void MaterialsLine()
        {
            Research("PRF_Research_BasicPlastics", "PRF_Research_BasicGlass");
            var lamp = ThingDef.Named("StandingLamp");
            var glass = ThingDef.Named("PRF_GlassWall");
            Check(glass.drawStyleCategory == ThingDef.Named("Wall").drawStyleCategory &&
                lamp.costList.Any(c => c.thingDef.defName == "PRF_Glass" && c.count == 1) &&
                lamp.costList.Any(c => c.thingDef.defName == "PRF_Copper" && c.count == 5), "Glass wall and lamp patches");
            Line("PRF_MaterialsRefinery", -9, "PRF_MakeMixedPlasticOil", "PRF_Oil", 11, "PRF_MixedPlastic", 10);
            Line("PRF_T2_Stonecutter", 0, "PRF_CrushSand", "ChunkGranite", 1, "PRF_RawSand", 5);
            void Line(string id, int x, string recipe, string input, int count, string output, int quantity)
            {
                var machine = Building<Building_SimpleAssembler>(id, x, -8);
                Check(machine.def.inspectorTabsResolved.OfType<ITab_Bills>().Count() == 1 &&
                    machine.Recipes.Any(r => r.defName == recipe), "Bills and recipe on " + id);
                Order(machine.BillStack, recipe);
                if (!probe.loaded)
                    Item(input, count, machine.IngredientStackCells.First(p => p.Standable(Map) && p.GetEdifice(Map) == null));
                expected[input] = 0;
                expected[output] = quantity;
            }
        }

        private void Composite()
        {
            Research("PRF_MagneticTape", "PRFVanometrics");
            var bench = Building<Building_WorkTable>("TableRoboticMachining", 12, -8);
            var offset = bench.InteractionCell - Map.Center;
            var sal = Building<Building>("PRF_AutoCrafter", offset.x, offset.z);
            const string recipe = "PRFFuseXAndYCOmposite";
            Require(bench.def.AllRecipes.Any(r => r.defName == recipe), "Insanity recipe on robotic bench");
            Order(bench.BillStack, recipe);
            string[] inputs = ["PRFXComposite", "PRFYComposite", "PRFVolatiteChunk"];
            for (int i = 0; i < inputs.Length; i++)
            {
                if (!probe.loaded) Item(inputs[i], i == 2 ? 1 : 10, sal.Position + new IntVec3(i - 1, 0, -1));
                expected[inputs[i]] = 0;
            }
            expected["PRFZComposite"] = 40;
        }
    }
}
