using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class Warehouse
    {
        private void Fill(int count)
        {
            probe.Check(store.ModExtensionCrate.limit == 768, "Core DSU capacity = 768");
            for (int i = 0; i < count; i++) Supply("Steel", ThingDefOf.Steel.stackLimit);
            Note($"Full fixture stacks: {string.Join(",", store.StoredItems.Select(t => t.thingIDNumber))}");
        }

        private void Capacity()
        {
            var port = Connect(Cell(0, 0));
            PowerUp("Steel", "Jade", "Uranium");
            Fill(767);
            var a = Colonist(0, -6);
            var b = Colonist(0, 6);
            var jade = Supply("Jade", 8, a.Position);
            var uranium = Supply("Uranium", 9, b.Position);
            Index();
            var first = Intake(a, jade);
            var second = Intake(b, uranium);
            int start = Age;
            Until(() => Via(a, jade, port) && Via(b, uranium, port), 40, "both haulers moving to port");
            Mark("overlap", first.targetB.Cell != second.targetB.Cell &&
                Reserved(a, first) && Reserved(b, second), "Two carriers, distinct reserved destination cells");
            Until(() => store.StoredItemsCount == 768 && a.carryTracker.CarriedThing == null &&
                b.carryTracker.CarriedThing == null && !Hauling(a) && !Hauling(b),
                1050 - (Age - start), "one acceptance and one safe refusal");
            var loser = store.StoredItems.Contains(jade) ? uranium : jade;
            var retry = loser == jade ? a : b;
            Mark("full", loser.Spawned && !store.HoldsPos(loser.Position) &&
                loser.Position.DistanceTo(retry.Position) <= 3 && jade.stackCount == 8 && uranium.stackCount == 9,
                $"767 → 768, 8 jade + 9 uranium, {loser.ThingID} safely outside at {loser.Position}");
            Index();
            var steel = store.StoredItems.First(t => t.def == ThingDefOf.Steel);
            var target = Cell(-9, 1);
            var other = Colonist(9, 2, fullLoad: steel);
            int capacity = other.carryTracker.AvailableStackSpace(steel.def);
            probe.Check(capacity >= steel.stackCount, $"Hauler capacity {capacity} for {steel.stackCount} steel");
            Withdraw(other, steel, target, steel.stackCount);
            Until(() => steel.Spawned && steel.Position == target && !Hauling(other), 650, "full stack withdrawn");
            // A colonist who finished an order may take the stack back to the storage and fill the last slot.
            steel.SetForbidden(true, false);
            Mark("withdraw", store.StoredItemsCount == 767 && steel.stackCount == steel.def.stackLimit &&
                !Map.reservationManager.IsReserved(steel), "Full stack delivered via port, 767 stacks, claim released");
            var final = Intake(retry, loser).targetB.Cell;
            Until(() => store.StoredItems.Contains(loser) && !Hauling(retry), 1050, "retry delivery");
            Mark("retry", store.StoredItemsCount == 768 && Stored("Jade") == 8 && Stored("Uranium") == 9 &&
                !Map.reservationManager.IsReserved(final), "Retry filled the last slot exactly once");
        }

        private void Merge()
        {
            PowerUp("Steel", "ComponentIndustrial");
            Fill(766);
            var worker = Colonist(-3, 0);
            var second = Supply("ComponentIndustrial", 50);
            var first = Supply("ComponentIndustrial", 47);
            probe.Check(first.def.stackLimit == 50 && store.StoredItemsCount == 768, "Full DSU, component limit 50");
            // Split the full stack in place; keep every removed component in the ledger.
            void SetAside(Thing item, int amount, int x) => GenSpawn.Spawn(item.SplitOff(amount), Cell(x, 0), Map);
            var job = JobMaker.MakeJob(JobDefOf.Wait);
            job.expiryInterval = 800;
            worker.jobs.StartJob(job, JobCondition.InterruptForced);
            probe.Check(Map.reservationManager.Reserve(worker, job, first), "Ordinary claim acquired");
            SetAside(second, 3, 2);
            bool Separate() => first.stackCount == 47 && second.stackCount == 47 && store.StoredItemsCount == 768;
            Observe(120);
            Mark("ordinary", Separate() && Map.reservationManager.ReservedBy(first, worker, job),
                "Ordinary reservation prevents merge for 120 ticks");
            Map.reservationManager.Release(first, worker, job);
            var physical = Map.physicalInteractionReservationManager;
            physical.Reserve(worker, job, first);
            Observe(120);
            Mark("physical", Separate() && !Map.reservationManager.IsReserved(first) && physical.IsReservedBy(worker, first),
                "Physical interaction alone prevents merge for 120 ticks");
            physical.Release(worker, job, first);
            second.SetForbidden(true, false);
            Observe(120);
            Mark("forbidden", Separate() && !physical.IsReserved(first), "Forbidden stack remains intact without claims");
            second.SetForbidden(false, false);
            switchingPower = true;
            var control = store.GetComp<CompFlickable>();
            control.DoFlick();
            Until(() => !store.Powered, 60, "DSU switched off");
            Observe(120);
            Mark("off", Separate() && !store.Powered, "No merge during 120 ticks with the DSU switched off");
            control.DoFlick();
            Until(Powered, 300, "DSU reconnected to live grid");
            switchingPower = false;
            var merge = (WorkGiver_Merge)DefDatabase<WorkGiverDef>.GetNamed("HaulMerge").Worker;
            probe.Check(merge.JobOnThing(worker, first) == null && merge.JobOnThing(worker, second) == null,
                "No internal pawn merge job");
            Until(() => !Separate(), 60, "scheduled partial merge");
            Observe(60);
            Mark("partial", new[] { first.stackCount, second.stackCount }.Order().SequenceEqual([44, 50]) &&
                store.StoredItemsCount == 768, "47 + 47 → 50 + 44 without freeing a slot");
            Index();
            SetAside(first.stackCount == 50 ? first : second, 44, 3);
            Until(() => store.StoredItemsCount == 767, 60, "scheduled whole merge");
            Observe(60);
            Mark("whole", Stored("ComponentIndustrial") == 50 && store.StoredItemsCount == 767 &&
                AtCell(Cell(2, 0), first.def.defName) + AtCell(Cell(3, 0), first.def.defName) == 47,
                "44 + 6 → 50, one slot freed, 47 components set aside");
        }
    }
}
