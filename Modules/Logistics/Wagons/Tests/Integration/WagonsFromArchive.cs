using System.Collections;
using HarmonyLib;
using ProjectRimFactory.Storage;
using ProjectRimFactory.Wagons;
using RimWorld;
using Verse;

namespace RimFactory.MachineTests;

// A wagon takes materials and fuel from an archive. It never puts anything back.
public sealed partial class MachineTests
{
    private void WagonsFromArchive()
    {
        Section("Build", WagonBuilds);
        Section("Two wagons", TwoWagons);
        Section("Power", WagonLosesPower);
        Section("Packed", WagonArchivePacked);
        Section("Port", WagonAndPort);
        Section("Fuel", WagonFuel);
        Section("Return", WagonKeepsSurplus);
        Section("Save", WagonLinksSaved);
    }

    private static IList WagonList(Wagon wagon, string name) => (IList)AccessTools.Field(typeof(Wagon), name).GetValue(wagon);

    private static void WagonSet(object target, string name, object value) => AccessTools.Field(target.GetType(), name).SetValue(target, value);

    private Wagon Courier(IntVec3 cell, float fuel = 15)
    {
        var wagon = (Wagon)Place("RFE_WagonCourier", cell);
        WagonSet(wagon, "LastPark", Find.TickManager.TicksGame - 500);
        if (fuel > 0) wagon.GetComp<CompRefuelable>().Refuel(fuel);
        return wagon;
    }

    private static SupplyLink Connect(Wagon wagon, Thing store, int reserve = 0)
    {
        var link = new SupplyLink { Reserve = reserve };
        WagonSet(link, "Store", store);
        WagonList(wagon, "Links").Add(link);
        return link;
    }

    // Keeps this much of a material, without any building site.
    private static void Keep(Wagon wagon, ThingDef def, int count)
    {
        WagonSet(wagon, "Auto", false);
        WagonList(wagon, "Pins").Add(new StockPin { Material = def, Minimum = count, Maximum = count });
        AccessTools.Method(typeof(Wagon), "Changed").Invoke(wagon, null);
    }

    private static void Install(Wagon wagon, string module)
    {
        var installed = WagonList(wagon, "Installed");
        installed.Add(Enum.Parse(installed.GetType().GetGenericArguments()[0], module));
    }

    private int Loaded(Wagon wagon, ThingDef def) => wagon.OccupiedRect().Cells.SelectMany(c => c.GetThingList(map))
        .Where(t => t.def == def).Sum(t => t.stackCount);

    // Stops at the first delivery. The rest of the ticks keeps the length of the test equal.
    private int FirstLoad(Wagon wagon, out int loaded)
    {
        int rest = 400;
        while (rest > 0 && Loaded(wagon, ThingDefOf.Gold) == 0) { Advance(1); rest--; }
        loaded = Loaded(wagon, ThingDefOf.Gold);
        return rest;
    }

    private void WagonBuilds()
    {
        PrepareMap();
        // Only the steel in the archive may reach the site.
        foreach (var thing in map.listerThings.ThingsOfDef(ThingDefOf.Steel).ToArray()) thing.Destroy();
        var archive = Archive(At(-10, 0));
        Fill(archive, 20, _ => Stack(ThingDefOf.Steel, 10));
        var wagon = Courier(At(0, 0));
        Connect(wagon, archive);
        var cells = Enumerable.Range(3, 6).Select(x => At(x, 4)).ToArray();
        foreach (var cell in cells)
            GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall, cell, map, Rot4.North, Faction.OfPlayer, ThingDefOf.Steel);
        int price = 6 * ThingDefOf.Wall.CostStuffCount;
        Advance(1200);
        int loaded = Loaded(wagon, ThingDefOf.Steel), held = Held(archive, ThingDefOf.Steel);
        Record(loaded == price && held == 200 - price, $"Build: the wagon loads what the site needs ({loaded} of {price}, {held} left)");

