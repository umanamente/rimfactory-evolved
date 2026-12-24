using System.Reflection;
using System.Runtime.CompilerServices;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

// Every section runs, even when an earlier one fails.
public sealed partial class MachineTests
{
    private const string ArchiveName = "PRF_ColdStorageUnit_I";
    private const int ArchiveLimit = 10000;

    private void Section(string name, Action action)
    {
        try { action(); }
        catch (Exception e) { Record(false, $"{name}: {e.GetType().Name} {e.Message}"); Report(e.ToString()); }
    }

    private Building_ColdStorage Archive(IntVec3 cell, bool power = true)
    {
        var archive = (Building_ColdStorage)Place(ArchiveName, cell);
        archive.PostMapInit();
        Power(archive, power);
        return archive;
    }

    private static void Power(Thing building, bool on) => building.TryGetComp<CompPowerTrader>().PowerOn = on;

    private static Thing Stack(ThingDef def, int count)
    {
        var item = ThingMaker.MakeThing(def);
        item.stackCount = count;
        return item;
    }

    // Bypass the intake, which compares a new stack with every stored one.
    private static void Fill(Building_ColdStorage archive, int stacks, Func<int, Thing> make)
    {
        for (int i = 0; i < stacks; i++) archive.GetDirectlyHeldThings().TryAdd(make(i), false);
    }

    private static int Held(Building_ColdStorage archive, ThingDef def) =>
        archive.StoredItems.Where(t => t.def == def).Sum(t => t.stackCount);

    private int OnMap(ThingDef def) => map.listerThings.ThingsOfDef(def).Sum(t => t.stackCount);

    private static void Remove(Building_ColdStorage archive)
    {
        archive.GetDirectlyHeldThings().ClearAndDestroyContents();
        if (!archive.Destroyed) archive.Destroy();
    }

    private void ArchiveDelivery()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var steel = Stack(ThingDefOf.Steel, 20);
        GenSpawn.Spawn(steel, At(6, 0), map);
        bool Offered() => StoreUtility.TryFindBestBetterNonSlotGroupStorageFor(steel, null, map,
            StoragePriority.Unstored, Faction.OfPlayer, out var found) && found == archive;

