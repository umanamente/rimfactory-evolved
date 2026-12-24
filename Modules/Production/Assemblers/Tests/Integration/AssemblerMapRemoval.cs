using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimFactory.MachineTests;

// Run with -quicktest -rfe-map-removal and a disposable -savedatafolder.
// Start on the second map to isolate renumbering from the Odyssey flight.
public sealed class AssemblerMapRemoval : GameComponent
{
    private bool pending;

    public AssemblerMapRemoval(Game game) { }

    public override void StartedNewGame()
    {
        pending = GenCommandLine.CommandLineArgPassed("rfe-map-removal")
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
            Find.TickManager.Pause();
            DebugSettings.unlimitedPower = true;
            Run(Find.CurrentMap);
            Report("PASS");
        }
        catch (Exception ex) { Report("FAIL " + ex); }
        UnityEngine.Application.Quit();
    }

    private static void Report(string message) =>
        File.AppendAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "results.txt"), message + Environment.NewLine);

    private static void Run(Map first)
    {
        if (!TileFinder.TryFindPassableTileWithTraversalDistance(first.Tile, 2, 12, out var tile,
            t => TileFinder.IsValidTileForNewSettlement(t) && !Find.WorldObjects.AnyWorldObjectAt(t)))
            throw new InvalidOperationException("No second settlement tile.");

        var home = SettleUtility.AddNewHome(tile, Faction.OfPlayer);
        var map = GetOrGenerateMapUtility.GetOrGenerateMap(tile, new IntVec3(90, 1, 90), home.def);
        CameraJumper.TryJump(map.Center, map, CameraJumper.MovementMode.Cut);
        foreach (var cell in CellRect.CenteredOn(map.Center, 10))
        {
            map.roofGrid.SetRoof(cell, null);
            map.fogGrid.Unfog(cell);
            foreach (var thing in cell.GetThingList(map).ToArray())
                if (thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Plant or ThingCategory.Pawn)
                    thing.DeSpawn();
            map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
        }

        var grinder = Start(map, -4, "PRF_MeatGrinder", "Muffalo", "ButcherCorpseFlesh");
        var recycler = Start(map, 4, "PRF_Recycler", "Mech_Scyther", "ButcherCorpseMechanoid", Faction.OfMechanoids);
        var inputs = new[] { grinder, recycler };
        for (int i = 0; i < 180 && inputs.Any(x => x.Corpse.Spawned); i++) Find.TickManager.DoSingleTick();
        if (first.Index != 0 || map.Index != 1 || inputs.Any(x => x.Corpse.Spawned || x.Corpse.Destroyed || x.Worker.Map != map))
            throw new InvalidOperationException("Both jobs must be in progress on map 1.");

        first.Parent.Abandon(false);
        if (map.Index != 0 || Find.Maps.Count != 1) throw new InvalidOperationException("Map did not shift.");
        var index = AccessTools.Field(typeof(Thing), "mapIndexOrState");
        bool aligned = true;
        foreach (var (machine, worker, _) in inputs)
        {
            int workerIndex = Convert.ToInt32(index.GetValue(worker));
            Report($"{machine.ThingID} map={map.Index}, {worker.ThingID} map={workerIndex}");
            aligned &= machine.Map == map && workerIndex == map.Index && worker.Position == machine.Position;
        }

        for (int i = 0; i < 3000 && inputs.Any(x => !x.Corpse.Destroyed); i++) Find.TickManager.DoSingleTick();
        bool completed = true;
        foreach (var (machine, _, corpse) in inputs)
        {
            var products = machine.GetThingQueue().Concat(machine.OutputCell().GetThingList(map))
                .Where(t => t.def.category == ThingCategory.Item).ToList();
            Report($"{machine.ThingID} consumed={corpse.Destroyed}, products={string.Join(", ", products)}");
            completed &= corpse.Destroyed && (machine == grinder.Machine
                ? products.Any(t => t.def == ThingDef.Named("Meat_Muffalo")) &&
                  products.Any(t => t.def == ThingDef.Named("Leather_Bluefur"))
                : products.Any(t => t.def == ThingDefOf.Steel));
        }
        if (!aligned) throw new InvalidOperationException("Recipe worker retained the old map index.");
        if (!completed) throw new InvalidOperationException("Lost products after map removal.");
    }

    private static (Building_ProgrammableAssembler Machine, Pawn Worker, Corpse Corpse) Start(
        Map map, int offset, string building, string kind, string recipe, Faction faction = null)
    {
        var cell = map.Center + new IntVec3(offset, 0, 0);
        var machine = (Building_ProgrammableAssembler)ThingMaker.MakeThing(ThingDef.Named(building));
        machine.SetFactionDirect(Faction.OfPlayer);
        GenSpawn.Spawn(ThingDefOf.PowerConduit, cell, map);
        GenSpawn.Spawn(machine, cell, map, Rot4.North);
        machine.GetComp<CompPowerTrader>().PowerOn = true;
        var pawn = PawnGenerator.GeneratePawn(PawnKindDef.Named(kind), faction);
        GenSpawn.Spawn(pawn, cell + IntVec3.South, map);
        pawn.Kill(null);
        var corpse = pawn.Corpse;
        corpse.SetForbidden(false, false);
        var bill = new Bill_Production(DefDatabase<RecipeDef>.GetNamed(recipe));
        bill.ingredientFilter.SetAllow(corpse.def, true);
        machine.BillStack.AddBill(bill);
        var worker = (Pawn)AccessTools.Field(typeof(Building_ProgrammableAssembler), "buildingPawn").GetValue(machine);
        return (machine, worker, corpse);
    }
}