        var builder = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        for (int i = 0; i < 50 && (builder.Downed || builder.WorkTypeIsDisabled(WorkTypeDefOf.Construction)); i++)
            builder = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
        GenSpawn.Spawn(builder, At(4, 8), map);
        builder.skills.GetSkill(SkillDefOf.Construction).Level = 20;
        builder.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
        builder.workSettings.DisableAll();
        builder.workSettings.SetPriority(WorkTypeDefOf.Construction, 1);
        foreach (var need in builder.needs.AllNeeds) need.CurLevelPercentage = .95f;
        Advance(6000);
        int walls = cells.Count(c => c.GetEdifice(map)?.def == ThingDefOf.Wall);
        Record(walls == 6, $"Build: a colonist builds the walls ({walls} of 6)");
        int total = Held(archive, ThingDefOf.Steel) + OnMap(ThingDefOf.Steel) + walls * ThingDefOf.Wall.CostStuffCount +
            (builder.carryTracker.CarriedThing?.def == ThingDefOf.Steel ? builder.carryTracker.CarriedThing.stackCount : 0);
        Record(total == 200, $"Build: no steel is lost or made ({total} of 200)");
        builder.Destroy();
        wagon.Destroy();
        Remove(archive);
    }

    private void TwoWagons()
    {
        PrepareMap();
        var archive = Archive(At(-10, 0));
        Fill(archive, 8, _ => Stack(ThingDefOf.Gold, 10));
        var wagons = new[] { Courier(At(0, 0)), Courier(At(0, 6)) };
        int outside = OnMap(ThingDefOf.Gold);
        foreach (var wagon in wagons)
        {
            Connect(wagon, archive, 20);
            Keep(wagon, ThingDefOf.Gold, 50);
        }
        int worst = 0, over = 0;
        for (int i = 0; i < 2400; i++)
        {
            Advance(1);
            worst = Math.Max(worst, Math.Abs(Held(archive, ThingDefOf.Gold) + OnMap(ThingDefOf.Gold) - outside - 80));
            over = Math.Max(over, wagons.Max(w => Loaded(w, ThingDefOf.Gold)) - 50);
        }
        int loaded = wagons.Sum(w => Loaded(w, ThingDefOf.Gold)), held = Held(archive, ThingDefOf.Gold);
        Record(loaded == 60 && held == 20, $"Two wagons: both share the stock above the reserve ({loaded} of 60, {held} of 20 left)");
        Record(worst == 0, $"Two wagons: the total never changes ({worst} off)");
        Record(over <= 0, "Two wagons: none takes more than it wants");
        foreach (var wagon in wagons) wagon.Destroy();
        Remove(archive);
    }

    private void WagonLosesPower()
    {
        PrepareMap();
        var archive = Archive(At(-10, 0));
        Fill(archive, 3, _ => Stack(ThingDefOf.Gold, 100));
        int outside = OnMap(ThingDefOf.Gold);
        var wagon = Courier(At(0, 0));
        Connect(wagon, archive);
        Keep(wagon, ThingDefOf.Gold, 120);
        int rest = FirstLoad(wagon, out int part);
        Power(archive, false);
        Advance(rest + 300);
        int now = Loaded(wagon, ThingDefOf.Gold);
        Record(part is > 0 and < 120 && now == part, $"Power: an archive without power gives nothing ({now}, was {part})");
        Power(archive, true);
        Advance(1200);
        now = Loaded(wagon, ThingDefOf.Gold);
        Record(now == 120, $"Power: the wagon goes on when the power is back ({now} of 120)");
        int total = Held(archive, ThingDefOf.Gold) + OnMap(ThingDefOf.Gold) - outside;
        Record(total == 300, $"Power: nothing is lost ({total} of 300)");
        wagon.Destroy();
        Remove(archive);
    }

    private void WagonArchivePacked()
    {
        PrepareMap();
        var archive = Archive(At(-10, 0));
        Fill(archive, 1, _ => Stack(ThingDefOf.Gold, 100));
        int outside = OnMap(ThingDefOf.Gold);
        var wagon = Courier(At(0, 0));
        var link = Connect(wagon, archive);
        Keep(wagon, ThingDefOf.Gold, 90);
        int rest = FirstLoad(wagon, out int part);
        var package = archive.MakeMinified();
        Advance(rest);
        int now = Loaded(wagon, ThingDefOf.Gold), total = Held(archive, ThingDefOf.Gold) + OnMap(ThingDefOf.Gold) - outside;
        Record(part is > 0 and < 90 && now == part && total == 100, $"Packed: the delivery stops and nothing is lost ({now}, was {part}, {total} of 100)");
        Record(WagonList(wagon, "Links").Contains(link), "Packed: the link sleeps");
        package.GetDirectlyHeldThings().Remove(archive);
        package.Destroy();
        GenSpawn.Spawn(archive, At(-10, 6), map);
        Power(archive, true);
        Fill(archive, 1, _ => Stack(ThingDefOf.Gold, 100));
        Advance(1200);
        now = Loaded(wagon, ThingDefOf.Gold);
        Record(now == 90, $"Packed: the link works again after the archive is installed ({now} of 90)");
        wagon.Destroy();
        Remove(archive);
    }

    // The port takes stacks between two deliveries to the wagon.
    private void WagonAndPort()
    {
        PrepareMap();
        var archive = Archive(At(-10, 0));
        Fill(archive, 2, _ => Stack(ThingDefOf.Gold, 40));
        int outside = OnMap(ThingDefOf.Gold);
        var wagon = Courier(At(0, 0));
        Connect(wagon, archive);
        Keep(wagon, ThingDefOf.Gold, 90);
        int rest = FirstLoad(wagon, out _);
        var port = Port(At(-4, 6), archive, StorageIOMode.Output);
        Power(port, true);
        int worst = 0;
        for (int i = 0; i < 1100 + rest; i++)
        {
            Advance(1);
            worst = Math.Max(worst, Math.Abs(Held(archive, ThingDefOf.Gold) + OnMap(ThingDefOf.Gold) - outside - 80));
        }
        int atPort = port.Position.GetThingList(map).Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount);
        int loaded = Loaded(wagon, ThingDefOf.Gold);
        Record(worst == 0 && atPort > 0 && loaded > 0 && atPort + loaded == 80, $"Port: port and wagon share the stock ({atPort} and {loaded} of 80, {worst} off)");
        port.Destroy();
        wagon.Destroy();
        Remove(archive);
    }

    private void WagonFuel()
    {
        PrepareMap();
        var archive = Archive(At(-10, 0));
        Fill(archive, 5, _ => Stack(ThingDefOf.Chemfuel, 10));
        var wagon = Courier(At(0, 0), 0);
        WagonSet(wagon, "Auto", false);
        Install(wagon, "NetworkRefuel");
        Connect(wagon, archive, 10);
        var tank = wagon.GetComp<CompRefuelable>();
        Power(archive, false);
        Advance(120);
        Record(tank.Fuel == 0, "Fuel: an archive without power gives no fuel");
        Power(archive, true);
        Advance(120);
        int used = 50 - Held(archive, ThingDefOf.Chemfuel);
        Record(used > 10 && Math.Abs(tank.Fuel - used * tank.Props.FuelMultiplierCurrentDifficulty) < .01f,
            $"Fuel: several partial stacks fill the tank ({used} used, {tank.Fuel:F1} in the tank)");
        tank.ConsumeFuel(tank.Fuel);
        Advance(60);
        tank.ConsumeFuel(tank.Fuel);
        Advance(120);
        Record(Held(archive, ThingDefOf.Chemfuel) == 10, $"Fuel: the reserve stays ({Held(archive, ThingDefOf.Chemfuel)} of 10)");
        wagon.Destroy();
        Remove(archive);
    }

    private void WagonKeepsSurplus()
    {
        PrepareMap();
        var archive = Archive(At(-10, 0));
        var digital = (Building_MassStorageUnit)Place(DigitalName, At(-10, 8));
        digital.PostMapInit();
        Power(digital, true);
        int outside = OnMap(ThingDefOf.Gold);
        var wagon = Courier(At(0, 0));
        WagonSet(wagon, "Auto", false);
        Install(wagon, "Gateway");
        WagonSet(wagon, "SendEnabled", true);
        ((ThingFilter)AccessTools.Field(typeof(Wagon), "SendFilter").GetValue(wagon)).SetAllow(ThingDefOf.Gold, true);
        var direction = AccessTools.Field(typeof(SupplyLink), "Direction");
        var both = Enum.Parse(direction.FieldType, "Both");
        direction.SetValue(Connect(wagon, archive), both);
        AccessTools.Method(typeof(Wagon), "Changed").Invoke(wagon, null);
        GenSpawn.Spawn(Stack(ThingDefOf.Gold, 60), wagon.AllSlotCellsList()[0], map);
        Advance(900);
        int loaded = Loaded(wagon, ThingDefOf.Gold), total = Held(archive, ThingDefOf.Gold) + OnMap(ThingDefOf.Gold) - outside;
        Record(loaded == 60 && Held(archive, ThingDefOf.Gold) == 0 && total == 60, $"Return: nothing goes into the archive ({loaded} of 60 on the wagon, {total} in all)");
        direction.SetValue(Connect(wagon, digital), both);
        Advance(900);
        int stored = digital.StoredItems.Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount);
        total = Held(archive, ThingDefOf.Gold) + OnMap(ThingDefOf.Gold) - outside;
        Record(stored == 60 && total == 60, $"Return: a digital storage unit still takes the surplus ({stored} of 60, {total} in all)");
        wagon.Destroy();
        foreach (var item in digital.StoredItems.ToArray()) item.Destroy();
        digital.Destroy();
        Remove(archive);
    }

    private void WagonLinksSaved()
    {
        PrepareMap();
        foreach (string name in new[] { DigitalName, ArchiveName })
        {
            var store = Place(name, At(-10, 0));
            var link = new SupplyLink { Reserve = 7 };
            WagonSet(link, "Store", store);
            string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "links.xml");
            string id = store.GetUniqueLoadID();
            Scribe.saver.InitSaving(file, "links");
            try { Scribe_Deep.Look(ref store, "building"); Scribe_Deep.Look(ref link, "link"); }
            finally { Scribe.saver.FinalizeSaving(); }
            store.Destroy();
            // Older saves have exactly this line.
            bool same = File.ReadAllText(file).Contains($"<store>{id}</store>");
            Thing loadedStore = null;
            SupplyLink loadedLink = null;
            Scribe.loader.InitLoading(file);
            try { Scribe_Deep.Look(ref loadedStore, "building"); Scribe_Deep.Look(ref loadedLink, "link"); }
            finally { Scribe.loader.FinalizeLoading(); }
            var target = AccessTools.Field(typeof(SupplyLink), "Store").GetValue(loadedLink);
            Record(same && target != null && target == loadedStore && loadedLink.Reserve == 7, $"Save: the link to {name} is kept");
            File.Delete(file);
        }
    }
}
