using ProjectRimFactory.Common;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    private sealed partial class Warehouse
    {
        private string last;
        private bool switchingPower;
        private readonly HashSet<(int Arm, string Def, int Count)> armLoads = [];
        private IntVec3 wall = IntVec3.Invalid;
        private Frame Frame => wall.IsValid ? wall.GetFirstThing<Frame>(Map) : null;
        private int FrameSteel() => Frame?.resourceContainer.TotalStackCountOfDef(ThingDefOf.Steel) ?? 0;
        private bool converted;
        private object Order => cooker == null ? null : ReadMember<object>(cooker, "CurrentBillReport");
        private int Pending => ReadMember<int>(store, "PendingIntakeCount");
        private int Stored(string def) => store.StoredItems.Where(t => t.def.defName == def).Sum(t => t.stackCount);
        private int AtCell(IntVec3 cell, string def) =>
            cell.GetThingList(Map).Where(t => t.def.defName == def).Sum(t => t.stackCount);

        private void Audit()
        {
            balance.Begin();
            var state = new List<string>();
            int full = 0;
            int physicalSlots = 0;
            void Count(Thing t, string location)
            {
                if (t == null || !balance.Tracks(t.def.defName)) return;
                if (t.Destroyed) throw new InvalidDataException($"Destroyed {t.ThingID} at {location}");
                balance.Count(t.thingIDNumber, t.def.defName, t.stackCount, location);
                if (t.def.defName == "Steel" && t.stackCount == t.def.stackLimit && location == "DSU")
                {
                    full++;
                    return;
                }
                state.Add($"{t.ThingID}={t.stackCount}@{location}" +
                    (Map.reservationManager.IsReserved(t) ? ":reserved" : "") +
                    (Map.physicalInteractionReservationManager.IsReserved(t) ? ":physical" : ""));
            }
            try
            {
                foreach (var item in Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
                {
                    if (!balance.Tracks(item.def.defName)) continue;
                    if (!item.Spawned || item.Map != Map) throw new InvalidDataException("Invalid map entry " + item);
                    bool inside = store.HoldsPos(item.Position);
                    if (inside) physicalSlots++;
                    Count(item, inside ? "DSU" : item.Position.ToString());
                }
                foreach (var p in Map.mapPawns.AllPawnsSpawned)
                {
                    Count(p.carryTracker?.CarriedThing, p.ThingID);
                    if (p.inventory != null) foreach (var item in p.inventory.innerContainer) Count(item, p.ThingID + ".inventory");
                    if (!people.Contains(p)) continue;
                    var job = p.CurJob;
                    state.Add($"{p.ThingID}:{job?.def.defName}/{job?.workGiverDef?.defName} driver={p.jobs.curDriver?.GetType().FullName} forced={job?.playerForced}" +
                        $" A={job?.targetA.Thing?.ThingID} B={job?.targetB.Cell} route={p.pather.Destination.Cell}");
                }
                foreach (var arm in arms)
                {
                    // Smart arms suppress the port animation. Observe the physical holder directly.
                    if (ReadMember<Thing>(arm, "ArmCargo") is not { } cargo) continue;
                    Count(cargo, arm.ThingID);
                    armLoads.Add((arm.thingIDNumber, cargo.def.defName, cargo.stackCount));
                }
                if (Frame is { } frame)
                    foreach (Thing item in frame.resourceContainer) Count(item, frame.ThingID);
                if (ReadMember<List<Thing>>(Map.GetComponent<PRFMapComponent>(), "unplacedCargo") is { } retry)
                    foreach (var item in retry) Count(item, "retry");
                if (cooker != null)
                {
                    if (Order is { } order)
                        foreach (var item in ReadMember<List<Thing>>(order, "Selected")) Count(item, "recipe");
                    foreach (var item in cooker.GetThingQueue()) Count(item, "product");
                    if (!converted && bill is { repeatCount: 0 })
                    {
                        balance.Change("RawRice", -10);
                        balance.Change("MealSimple", 1);
                        converted = true;
                        Note("Recipe completed: -10 rice +1 meal");
                    }
                }
                state.Add($"full={full} slots={physicalSlots} index={store.StoredItemsCount} pending={Pending} power={store.Powered}");
                string now = string.Join(" | ", state);
                if (now != last) Note(last = now);
                balance.Verify();
                if (!switchingPower && !Powered()) throw new InvalidDataException("Unexpected power loss.");
                if (Math.Max(physicalSlots, store.StoredItemsCount + Pending) > store.ModExtensionCrate.limit)
                    throw new InvalidDataException("DSU over capacity.");
            }
            catch (Exception e)
            {
                Note($"Audit failed: {e.Message} {string.Join(" | ", state)}");
                throw new InvalidDataException($"+{Age} {e.Message}", e);
            }
        }

        private void Index()
        {
            var physical = store.slotGroup.HeldThings.Where(t => t.def.category == ThingCategory.Item).ToHashSet();
            probe.Check(Pending == 0 && physical.Count == store.StoredItemsCount && physical.SetEquals(store.StoredItems),
                $"+{Age} DSU physical stacks={physical.Count}, index={store.StoredItemsCount}, pending={Pending}");
            foreach (var name in balance.Resources)
            {
                var def = ThingDef.Named(name);
                int n = physical.Where(t => t.def == def).Sum(t => t.stackCount);
                probe.Check(store.ItemIsLimit(def, false, n) && !store.ItemIsLimit(def, false, n + 1),
                    $"DSU counter {name} = {n}");
            }
        }
    }
}
