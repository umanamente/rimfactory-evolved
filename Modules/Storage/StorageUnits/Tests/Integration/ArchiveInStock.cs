using System.Reflection;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimFactory.MachineTests;

// The colony stock includes the archive once, wherever the game reads it.
public sealed partial class MachineTests
{
    private void ArchiveInStock()
    {
        Section("List", StockList);
        Section("Bills", () => StockInBills(true));
        Section("Bills, off", () => StockInBills(false));
        Section("Limits", StockLimits);
        Section("Setting", StockSwitchedInPlay);
        Section("Alerts", StockAlerts);
        Section("Save", StockAfterSave);
        Section("Wealth", StockInWealth);
        Section("Other map", StockOnAnotherMap);
    }

    // Older versions have no such setting. They behave the same in both cases.
    private static void CountArchive(bool on) =>
        typeof(ProjectRimFactory_ModSettings).GetField("CountArchive", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, on);

    // What the settings window calls. The counts must follow at once.
    private static void Switch(bool on) =>
        typeof(ProjectRimFactory_ModSettings).GetMethod("SetCountArchive", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, [on]);

    private int Stock(ThingDef def)
    {
        map.resourceCounter.UpdateResourceCounts();
        return map.resourceCounter.GetCount(def);
    }

    private Zone_Stockpile Stockpile(params IntVec3[] cells)
    {
        var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(zone);
        foreach (var cell in cells) zone.AddCell(cell);
        return zone;
    }

    private void StockList()
    {
        PrepareMap();
        int before = Stock(ThingDefOf.Steel);
        var archive = Archive(At(0, 0));
        Fill(archive, 3, _ => Stack(ThingDefOf.Steel, 70));
        int counted = Stock(ThingDefOf.Steel) - before;
        Record(counted == 210, $"List: the archive counts ({counted} of 210)");
        Power(archive, false);
        counted = Stock(ThingDefOf.Steel) - before;
        Record(counted == 210, $"List: an archive without power counts ({counted} of 210)");
        Power(archive, true);

        var second = Archive(At(-10, 0));
        Fill(second, 1, _ => Stack(ThingDefOf.Steel, 40));
        counted = Stock(ThingDefOf.Steel) - before;
        Record(counted == 250, $"List: two archives count together ({counted} of 250)");
        second.SetFactionDirect(null);
        counted = Stock(ThingDefOf.Steel) - before;
        Record(counted == 210, $"List: an archive of nobody does not count ({counted} of 210)");
        second.SetFactionDirect(Faction.OfPlayer);
        Remove(second);

        CountArchive(false);
        try { Record(Stock(ThingDefOf.Steel) == before, "List: the setting leaves the archive out"); }
        finally { CountArchive(true); }

        // Rotten food is no stock in a storage zone either.
        var berries = ThingDef.Named("RawBerries");
        int food = Stock(berries);
        Fill(archive, 2, _ => Stack(berries, 10));
        archive.StoredItems.Last().TryGetComp<CompRottable>().RotProgress = 1e9f;
        counted = Stock(berries) - food;
        Record(counted == 10, $"List: rotten food does not count ({counted} of 10)");
        archive.StoredItems.Last(t => t.def == berries).Destroy();

        // A partial stack goes from the archive to a storage zone.
        var zone = Stockpile(At(6, 0));
        GenSpawn.Spawn(archive.StoredItems[0].SplitOff(30), At(6, 0), map);
        counted = Stock(ThingDefOf.Steel) - before;
        Record(counted == 210, $"List: a part taken out counts once ({counted} of 210)");
        zone.Delete(false);
        Remove(archive);
        Record(Stock(ThingDefOf.Steel) == before, "List: a removed archive no longer counts");
    }

