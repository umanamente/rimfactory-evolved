using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace ProjectRimFactory.Common;

// Scoped to one synchronous ingredient search. A smart port exposes a source
// to this machine only, never to the map-wide item or storage lists.
internal sealed class MachineStock(Building machine)
{
    private readonly record struct Source(Port Port, Building_MassStorageUnit Store);
    private readonly Dictionary<IntVec3, Port> ports = machine.Map.GetComponent<PRFMapComponent>().GetAdvancedIOLocations;
    private List<Source> sources;
    private Dictionary<Thing, Source> remote;

    internal void Visit(IntVec3 cell)
    {
        if (ports.Count == 0 || !ports.TryGetValue(cell, out var port) ||
            port.BoundStorageUnit is not Building_MassStorageUnit store || !port.CanSupply(machine, store)) return;
        sources ??= [];
        foreach (var source in sources)
            if (source.Store == store) return;
        sources.Add(new(port, store));
    }

    // Visit cells while enumerating local stock. Preserve the existing order
    // and consult the linked stores only if the consumer still needs items.
    internal IEnumerable<Thing> WithPorts(IEnumerable<Thing> local, ThingFilter filter = null,
        ThingDef only = null, List<Bill> bills = null)
    {
        foreach (var item in local) yield return item;
        if (sources == null) yield break;
        bool Relevant(ThingDef def)
        {
            if (filter != null) return filter.Allows(def);
            foreach (var bill in bills)
            {
                if (bill.suspended) continue;
                foreach (var ingredient in bill.recipe.ingredients)
                    if (ingredient.filter.Allows(def)) return true;
            }
            return false;
        }

        foreach (var source in sources)
        {
            var index = source.Store.OutputIndex();
            IEnumerable<Thing> candidates = only != null ? index.OfDef(only) :
                filter != null || bills != null ? index.Matching(Relevant) : index.Ordered;
            foreach (var item in candidates)
            {
                if (item is not { Spawned: true, stackCount: > 0 } || item.Map != machine.Map ||
                    (item.Position != source.Store.Position && !source.Store.HoldsPos(item.Position)) ||
                    (filter != null && !filter.Allows(item))) continue;
                (remote ??= [])[item] = source;
                yield return item;
            }
        }
    }

    internal bool CanTake(Thing item)
    {
        if (StockReservations.Busy(machine.Map, item)) return false;
        if (remote == null || !remote.TryGetValue(item, out var source)) return true;
        return source.Port.CanSupply(machine, source.Store) && item.Spawned && item.Map == machine.Map &&
            source.Store.HoldsPos(item.Position) && source.Store.StoredItems.Contains(item);
    }

    internal Port PortFor(Thing item) => remote?.GetValueOrDefault(item).Port;

    // Call only after validating the entire selection, including repeated
    // references to the same stack in a recipe.
    internal Thing Take(Thing item, int count, bool animate = true)
    {
        // Belts hand stacks to arms with the arm's own motion.
        if (animate && count >= item.stackCount && machine is not Building_ItemPuller &&
            item.ParentHolder is Building_BeltConveyor belt) belt.Transit?.IntoMachine(item, machine);
        var part = item.SplitOff(count);
        if (animate) PortFor(item)?.ShowMachinePickup(part, machine);
        return part;
    }
}
