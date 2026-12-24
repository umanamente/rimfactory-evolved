using System.Collections.Generic;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

/// <summary>
/// The items that already lie where an arm delivers. The output is read once per search, because a search can
/// ask about many stacks. The owner calls Forget before each search.
/// </summary>
internal sealed class DeliveredStock
{
    private readonly Dictionary<ThingDef, int> counts = [];
    private readonly Dictionary<ThingDef, bool> rooms = [];
    private ILinkableStorageParent store;
    private Building_BeltConveyor belt;
    private SlotGroup group;
    private bool read;

    internal void Forget() => read = false;

    internal int Count(Building_ItemPuller arm, ThingDef item)
    {
        if (!read) Read(arm);
        return store is Building_MassStorageUnit unit ? unit.CountOf(item) : counts.GetValueOrDefault(item);
    }

    /// <summary>
    /// Whether the output has a place for the item now. Without it the arm would hold rice in the air
    /// in front of a hopper full of corn and could not bring more corn.
    /// </summary>
    internal bool HasRoom(Building_ItemPuller arm, Thing item)
    {
        if (!read) Read(arm);
        if (belt != null) return belt.CanAcceptNow(item);
        if (store == null && group == null) return PlaceThingUtility.CanPlaceAt(arm.OutputCell(), arm.Map, item);
        // One answer for each kind, because the storage can have hundreds of cells.
        if (!rooms.TryGetValue(item.def, out bool room))
            rooms[item.def] = room = group == null ? store.CanReceiveThing(item) :
                (!arm.ObeysStorageFilters || group.parent.Accepts(item)) &&
                PlaceThingUtility.CanPlaceThingInSlotGroup(item, group, arm.Map);
        return room;
    }

    /// <summary>The allowed kind of item that runs out first. Null while the output holds none.</summary>
    internal int Lowest(Building_ItemPuller arm, ThingFilter filter, out ThingDef item, out bool several)
    {
        if (!read) Read(arm);
        item = null;
        int lowest = 0, kinds = 0;
        if (store is Building_MassStorageUnit unit)
            foreach (var thing in unit.StoredItems)
                if (thing != null) counts[thing.def] = unit.CountOf(thing.def);
        foreach (var (kind, count) in counts)
        {
            if (count <= 0 || !filter.Allows(kind)) continue;
            kinds++;
            if (item != null && count >= lowest) continue;
            item = kind;
            lowest = count;
        }
        several = kinds > 1;
        return lowest;
    }

    // The same order as in PRFTryPlaceThing: a belt, then storage, then the floor.
    private void Read(Building_ItemPuller arm)
    {
        read = true;
        counts.Clear();
        rooms.Clear();
        store = null;
        belt = null;
        group = null;
        var map = arm.Map;
        var cell = arm.OutputCell();
        if (!cell.InBounds(map)) return;
        var things = cell.GetThingList(map);
        foreach (var thing in things)
            if (thing is Building_BeltConveyor next && next.CanReceiveFromLevel(ConveyorLevel.Ground))
            {
                belt = next;
                if (next.Carrying() is { } cargo) Add(cargo);
                return;
            }

        var slots = cell.GetSlotGroup(map);
        // An input port empties its cell at once. What counts is the storage behind it.
        store = slots?.parent is Building_StorageUnitIOBase { IOMode: StorageIOMode.Input } port
            ? port.ReachableStorage : slots?.parent as Building_MassStorageUnit;
        if (slots != null && (store == slots.parent || arm.OutputToEntireStockpile && store == null)) group = slots;
        if (store is Building_MassStorageUnit) return;
        if (store != null || group != null)
        {
            foreach (var thing in store?.StoredItems ?? group.HeldThings) Add(thing);
            return;
        }
        foreach (var thing in things)
            if (thing.def.category == ThingCategory.Item) Add(thing);
    }

    private void Add(Thing thing) => counts[thing.def] = counts.GetValueOrDefault(thing.def) + thing.stackCount;
}