    private void StockInBills(bool on)
    {
        PrepareMap();
        string state = on ? "" : " with the setting off";
        var archive = Archive(At(0, 0));
        int benches = 0;
        var parts = Order("Make_ComponentIndustrial", "TableMachining");
        var hats = Order("Make_Apparel_Tuque", "TableMachining");
        hats.includeTainted = false;
        var blocks = Order("Make_StoneBlocksAny", "TableStonecutter");
        var meat = Order("ButcherCorpseFlesh", "TableButcher");
        var meatDef = ThingCategoryDefOf.MeatRaw.childThingDefs.First(d => d.CountAsResource);
        CountArchive(on);
        try
        {
            Counts(parts, "components", 7, Stack(ThingDefOf.ComponentIndustrial, 7));
            Counts(hats, "apparel", 1, ThingMaker.MakeThing(ThingDef.Named("Apparel_Tuque"), ThingDefOf.Cloth));
            Counts(blocks, "any stone blocks", 20, Stack(ThingDef.Named("BlocksGranite"), 20));
            Counts(meat, "meat of a butcher bill", 30, Stack(meatDef, 30));
            parts.targetCount = Total(parts);
            Record(!parts.ShouldDoNow(), $"Bills: a bill stops at the target{state}");
        }
        finally { CountArchive(true); }
        Remove(archive);

        void Counts(Bill_Production bill, string what, int amount, Thing item)
        {
            int before = Total(bill);
            archive.HandleNewItem(item);
            int counted = Total(bill) - before;
            Record(counted == amount, $"Bills: {what} count once{state} ({counted} of {amount})");
        }

        int Total(Bill_Production bill)
        {
            map.resourceCounter.UpdateResourceCounts();
            return bill.recipe.WorkerCounter.CountProducts(bill);
        }

        Bill_Production Order(string name, string table)
        {
            var bench = (Building_WorkTable)Place(table, At(12, 10 - 5 * benches++));
            var bill = new Bill_Production(DefDatabase<RecipeDef>.GetNamed(name))
                { repeatMode = BillRepeatModeDefOf.TargetCount, targetCount = 1000 };
            bench.BillStack.AddBill(bill);
            return bill;
        }
    }

    private void StockSwitchedInPlay()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var arm = DefDatabase<ThingDef>.AllDefsListForReading.First(d => d.thingClass == typeof(Building_ItemPuller));
        var machine = (Building_ItemPuller)Place(arm.defName, At(8, 0));
        var gold = Stack(ThingDefOf.Gold, 5);
        GenSpawn.Spawn(gold, At(12, 0), map);
        machine.ProductLimitation = true;
        machine.ProductLimitCount = Stock(ThingDefOf.Gold) + 100;
        int before = Stock(ThingDefOf.Gold);
        var bench = (Building_WorkTable)Place("TableMachining", At(12, 10));
        var bill = new Bill_Production(DefDatabase<RecipeDef>.GetNamed("Make_ComponentIndustrial", false)
            ?? DefDatabase<RecipeDef>.AllDefsListForReading.First(r => r.ProducedThingDef == ThingDefOf.ComponentIndustrial))
            { repeatMode = BillRepeatModeDefOf.TargetCount, targetCount = 1000 };
        bench.BillStack.AddBill(bill);
        int parts = bill.recipe.WorkerCounter.CountProducts(bill);
        Fill(archive, 2, _ => Stack(ThingDefOf.Gold, 50));
        Fill(archive, 1, _ => Stack(ThingDefOf.ComponentIndustrial, 7));
        map.resourceCounter.UpdateResourceCounts();
        Record(Now() == (100, true, 7), $"Setting: on, the archive counts everywhere {Now()}");
        try
        {
            // No update of the counter in between. The switch has to do that.
            Switch(false);
            Record(Now() == (0, false, 7), $"Setting: off in a running game, list and limits follow at once, bills keep the archive {Now()}");
            Switch(true);
            Record(Now() == (100, true, 7), $"Setting: on again, everything follows at once {Now()}");
        }
        finally { Switch(true); }
        machine.Destroy();
        gold.Destroy();
        Remove(archive);