        Record(Offered(), "Delivery: colonists can deliver to a powered archive with room");
        Power(archive, false);
        Record(!Offered(), "Delivery: an archive without power takes no deliveries");
        Power(archive, true);
        var access = typeof(Building_ColdStoragePowered).GetProperty("PortPanelAccess", BindingFlags.Instance | BindingFlags.NonPublic);
        access.SetValue(archive, false);
        Record(!Offered(), "Delivery: the colonist access button stops deliveries");
        access.SetValue(archive, true);
        Fill(archive, ArchiveLimit, _ => Stack(ThingDefOf.Gold, ThingDefOf.Gold.stackLimit));
        Record(archive.Accepts(archive.StoredItems[0]), "Delivery: a full archive still accepts its own contents");
        Record(!Offered(), "Delivery: a full archive takes no deliveries");
        Remove(archive);
        steel.Destroy();
    }

    private void ArchiveCapacity()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        int limit = ThingDefOf.Steel.stackLimit;
        var gold = Stack(ThingDefOf.Gold, 5);

        // The probe for Pick Up And Haul.
        archive.CapacityAt(gold, archive.Position, map, out int empty);
        Record(empty == ArchiveLimit * ThingDefOf.Gold.stackLimit, $"Capacity: an empty archive offers all its room ({empty})");

        // The same port has to work while there is room. Otherwise the top-up below proves nothing.
        var port = Port(At(6, 0), archive, StorageIOMode.Input);
        var first = Stack(ThingDefOf.Steel, 5);
        GenSpawn.Spawn(first, port.Position, map);
        Advance(20);
        Record(!first.Spawned && Held(archive, ThingDefOf.Steel) == 5, "Capacity: a port delivers to an archive with room");
        if (first.Spawned) first.Destroy();
        archive.GetDirectlyHeldThings().ClearAndDestroyContents();

        Fill(archive, ArchiveLimit - 8, i => Stack(ThingDefOf.Steel, i == 0 ? limit - 10 : limit));
        Record(archive.CanReceiveThing(gold), "Capacity: stack 9,993 is accepted");
        Fill(archive, 8, _ => Stack(ThingDefOf.Steel, limit));
        Record(archive.StoredItemsCount == ArchiveLimit && !archive.CanReceiveThing(gold), "Capacity: stack 10,001 is refused");
        Record(!archive.CapacityAt(gold, archive.Position, map, out int none) && none == 0, $"Capacity: a full archive offers no room ({none})");
        archive.CapacityAt(Stack(ThingDefOf.Steel, 5), archive.Position, map, out int partial);
        Record(partial == 10, $"Capacity: a full archive offers the room in its partial stack ({partial})");

        var topUp = Stack(ThingDefOf.Steel, 10);
        Record(archive.CanReceiveThing(topUp), "Capacity: a full archive tops up a partial stack");
        GenSpawn.Spawn(topUp, port.Position, map);
        Advance(20);
        Record(topUp.Destroyed && Held(archive, ThingDefOf.Steel) == ArchiveLimit * limit, "Capacity: a port tops up a full archive");
        if (!topUp.Destroyed) topUp.Destroy();

        archive.StoredItems[0].stackCount -= 10;
        var large = Stack(ThingDefOf.Steel, 25);
        GenSpawn.Spawn(large, port.Position, map);
        Advance(20);
        Record(large.Spawned && large.stackCount == 15 && Held(archive, ThingDefOf.Steel) == ArchiveLimit * limit,
            $"Capacity: the rest of a large stack stays at the port ({large.stackCount} of 15)");
        large.Destroy();
        archive.HandleNewItem(Stack(ThingDefOf.Gold, 5));
        Record(archive.StoredItemsCount == ArchiveLimit + 1 && Held(archive, ThingDefOf.Gold) == 5,
            "Capacity: a part returned by a port is kept above the limit");
        port.Destroy();
        Remove(archive);
    }

    // An older version had no limit for colonists, so its saves can hold more.
    private void ArchiveOldSave()
    {
        PrepareMap();
        const int stacks = ArchiveLimit + 3;
        var old = (Building_ColdStorage)ThingMaker.MakeThing(ThingDef.Named(ArchiveName));
        old.SetFactionDirect(Faction.OfPlayer);
        int limit = ThingDefOf.Steel.stackLimit;
        Fill(old, stacks, i => Stack(ThingDefOf.Steel, i == 0 ? limit - 10 : limit));
        string file = Path.Combine(GenFilePaths.SaveDataFolderPath, "archive.xml");
        Scribe.saver.InitSaving(file, "archive");
        try { Scribe_Deep.Look(ref old, "building"); }
        finally { Scribe.saver.FinalizeSaving(); }
        Building_ColdStorage archive = null;
        Scribe.loader.InitLoading(file);
        try { Scribe_Deep.Look(ref archive, "building"); }
        finally { Scribe.loader.FinalizeLoading(); }
        old.GetDirectlyHeldThings().ClearAndDestroyContents();

        Place("PowerConduit", At(0, 0));
        GenSpawn.Spawn(archive, At(0, 0), map, Rot4.North);
        archive.PostMapInit();
        Power(archive, true);
        Record(archive.StoredItemsCount == stacks, $"Old save: nothing is lost above the limit ({archive.StoredItemsCount} of {stacks})");
        var gold = Stack(ThingDefOf.Gold, 5);
        Record(!archive.CanReceiveThing(gold) && !archive.GetDirectlyHeldThings().CanAcceptAnyOf(gold), "Old save: no new stack enters");
        archive.HandleNewItem(Stack(ThingDefOf.Steel, 10));
        Record(archive.StoredItemsCount == stacks && Held(archive, ThingDefOf.Steel) == stacks * limit, "Old save: a partial stack is filled");
        Remove(archive);
        File.Delete(file);
    }

    // Both jobs start in the same tick. The archive must not be reserved for the first colonist.
    private void ArchiveHaulers()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var people = new[] { Hauler(At(8, 2)), Hauler(At(8, -2)) };
        var loads = new[] { Stack(ThingDefOf.Steel, 30), Stack(ThingDefOf.Steel, 25) };
        Start(loads);
        Record(people.All(p => p.CurJob?.def == JobDefOf.HaulToContainer && p.CurJob.targetB.Thing == archive),
            "Haulers: two colonists are on the way at the same time");
        Advance(600);
        Record(Held(archive, ThingDefOf.Steel) == 55, $"Haulers: both deliver ({Held(archive, ThingDefOf.Steel)} of 55)");
        Record(!map.enrouteManager.AnyEnrouteTo(archive), "Haulers: nothing stays marked as on the way");

        // Room for 40 pieces, two loads of 30.
        archive.GetDirectlyHeldThings().ClearAndDestroyContents();
        int limit = ThingDefOf.Steel.stackLimit;
        Fill(archive, ArchiveLimit, i => Stack(ThingDefOf.Steel, i == 0 ? limit - 40 : limit));
        int before = Held(archive, ThingDefOf.Steel), ground = OnMap(ThingDefOf.Steel);
        loads = [Stack(ThingDefOf.Steel, 30), Stack(ThingDefOf.Steel, 30)];
        Start(loads);
        Advance(600);
        int entered = Held(archive, ThingDefOf.Steel) - before;
        int carried = people.Sum(p => p.carryTracker.CarriedThing?.stackCount ?? 0);
        int outside = OnMap(ThingDefOf.Steel) - ground + carried;
        Record(entered == 40 && archive.StoredItemsCount == ArchiveLimit, $"Haulers: two loads fill the last room exactly ({entered} of 40)");
        Record(outside == 20, $"Haulers: the rest stays outside ({outside} of 20)");
        foreach (var pawn in people) pawn.Destroy();
        foreach (var thing in map.listerThings.ThingsOfDef(ThingDefOf.Steel).ToArray()) thing.Destroy();
        Remove(archive);

        void Start(Thing[] stacks)
        {
            for (int i = 0; i < people.Length; i++)
            {
                people[i].jobs.EndCurrentJob(JobCondition.InterruptForced, false);
                people[i].Position = At(8, i == 0 ? 2 : -2);
                people[i].Notify_Teleported();
                GenSpawn.Spawn(stacks[i], At(6, i == 0 ? 2 : -2), map);
                if (HaulAIUtility.HaulToStorageJob(people[i], stacks[i], false) is { } job)
                    people[i].jobs.StartJob(job, JobCondition.InterruptForced);
            }
        }

        Pawn Hauler(IntVec3 cell)
        {
            for (int attempt = 0; attempt < 50; attempt++)
            {
                var pawn = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer);
                if (pawn.Downed || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) ||
                    pawn.carryTracker.MaxStackSpaceEver(ThingDefOf.Steel) < 30 ||
                    pawn.GetStatValue(StatDefOf.MoveSpeed) < 4) continue;
                GenSpawn.Spawn(pawn, cell, map);
                pawn.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
                pawn.workSettings.DisableAll();
                foreach (var need in pawn.needs.AllNeeds) need.CurLevelPercentage = .95f;
                return pawn;
            }
            throw new InvalidOperationException("No suitable hauler.");
        }
    }

    private void ArchiveTrade()
    {
        PrepareMap();
        // Silver of the test colony must not hide the result.
        foreach (var thing in map.listerThings.ThingsOfDef(ThingDefOf.Silver).ToArray()) thing.Destroy();
        var archive = Archive(At(0, 0));
        archive.HandleNewItem(Stack(ThingDefOf.Silver, 500));
        bool Offered() => TradeUtility.AllLaunchableThingsForTrade(map).Any(t => t.ParentHolder == archive);

        Record(Offered(), "Trade: a powered archive offers its items");
        Power(archive, false);
        Record(!Offered(), "Trade: an archive without power offers nothing");
        Record(!TradePowered(), "Trade: an archive without power is no trade beacon");
        Record(!Sellable(), "Trade: a caravan cannot buy from an archive without power");
        Power(archive, true);
        Record(TradePowered(), "Trade: a powered archive is a trade beacon");
        Record(Sellable(), "Trade: a caravan can buy from a powered archive");

        Record(TradeUtility.ColonyHasEnoughSilver(map, 300), "Trade: silver in the archive can pay for a service");
        TradeUtility.LaunchSilver(map, 300);
        int left = Held(archive, ThingDefOf.Silver);
        Record(left == 200, $"Trade: a service of 300 takes the silver ({left} of 500 left)");

        var ship = new TradeShip(DefDatabase<TraderKindDef>.AllDefs.First(t => t.orbital));
        map.passingShipManager.AddShip(ship);
        TradeUtility.LaunchThingsOfType(ThingDefOf.Silver, 60, map, ship);
        Record(ship.Silver == 60 && Held(archive, ThingDefOf.Silver) == 140, $"Trade: a trader receives the payment ({ship.Silver} of 60)");
        map.passingShipManager.RemoveShip(ship);

        // No beacon covers the storage unit.
        var digital = (Building_MassStorageUnit)Place("PRF_DigitalStorageUnit_I", At(-10, 0));
        digital.PostMapInit();
        Power(digital, true);
        var coins = Stack(ThingDefOf.Silver, 200);
        coins.Position = digital.Position;
        digital.HandleNewItem(coins);
        Power(archive, false);
        TradeUtility.LaunchSilver(map, 80);
        int stored = digital.StoredItems.Sum(t => t.stackCount);
        Record(stored == 120 && Held(archive, ThingDefOf.Silver) == 140, $"Trade: a digital storage unit pays outside a beacon ({stored} of 120 left)");

        Power(archive, true);
        Place("OrbitalTradeBeacon", At(14, 14));
        GenSpawn.Spawn(Stack(ThingDefOf.Silver, 100), At(14, 12), map);
        Record(TradeUtility.ColonyHasEnoughSilver(map, 360) && !TradeUtility.ColonyHasEnoughSilver(map, 361), "Trade: all silver counts once");
        TradeUtility.LaunchSilver(map, 330);
        int rest = OnMap(ThingDefOf.Silver) + Held(archive, ThingDefOf.Silver);
        Record(rest == 30, $"Trade: storage units and a beacon pay together ({rest} of 30 left)");
        foreach (var thing in map.listerThings.ThingsOfDef(ThingDefOf.Silver).ToArray()) thing.Destroy();
        digital.Destroy();
        Remove(archive);

        // The method reads only the item. It needs no open trade window.
        bool Sellable() => (bool)typeof(TradeDeal).GetMethod("InSellablePosition", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(RuntimeHelpers.GetUninitializedObject(typeof(TradeDeal)), [archive.StoredItems[0], null]);

        bool TradePowered() => ProjectRimFactory.Common.HarmonyPatches.TradePatchHelper.AnyPowered(map);
    }

    private void ArchiveInBills()
    {
        PrepareMap();
        var archive = Archive(At(0, 0));
        var hats = ArchiveBill("Make_Apparel_Tuque", 0);
        hats.includeTainted = false;
        hats.qualityRange = new QualityRange(QualityCategory.Good, QualityCategory.Legendary);
        int before = Total(hats);
        var hat = (Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Tuque"), ThingDefOf.Cloth);
        hat.GetComp<CompQuality>().SetQuality(QualityCategory.Poor, ArtGenerationContext.Colony);
        archive.HandleNewItem(hat);
        Record(Total(hats) == before, "Bills: poor apparel in the archive does not count for a good quality");
        hat.GetComp<CompQuality>().SetQuality(QualityCategory.Good, ArtGenerationContext.Colony);
        Record(Total(hats) == before + 1, "Bills: apparel of the right quality counts once");
        hat.WornByCorpse = true;
        Record(Total(hats) == before, "Bills: tainted apparel does not count");

        var parts = ArchiveBill("Make_ComponentIndustrial", 1);
        int components = Total(parts);
        archive.HandleNewItem(Stack(ThingDefOf.ComponentIndustrial, 7));
        Record(Total(parts) == components + 7, $"Bills: components in the archive count once ({Total(parts) - components} of 7)");
        var blocks = ArchiveBill("Make_StoneBlocksGranite", 2);
        int stone = Total(blocks);
        archive.HandleNewItem(Stack(ThingDef.Named("BlocksGranite"), 20));
        Record(Total(blocks) == stone + 20, $"Bills: stone blocks in the archive count once ({Total(blocks) - stone} of 20)");

        Remove(archive);

        int Total(Bill_Production bill)
        {
            map.resourceCounter.UpdateResourceCounts();
            return bill.recipe.WorkerCounter.CountProducts(bill);
        }

        Bill_Production ArchiveBill(string name, int place)
        {
            var bench = (Building_WorkTable)Place("TableMachining", At(12, 10 - 5 * place));
            var bill = new Bill_Production(DefDatabase<RecipeDef>.GetNamed(name))
                { repeatMode = BillRepeatModeDefOf.TargetCount, targetCount = 1000 };
            bench.BillStack.AddBill(bill);
            return bill;
        }
    }

    private Building_StorageUnitIOBase Port(IntVec3 cell, Building_ColdStorage archive, StorageIOMode mode)
    {
        var port = (Building_StorageUnitIOBase)Place("PRF_IOPort_I", cell);
        port.IOMode = mode;
        port.BoundStorageUnit = archive;
        if (mode == StorageIOMode.Output)
        {
            port.GetStoreSettings().filter.SetDisallowAll();
            port.GetStoreSettings().filter.SetAllow(ThingDefOf.Gold, true);
        }
        return port;
    }

    private void ArchiveStock()
    {
        Section("Delivery", ArchiveDelivery);
        Section("Capacity", ArchiveCapacity);
        Section("Old save", ArchiveOldSave);
        Section("Haulers", ArchiveHaulers);
        Section("Trade", ArchiveTrade);
        Section("Bills", ArchiveInBills);
    }
}
