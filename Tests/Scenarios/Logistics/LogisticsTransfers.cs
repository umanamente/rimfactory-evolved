using RimWorld;
using Verse;
using Verse.AI;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class Warehouse
    {
        private bool Reserved(Pawn p, Job j) => Map.reservationManager.ReservedBy(j.targetB, p, j);
        // RimWorld recycles Job instances. An old job reference may already denote a wander job.
        private static bool Hauling(Pawn p) => p.CurJobDef == JobDefOf.HaulToCell;
        private static bool Via(Pawn pawn, Thing cargo, Port port) =>
            pawn.carryTracker.CarriedThing == cargo && pawn.pather.Destination.Cell == port.Position;

        private Job Intake(Pawn pawn, Thing cargo)
        {
            var job = HaulAIUtility.HaulToStorageJob(pawn, cargo, false);
            if (job?.def != JobDefOf.HaulToCell || job.targetB.Cell.GetSlotGroup(Map)?.parent != store ||
                job.haulMode != HaulMode.ToCellStorage) throw new InvalidDataException($"No DSU job for {cargo}");
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
            probe.Check(pawn.CurJob == job && Reserved(pawn, job), $"{pawn.ThingID} reserved {job.targetB.Cell} for {cargo}");
            return job;
        }

        private Job Withdraw(Pawn pawn, Thing item, IntVec3 target, int count = 5)
        {
            var job = JobMaker.MakeJob(JobDefOf.HaulToCell, item, target);
            job.count = count;
            job.haulMode = HaulMode.ToCellNonStorage;
            job.playerForced = true;
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
            Note($"Withdrawal job={pawn.CurJob} pos={pawn.Position} item={item.Position} reserved={Map.reservationManager.IsReserved(item)}");
            probe.Check(pawn.CurJob == job && Map.reservationManager.ReservedBy(item, pawn, job) &&
                item.Position == ports.Single().Position, $"{pawn.ThingID} reserved {item} on the tray");
            return job;
        }

        // Every yield requests one actual game tick. Both runners use the same deadlines,
        // assignments and balance checks, regardless of the number of rendered frames.
        private IEnumerable<int> WaitFor(Func<bool> ready,int limit,string reason)
        {
            for (int i = 0; !ready() && i < limit; i++) yield return 1;
            if (!ready()) throw new TimeoutException($"+{Age} after {limit} ticks: {reason}. {last}");
        }

        internal IEnumerable<int> DuplexSteps()
        {
            var port = Connect(Cell(0, 0));
            Pull(-1, "Steel");
            Pull(1, "WoodLog");
            PowerUp("Steel", "WoodLog", "Silver", "ComponentIndustrial");
            var a = Colonist(-1, -6);
            var b = Colonist(1, 6);
            var c = Colonist(16, 1);
            var d = Colonist(0, -2);
            var steel = Supply("Steel", 14, a.Position);
            var wood = Supply("WoodLog", 18, b.Position);
            var silver = Supply("Silver", 5);
            var parts = Supply("ComponentIndustrial", 5);
            Withdraw(d, silver, Cell(-15, -7));
            var incomingA = Intake(a, steel);
            var incomingB = Intake(b, wood);
            foreach (var tick in WaitFor(() => d.carryTracker.CarriedThing == silver, 45, "silver pickup")) yield return tick;
            var two = Withdraw(c, parts, Cell(5, -7));
            int start = Age;
            foreach (var tick in WaitFor(() => Via(a, steel, port) && Via(b, wood, port), 45, "two inbound routes")) yield return tick;
            Mark("routes", Reserved(a, incomingA) && Reserved(b, incomingB) &&
                incomingA.targetB.Cell != incomingB.targetB.Cell && d.carryTracker.CarriedThing == silver &&
                parts.Position == port.Position, "Two inbound loads, carried silver and reserved components on one port");
            foreach (var tick in WaitFor(() => AtCell(Cell(-2, 0), "Steel") == 14 &&
                AtCell(Cell(2, 0), "WoodLog") == 18, 300, "arm deliveries")) yield return tick;
            Mark("parallel", d.carryTracker.CarriedThing == silver && parts.Position == port.Position &&
                Map.reservationManager.ReservedBy(parts, c, two) && transfers.Any(t => t.Incoming && t.Actor == a) &&
                transfers.Any(t => t.Incoming && t.Actor == b) && armLoads.Contains((arms[0].thingIDNumber, "Steel", 14)) &&
                armLoads.Contains((arms[1].thingIDNumber, "WoodLog", 18)),
                "Both arms delivered while silver was in transit and components still reserved");
            // A colonist who finished an order may pick up a delivered stack on the way and bring it back to the storage.
            foreach (string id in new[] { "Steel", "WoodLog", "Silver", "ComponentIndustrial" })
                store.GetStoreSettings().filter.SetAllow(ThingDef.Named(id), false);
            foreach (var tick in WaitFor(() => AtCell(Cell(-15, -7), "Silver") == 5 && AtCell(Cell(5, -7), "ComponentIndustrial") == 5 &&
                !Hauling(c) && !Hauling(d), 520 - (Age - start), "four deliveries")) yield return tick;
            Mark("delivered", store.StoredItemsCount == 0 && !Map.reservationManager.IsReserved(silver) &&
                !Map.reservationManager.IsReserved(parts), "Steel/wood/silver/components = 14/18/5/5, DSU empty, claims released");
        }

        private void Split()
        {
            var port = Connect(Cell(0, 0));
            Pull(-1, "Gold");
            PowerUp("Gold");
            var pawn = Colonist(12, 2);
            var gold = Supply("Gold", 11);
            var claim = JobMaker.MakeJob(JobDefOf.Wait);
            claim.expiryInterval = 600;
            pawn.jobs.StartJob(claim, JobCondition.InterruptForced);
            bool Intact() => gold.Spawned && gold.Position == store.Position && gold.stackCount == 11 &&
                store.StoredItems.Contains(gold) && port.Position.GetFirstItem(Map) == null && transfers.Count == 0;
            probe.Check(Map.reservationManager.Reserve(pawn, claim, gold, stackCount: 4), "Reserved 4 of 11 gold");
            port.PlaceThingNow(gold);
            Observe(150);
            Mark("ordinary", Intact() && Map.reservationManager.ReservedBy(gold, pawn, claim),
                "Arm and tray both respect a partial claim on the original stack");
            Map.reservationManager.Release(gold, pawn, claim);
            var physical = Map.physicalInteractionReservationManager;
            physical.Reserve(pawn, claim, gold);
            port.PlaceThingNow(gold);
            Observe(150);
            Mark("physical", Intact() && physical.IsReservedBy(pawn, gold) && !Map.reservationManager.IsReserved(gold),
                "Arm and tray both respect physical interaction alone");
            physical.Release(pawn, claim, gold);
            var target = Cell(9, -5);
            Withdraw(pawn, gold, target, 4);
            Until(() => pawn.carryTracker.CarriedThing is { stackCount: 4 }, 350, "partial pickup");
            Mark("pickup", pawn.carryTracker.CarriedThing.def == gold.def && !physical.IsReserved(gold),
                "Claim released and pawn picked up 4 gold");
            Until(() => AtCell(target, "Gold") == 4 && AtCell(Cell(-2, 0), "Gold") == 7 && !Hauling(pawn),
                650, "partial delivery and arm pickup of remainder");
            Mark("remainder", store.StoredItemsCount == 0 && armLoads.Contains((arms.Single().thingIDNumber, "Gold", 7)),
                "Pawn delivered 4, arm delivered 7, DSU empty");
        }

        private void Recovery()
        {
            var port = Connect(Cell(0, 0));
            PowerUp("Plasteel", "Gold", "Silver");
            var a = Colonist(0, 6);
            var load = Supply("Plasteel", 11, a.Position);
            var job = Intake(a, load);
            var dest = job.targetB.Cell;
            Until(() => Via(a, load, port), 45, "route before disconnect");
            port.BoundStorageUnit = null;
            Note("Disconnect after pickup");
            Until(() => a.pather.Destination.Cell == dest && a.carryTracker.CarriedThing == load, 180, "reroute to DSU");
            probe.Check(Reserved(a, job) && !load.Spawned, "Original cell still reserved during fallback");
            Until(() => load.Spawned && store.HoldsPos(load.Position), 900, "direct delivery");
            bool direct = a.Position.DistanceTo(dest) < 2;
            Until(() => store.StoredItems.Contains(load) && !Hauling(a), 90, "direct intake indexed");
            Mark("redirect", direct && !Map.reservationManager.IsReserved(dest) &&
                Stored("Plasteel") == 11, "Link severed in transit, original DSU received 11 plasteel directly");
            port.BoundStorageUnit = store;
            var b = Colonist(0, -6);
            var rejected = Supply("Gold", 7, b.Position);
            Intake(b, rejected);
            Until(() => Via(b, rejected, port), 45, "route before filter change");
            store.GetStoreSettings().filter.SetAllow(rejected.def, false);
            Until(() => !Hauling(b) && b.carryTracker.CarriedThing == null, 240, "rejected item released");
            Mark("reject", rejected.Spawned && !store.HoldsPos(rejected.Position) &&
                !Map.reservationManager.IsReserved(rejected) && Stored("Gold") == 0, "Filter changed, all 7 gold safely dropped");
            var c = Colonist(2, 6);
            var fresh = Supply("Silver", 12, c.Position);
            Intake(c, fresh);
            Until(() => transfers.Any(t => t.Incoming && t.Actor == c), 350, "port intake before withdrawal");
            // Issue the second order at the observed drop boundary without advancing time.
            int tick = Age;
            var d = Colonist(13, 2);
            Withdraw(d, load, Cell(6, -5), 4);
            Mark("same-tick", Age == tick && transfers.Last(t => t.Incoming).Tick == tick &&
                fresh.Spawned && store.HoldsPos(fresh.Position), "Silver intake and partial plasteel order issued on the same tick");
            d.jobs.EndCurrentJob(JobCondition.InterruptForced);
            Until(() => store.StoredItems.Contains(load) && store.StoredItems.Contains(fresh) && !Hauling(c), 180, "orphan tray return");
            Mark("return", !Hauling(d) && Stored("Plasteel") == 11 && Stored("Silver") == 12 &&
                !Map.reservationManager.IsReserved(load), "Cancelled before pickup, all 11 returned once, 12 silver stored");
        }
    }
}
