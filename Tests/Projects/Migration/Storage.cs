using System.Security.Cryptography;
using System.Text;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;
using Verse.AI;
using Store = ProjectRimFactory.Storage.Building_MassStorageUnitPowered;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace RimFactory.MachineTests;

public sealed partial class MigrationProbe
{
    private static Store Dsu => At<Store>(24, 17);
    private static Port StoragePort => At<Port>(17, 17);
    private static Building_BeltConveyor Transfer => At<Building_BeltConveyor>(8, 17);
    private static Pawn[] Haulers => Map.mapPawns.FreeColonistsSpawned.Where(p =>
        p.Name is NameTriple n && n.Last == "Migration").OrderBy(p => p.thingIDNumber).ToArray();
    private readonly ResourceBalance ledger = new();
    private Pawn[] people;
    private bool auditing;
    private string lastCargo;
    private int deposits, withdrawals;
    private int previousJade, previousGold;
    private static int Stored(string name) => Dsu.StoredItems.Where(t => t.def.defName == name).Sum(t => t.stackCount);
    private static int Output => At(9, 17).GetThingList(Map).Where(t => t.def == ThingDefOf.Gold).Sum(t => t.stackCount);

    private static void BuildStorage()
    {
        var store = Warehouse(24, 17, "Steel", "Gold", "Jade");
        Build<Port>("PRF_IOPort_II", 17, 17).BoundStorageUnit = store;
        Build<Building_BeltConveyor>("PRF_Conveyor_Simple_I", 8, 17, Rot4.East);
        foreach (int x in new[] { 12, 20 })
        {
            Pawn p;
            do { p = PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer); }
            while (p.Downed || p.WorkTypeIsDisabled(WorkTypeDefOf.Hauling) ||
                !p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) ||
                p.GetStatValue(StatDefOf.MoveSpeed) < 4);
            p.Name = new NameTriple("Test", "Carrier" + x, "Migration");
            GenSpawn.Spawn(p, At(x, 8), Map);
            p.inventory.innerContainer.ClearAndDestroyContents();
            p.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
            p.workSettings.DisableAll();
            foreach (var n in p.needs.AllNeeds) n.CurLevelPercentage = 0.95f;
            var wait = JobMaker.MakeJob(JobDefOf.Wait);
            wait.expiryInterval = 20000;
            p.jobs.StartJob(wait, JobCondition.InterruptForced);
        }
    }

    private void StartStorage()
    {
        var store = Dsu;
        for (int i = 0; i < 767; i++)
        {
            var t = ThingMaker.MakeThing(i < 766 ? ThingDefOf.Steel : ThingDefOf.Gold);
            t.stackCount = i < 766 ? 75 : 7;
            store.HandleNewItem(t);
            t.SetForbidden(false, false);
        }
        Require(store.StoredItemsCount == 767 && store.Powered, "DSU not at 767/768");
        var a = Haulers[0];
        var jade = Item("Jade", 8, a.Position);
        var job = HaulAIUtility.HaulToStorageJob(a, jade, false);
        Require(job?.def == JobDefOf.HaulToCell && job.targetB.Cell.GetSlotGroup(Map)?.parent == store, "No DSU intake job");
        a.jobs.StartJob(job, JobCondition.InterruptForced);
        TrackStorage();
        int limit = Age + 80;
        while (a.carryTracker.CarriedThing != jade && Age < limit) Step();
        store.GetComp<CompFlickable>().DoFlick();
        while (store.Powered && Age < limit) Step();
        Require(!store.Powered && a.carryTracker.CarriedThing == jade && a.pather.Moving &&
            Map.reservationManager.ReservedBy(job.targetB, a, job), "No live delivery and reservation during outage");
    }

    private void TrackStorage()
    {
        people = Haulers;
        Require(people.Length == 2, "Missing hauler");
        ledger.Change("Steel", 766 * 75);
        ledger.Change("Jade", 8);
        ledger.Change("Gold", 7);
        previousJade = Stored("Jade");
        previousGold = Stored("Gold");
        auditing = true;
        AuditStorage();
    }

    private void ResumeStorage()
    {
        if (NewOrder)
        {
            ledger.Change("Gold", 3);
            var extra = ThingMaker.MakeThing(ThingDefOf.Gold);
            extra.stackCount = 3;
            Require(Transfer.AcceptsThing(extra), "New shipment rejected");
            return;
        }
        Check(!Dsu.Powered, "DSU unexpectedly powered during outage");
        if (plan.GoldStockpile)
        {
            // A separate diagnostic. The original and the first tick remain identical.
            var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, Map.zoneManager);
            Map.zoneManager.RegisterZone(zone);
            zone.settings.filter.SetDisallowAll();
            zone.settings.filter.SetAllow(ThingDefOf.Gold, true);
            zone.settings.Priority = StoragePriority.Critical;
            zone.AddCell(At(9, 17));
            Note("Designated the output as Critical gold storage");
        }
        if (!Dsu.GetComp<CompFlickable>().SwitchIsOn) Dsu.GetComp<CompFlickable>().DoFlick();
        while (!Dsu.Powered && Age < 300) Step();
        Require(Dsu.Powered, "DSU failed to reconnect");
        // Vanilla may cancel a haul when its destination loses power. Reissue only
        // for the surviving dropped stack, never by recreating a load.
        var carrier = people[0];
        if (carrier.CurJobDef != JobDefOf.HaulToCell && Stored("Jade") == 0)
        {
            var jade = Map.listerThings.ThingsOfDef(ThingDef.Named("Jade")).Single();
            var retry = HaulAIUtility.HaulToStorageJob(carrier, jade, false);
            Require(retry?.targetB.Cell.GetSlotGroup(Map)?.parent == Dsu, "Cannot retry the dropped cargo");
            Note($"Retry {jade.ThingID} from {jade.Position} by {carrier.ThingID}");
            carrier.jobs.StartJob(retry, JobCondition.InterruptForced);
        }
        var worker = people[1];
        var gold = Dsu.StoredItems.Single(t => t.def == ThingDefOf.Gold);
        var job = JobMaker.MakeJob(JobDefOf.HaulToCell, gold, At(7, 17));
        job.count = 7;
        job.haulMode = HaulMode.ToCellNonStorage;
        job.playerForced = true;
        worker.jobs.StartJob(job, JobCondition.InterruptForced);
        Note($"Power restored, requested {gold.ThingID} by {worker.ThingID}");
        while ((!gold.Spawned || gold.Position != At(7, 17)) && Age < 1100) Step();
        if (gold.Spawned && gold.Position == At(7, 17))
        {
            Step();
            Require(Transfer.AcceptsThing(gold), "Transfer belt refused the delivery");
        }
    }

    private void AuditStorage()
    {
        if (!auditing) return;
        ledger.Begin();
        var store = Dsu;
        int slots = 0;
        void Count(Thing t, string where)
        {
            if (t != null && ledger.Tracks(t.def.defName)) ledger.Count(t.thingIDNumber, t.def.defName, t.stackCount, where);
        }
        foreach (var item in Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
        {
            if (!ledger.Tracks(item.def.defName)) continue;
            if (store.HoldsPos(item.Position)) slots++;
            Count(item, "map");
        }
        foreach (var pawn in Map.mapPawns.AllPawnsSpawned)
        {
            Count(pawn.carryTracker?.CarriedThing, pawn.ThingID);
            if (pawn.inventory != null) foreach (var item in pawn.inventory.innerContainer) Count(item, pawn.ThingID);
        }
        foreach (var cargo in Transfer.GetDirectlyHeldThings()) Count(cargo, "belt");
        try { ledger.Verify(); }
        catch (InvalidDataException e) { Check(false, e.Message); }
        Check(slots <= 768 && store.StoredItemsCount <= 768, "DSU exceeded its capacity");
        int jade = Stored("Jade"), gold = Stored("Gold");
        if (jade > previousJade) deposits++;
        if (gold < previousGold) withdrawals++;
        previousJade = jade;
        previousGold = gold;
        string status = $"DSU {slots}/{store.StoredItemsCount} power={store.Powered} jade={jade} gold={gold} " +
            $"carried={string.Join(",", people.Select(p => p.carryTracker.CarriedThing?.ThingID))} output={Output}";
        if (status != lastCargo)
        {
            Note(lastCargo = status);
            foreach (var pawn in people.Where(p => p.carryTracker.CarriedThing != null))
                Note($"{pawn.ThingID} carrying {pawn.carryTracker.CarriedThing.ThingID} job={pawn.CurJobDef?.defName} " +
                    $"giver={pawn.CurJob?.workGiverDef?.defName} target={pawn.CurJob?.targetB.Cell} forced={pawn.CurJob?.playerForced}");
        }
    }

    private void CaptureStorage(Dictionary<string, string> s)
    {
        var store = Dsu;
        Check(StoragePort.BoundStorageUnit == store, "DSU disconnected from port");
        s["dsu"] = $"{store.ThingID}/{store.Powered}/{store.GetComp<CompFlickable>().SwitchIsOn}/{Filter(store.GetStoreSettings())}/" +
            $"{StoragePort.ThingID}/{((Building)StoragePort.BoundStorageUnit)?.ThingID}/{store.StoredItemsCount}/" +
            $"{Stored("Steel")}/{Stored("Gold")}/{Stored("Jade")}/{Output}";
        s["port.flags.storage"] = plan.Old ? "absent" : Flags(StoragePort);
        if (At(9, 17).GetZone(Map) is Zone_Stockpile zone)
            s["gold.zone"] = $"{zone.GetUniqueLoadID()}/{zone.settings.Priority}/{Filter(zone.settings)}";
        s["dsu.items"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(",",
            store.StoredItems.OrderBy(t => t.thingIDNumber).Select(t => $"{t.ThingID}x{t.stackCount}@{t.Position}")))));
        foreach (var p in Haulers)
        {
            var job = p.CurJobDef == JobDefOf.HaulToCell ? p.CurJob : null;
            s["carrier." + p.ThingID] = $"{p.carryTracker.CarriedThing?.ThingID}/{job?.GetUniqueLoadID()}/" +
                $"{job?.targetB.Cell}/{(job != null && Map.reservationManager.ReservedBy(job.targetB, p, job))}";
        }
    }

    private void FinishStorage()
    {
        if (plan.GoldStockpile)
            Check(At(9, 17).GetZone(Map) is Zone_Stockpile zone && zone.settings.Priority == StoragePriority.Critical &&
                Filter(zone.settings) == "Gold", "Output stockpile lost");
        int expected = plan.Stage is "restart1" or "restart2" ? 0 : 1;
        Note($"Deposits {deposits}, withdrawals {withdrawals}");
        Check(deposits == expected && withdrawals == expected && Dsu.Powered && Dsu.StoredItemsCount == 767 &&
            Stored("Jade") == 8 && Stored("Gold") == 0 && Output == (NewOrder ? 10 : 7), "Wrong DSU throughput or terminal balance");
        Check(people.All(p => p.carryTracker.CarriedThing == null && p.CurJobDef != JobDefOf.HaulToCell) &&
            !Map.reservationManager.ReservationsReadOnly.Any(r => people.Contains(r.Claimant) &&
                (r.Target.Thing != null && ledger.Tracks(r.Target.Thing.def.defName) || Dsu.HoldsPos(r.Target.Cell))),
            "Haul, reservation or cargo stuck");
    }
}
