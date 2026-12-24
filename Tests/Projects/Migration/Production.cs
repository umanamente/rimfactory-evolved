using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MigrationProbe
{
    private static Building_WorkTable Bench => At<Building_WorkTable>(-20, -17);
    private static Building_AutoMachineTool Sal => Bench.InteractionCell.GetFirstThing<Building_AutoMachineTool>(Map);
    private static Building_BeltConveyor Belt => At<Building_BeltConveyor>(-12, -17);
    private static object Target => Field<object>(Sal, "salTarget");
    private static List<Thing> Paid => Field<List<Thing>>(Target, "ingredients") ?? [];
    private static List<Thing> Buffer => Field<List<Thing>>(Sal, "Products") ?? [];
    private static int Work => Paid.Count == 0 ? 0 : Find.TickManager.TicksAbs - Field<int>(Sal, "workStartTick");
    private static int Units(string name) => Map.listerThings.ThingsOfDef(ThingDef.Named(name)).Sum(t => t.stackCount);
    private static Bill_Production[] Bills => Bench.BillStack.Bills.Cast<Bill_Production>().ToArray();
    private string lastProduction;
    private float initialFuel;

    private bool Stone => plan.Colony == Migration.Stone;

    private void BuildLine()
    {
        if (!Stone)
        {
            var project = DefDatabase<ResearchProjectDef>.GetNamed("ComplexClothing");
            if (!project.IsFinished) Find.ResearchManager.FinishProject(project, false);
        }
        var table = Build<Building_WorkTable>(Stone ? "TableStonecutter" : "ElectricTailoringBench", -20, -17);
        Build<Building_AutoMachineTool>("PRF_AutoCrafter", table.InteractionCell.x - Map.Center.x, table.InteractionCell.z - Map.Center.z);
        Build<Building_BeltConveyor>("PRF_Conveyor_Simple_I", -12, -17, Rot4.East);
    }

    private void Order(string rock, IntVec3 offset)
    {
        var recipe = DefDatabase<RecipeDef>.GetNamed(Stone ? "Make_StoneBlocks" + rock : "Make_Apparel_Tuque");
        Bill_Production bill = Stone ? new Bill_Production(recipe) : new Bill_ProductionWithUft(recipe);
        bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
        bill.repeatCount = 1;
        Bench.BillStack.AddBill(bill);
        Item(Stone ? "Chunk" + rock : "Cloth", Stone ? 1 : 20, Sal.Position + offset);
    }

    private void StartLine()
    {
        Order("Granite", IntVec3.West);
        Order("Marble", IntVec3.East);
        while (Work < 280 && Age < 950) Step();
        Require(Work >= 280 && Paid.Single().def.defName == (Stone ? "ChunkGranite" : "Cloth"), "No paid order");
    }

    private static void BlockOutput()
    {
        Item("Silver", 5, At(-11, -17));
        var cargo = ThingMaker.MakeThing(ThingDef.Named("Uranium"));
        cargo.stackCount = 11;
        Require(Belt.AcceptsThing(cargo), "Line refused uranium");
    }

    private void ResumeLine()
    {
        if (NewOrder) Order("Granite", IntVec3.West);
        else
        {
            while (Age < 100) Step();
            var blocker = At(-11, -17).GetFirstItem(Map);
            Check(blocker?.def.defName == "Silver" && Belt.GetDirectlyHeldThings().TotalStackCountOfDef(ThingDef.Named("Uranium")) == 11,
                "Belt did not retain cargo at the blocked exit");
            if (blocker?.def.defName == "Silver") blocker.Position = At(-11, -20);
            Note("Cleared conveyor exit");
        }
    }

    private void AuditLine()
    {
        var bills = Bills;
        if (bills.Length < 2) return;
        int Count(string def) => Units(def) + Paid.Concat(Buffer).Where(t => t.def.defName == def).Sum(t => t.stackCount);
        var status = string.Join(",", bills.Select(b => b.repeatCount)) + (Stone ?
            $" chunks={Count("ChunkGranite")}/{Count("ChunkMarble")} blocks={Count("BlocksGranite")}/{Count("BlocksMarble")}" :
            $" cloth={Count("Cloth")} hats={Count("Apparel_Tuque")}") + $" held={Paid.FirstOrDefault()?.ThingID} buffered={Buffer.Count}";
        if (lastProduction != status) Note(lastProduction = status);
        if (!Stone)
        {
            int left = bills.Sum(b => b.repeatCount);
            Check(Count("Cloth") == 20 * left && Count("Apparel_Tuque") == bills.Length - left, "Tailoring input/product imbalance");
        }
        else foreach (string rock in new[] { "Granite", "Marble" })
        {
            var orders = bills.Where(b => b.recipe.defName == "Make_StoneBlocks" + rock).ToArray();
            int left = orders.Sum(b => b.repeatCount);
            Check(Count("Chunk" + rock) == left && Count("Blocks" + rock) == 20 * (orders.Length - left),
                rock + " input/product imbalance");
        }
        if (loaded)
            Check(Units("Uranium") + Belt.GetDirectlyHeldThings().TotalStackCountOfDef(ThingDef.Named("Uranium")) == 11 &&
                Units("Silver") == 5, "Lost or duplicated conveyor cargo or obstruction");
        // The second product cannot share the first one's cell. Clear the tray like a
        // collector, moving each delivered item intact and keeping it in the ledger.
        foreach (var kind in new[] { "BlocksGranite", "BlocksMarble", "Apparel_Tuque" })
        foreach (var item in Map.listerThings.ThingsOfDef(ThingDef.Named(kind)).Where(t => t.Position.InHorDistOf(Sal.Position, 5)).ToArray())
        {
            var cell = Enumerable.Range(0, 4).Select(i => At(-25 + i, -27)).First(c => c.GetFirstItem(Map) == null);
            item.Position = cell;
            Note($"Collected {item.ThingID} x{item.stackCount} at {cell}");
        }
    }

    private void CaptureLine(Dictionary<string, string> s)
    {
        var active = Field<Bill>(Target, "bill");
        s["sal.queue"] = string.Join(",", Bills.Select(b => $"{b.GetUniqueLoadID()}/{b.recipe.defName}/{b.repeatMode.defName}/{b.repeatCount}"));
        s["sal.work"] = $"{Field<object>(Sal, "state")}/{Work}/{active?.GetUniqueLoadID()}/" +
            $"{Field<Building_WorkTable>(Target, "my_workTable")?.ThingID}/{Field<Thing>(Target, "mySAL")?.ThingID}";
        s["sal.stock"] = string.Join(",", Paid.Concat(Buffer).Select(t => $"{t.ThingID}x{t.stackCount}")) + (Stone ?
            $" floor={Units("ChunkGranite")}/{Units("ChunkMarble")} blocks={Units("BlocksGranite")}/{Units("BlocksMarble")}" :
            $" piece={Field<UnfinishedThing>(Target, "unfinished")?.ThingID} cloth={Units("Cloth")} hats={Units("Apparel_Tuque")}");
        s["belt"] = $"{Field<object>(Belt, "state")}/" +
            string.Join(",", Belt.GetDirectlyHeldThings().Select(t => $"{t.ThingID}x{t.stackCount}")) +
            $"/{Units("Uranium")}/{At(-11, -17).GetFirstItem(Map)?.ThingID}";
        if (!loaded) Require(Paid.Count == 1 && active == Bills[0] && Bills.Length == 2 &&
            (Stone || Field<UnfinishedThing>(Target, "unfinished")?.ingredients.Single() == Paid[0]) &&
            Work > 0 && Bills.All(b => b.repeatCount == 1) && Belt.GetDirectlyHeldThings().Count == 1, "Incomplete production fixture");
        if (result.Samples.Count == 0) initialFuel = Generators.Sum(g => g.GetComp<CompRefuelable>().Fuel);
    }

    private void FinishLine()
    {
        var fuel = Generators.Sum(g => g.GetComp<CompRefuelable>().Fuel);
        Note($"Generator fuel {initialFuel:R} -> {fuel:R}");
        Check(fuel > 0 && fuel < initialFuel, "No generator fuel consumption");
        Check(Bills.Length == (NewOrder ? 3 : 2) && Bills.All(b => b.repeatCount == 0) && Paid.Count + Buffer.Count == 0 &&
            (Stone ? Units("BlocksGranite") == (NewOrder ? 40 : 20) && Units("BlocksMarble") == 20 :
                Units("Apparel_Tuque") == Bills.Length && Units("Cloth") == 0 &&
                Map.listerThings.ThingsOfDef(ThingDef.Named("Apparel_Tuque")).All(t => t.Stuff == ThingDefOf.Cloth)),
            "Unfinished, missing or repeated order");
        Check(At(-11, -17).GetFirstItem(Map) is { stackCount: 11, def.defName: "Uranium" } &&
            Belt.GetDirectlyHeldThings().Count == 0, "Belt failed to deliver 11 uranium exactly once");
    }
}