        (int Listed, bool Limited, int Billed) Now() => (map.resourceCounter.GetCount(ThingDefOf.Gold) - before,
            machine.IsLimit(gold), bill.recipe.WorkerCounter.CountProducts(bill) - parts);
    }

    private void StockLimits()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var arm = DefDatabase<ThingDef>.AllDefsListForReading.First(d => d.thingClass == typeof(Building_ItemPuller));
        var machine = (Building_ItemPuller)Place(arm.defName, At(8, 0));
        var gold = Stack(ThingDefOf.Gold, 5);
        GenSpawn.Spawn(gold, At(12, 0), map);
        machine.ProductLimitation = true;
        int kinds = OnMapStacks(ThingDefOf.Gold);
        Fill(archive, 2, _ => Stack(ThingDefOf.Gold, 50));
        int stock = Stock(ThingDefOf.Gold);
        machine.ProductLimitCount = 100;
        Record(machine.IsLimit(gold), $"Limits: 100 gold in the archive reach a limit of 100 (stock {stock})");
        machine.ProductLimitCount = 101;
        Record(!machine.IsLimit(gold), "Limits: a limit of 101 is not reached");
        machine.CountStacks = true;
        machine.ProductLimitCount = kinds + 2;
        Record(machine.IsLimit(gold), "Limits: stacks in the archive count for a limit in stacks");
        machine.ProductLimitCount = kinds + 3;
        Record(!machine.IsLimit(gold), "Limits: a limit in stacks counts each stack once");
        CountArchive(false);
        try
        {
            machine.ProductLimitCount = kinds + 1;
            Record(!machine.IsLimit(gold), "Limits: the setting leaves out stacks");
            machine.CountStacks = false;
            machine.ProductLimitCount = 100;
            Stock(ThingDefOf.Gold);
            Record(!machine.IsLimit(gold), "Limits: the setting leaves out items");
        }
        finally { CountArchive(true); }
        machine.Destroy();
        gold.Destroy();
        Remove(archive);

        int OnMapStacks(ThingDef def) => map.listerThings.ThingsOfDef(def).Count;
    }

    // Nobody can eat or use what lies in the archive, so the warnings stay.
    private void StockAlerts()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var zone = Stockpile(At(6, 0), At(6, 1));
        var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        GenSpawn.Spawn(pawn, At(8, 8), map);
        var meal = ThingDefOf.MealSimple;
        Stock(meal);
        float food = map.resourceCounter.TotalHumanEdibleNutrition;
        float babies = map.resourceCounter.TotalHumanBabyEdibleNutrition;
        int shown = Stock(meal);
        Fill(archive, 10, _ => Stack(meal, 10));
        Fill(archive, 2, _ => Stack(ThingDefOf.MedicineIndustrial, 20));
        if (ThingDefOf.BabyFood is { } milk) Fill(archive, 1, _ => Stack(milk, 20));
        shown = Stock(meal) - shown;
        Record(shown == 100, $"Alerts: the list shows the meals ({shown} of 100)");
        float now = map.resourceCounter.TotalHumanEdibleNutrition;
        Record(Math.Abs(now - food) < .01f, $"Alerts: meals in the archive feed nobody ({now - food:F1} of 0)");
        now = map.resourceCounter.TotalHumanBabyEdibleNutrition;
        Record(Math.Abs(now - babies) < .01f, $"Alerts: baby food in the archive feeds nobody ({now - babies:F1} of 0)");
        Record(food >= 4 || Low(typeof(Alert_LowFood), "MapWithLowFood"), "Alerts: the low food alert stays");
        Record(Low(typeof(Alert_LowMedicine), "MapWithLowMedicine"), "Alerts: the low medicine alert stays");

        GenSpawn.Spawn(Stack(meal, 10), At(6, 0), map);
        GenSpawn.Spawn(Stack(ThingDefOf.MedicineIndustrial, 10), At(6, 1), map);
        Stock(meal);
        float added = map.resourceCounter.TotalHumanEdibleNutrition - food;
        float expected = 10 * meal.GetStatValueAbstract(StatDefOf.Nutrition);
        Record(Math.Abs(added - expected) < .01f, $"Alerts: meals in a storage zone count ({added:F1} of {expected:F1})");
        Record(!Low(typeof(Alert_LowFood), "MapWithLowFood") && !Low(typeof(Alert_LowMedicine), "MapWithLowMedicine"),
            "Alerts: both alerts end when colonists can reach the goods");
        pawn.Destroy();
        zone.Delete(false);
        Remove(archive);

        bool Low(Type alert, string method) =>
            alert.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Activator.CreateInstance(alert), null) == map;
    }

    private void StockAfterSave()
    {
        PrepareMap();
        int before = Stock(ThingDefOf.Steel);
        var old = Archive(At(0, 0));
        Fill(old, 4, _ => Stack(ThingDefOf.Steel, 60));
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "stock.xml");
        Scribe.saver.InitSaving(file, "stock");
        try { Scribe_Deep.Look(ref old, "building"); }
        finally { Scribe.saver.FinalizeSaving(); }
        Remove(old);
        Building_ColdStorage archive = null;
        Scribe.loader.InitLoading(file);
        try { Scribe_Deep.Look(ref archive, "building"); }
        finally { Scribe.loader.FinalizeLoading(); }
        GenSpawn.Spawn(archive, At(0, 0), map, Rot4.North, WipeMode.Vanish, true);
        int counted = Stock(ThingDefOf.Steel) - before;
        Record(counted == 240, $"Save: a loaded archive counts at once ({counted} of 240)");
        Remove(archive);
        File.Delete(file);
    }

    private void StockInWealth()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        map.wealthWatcher.ForceRecount();
        float before = map.wealthWatcher.WealthItems;
        Fill(archive, 5, _ => Stack(ThingDefOf.Gold, 100));
        float value = 500 * ThingDefOf.Gold.BaseMarketValue;
        foreach (bool power in new[] { true, false })
        {
            Power(archive, power);
            map.wealthWatcher.ForceRecount();
            float added = map.wealthWatcher.WealthItems - before;
            Record(Math.Abs(added - value) < 1, $"Wealth: the contents count once {(power ? "with" : "without")} power ({added:F0} of {value:F0})");
        }
        Remove(archive);
    }

    private void StockOnAnotherMap()
    {
        PrepareMap();
        var first = map;
        if (!TileFinder.TryFindPassableTileWithTraversalDistance(first.Tile, 2, 12, out var tile,
            t => TileFinder.IsValidTileForNewSettlement(t) && !Find.WorldObjects.AnyWorldObjectAt(t)))
            throw new InvalidOperationException("No second settlement tile.");
        int here = Stock(ThingDefOf.Steel);
        var home = SettleUtility.AddNewHome(tile, Faction.OfPlayer);
        secondMap = GetOrGenerateMapUtility.GetOrGenerateMap(tile, new IntVec3(90, 1, 90), home.def);
        try
        {
            ClearSecond();
            secondMap.resourceCounter.UpdateResourceCounts();
            int there = secondMap.resourceCounter.GetCount(ThingDefOf.Steel);
            var archive = (Building_ColdStorage)ThingMaker.MakeThing(ThingDef.Named(ArchiveName));
            archive.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(archive, secondMap.Center, secondMap);
            Fill(archive, 2, _ => Stack(ThingDefOf.Steel, 50));
            secondMap.resourceCounter.UpdateResourceCounts();
            there = secondMap.resourceCounter.GetCount(ThingDefOf.Steel) - there;
            int left = Stock(ThingDefOf.Steel) - here;
            Record(left == 0 && there == 100, $"Other map: the contents count only where the archive stands ({left} here, {there} of 100 there)");
        }
        finally
        {
            home.Destroy();
            map = first;
        }
    }
}
