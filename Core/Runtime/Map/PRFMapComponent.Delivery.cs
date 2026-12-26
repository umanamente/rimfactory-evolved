using System;
using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using Verse;

namespace ProjectRimFactory.Common
{
    public partial class PRFMapComponent
    {
        private const int BeltRetryTicks = 10;

        // Machines with a product in the retry queue. Filled again after loading.
        private readonly Dictionary<int, Building> waitingMachines = [];

        /// <summary>
        /// Hands a product to the belt in the output cell, or puts it on the floor in or near the cell.
        /// A machine without a buffer uses this. While its belt has no room, the product waits here.
        /// </summary>
        internal void Deliver(Building source, Thing item, IntVec3 cell, Predicate<IntVec3> valid = null,
            Action<Thing, int> placed = null)
        {
            // Fill the waiting stack first. A belt then carries fewer, larger stacks.
            if (pendingBySource.ContainsKey(source.thingIDNumber))
                foreach (var waiting in unplacedCargo)
                    if (deliverySources.TryGetValue(waiting.thingIDNumber, out int id) && id == source.thingIDNumber
                        && !StockReservations.Busy(map, waiting) && waiting.TryAbsorbStack(item, true)) return;

            if (BeltAt(cell) is { } belt ? belt.AcceptsThing(item, source as IPRF_Building)
                : PlaceThingUtility.TryPlaceNear(item, cell, map, valid, placed)) return;
            KeepProduct(source, item, cell);
        }

        /// <summary>
        /// True while a full stack, or three kinds of products, wait for room at the output.
        /// </summary>
        internal bool OutputBlocked(Building source)
        {
            if (!pendingBySource.ContainsKey(source.thingIDNumber)) return false;
            int waiting = 0;
            foreach (var item in unplacedCargo)
                if (deliverySources.TryGetValue(item.thingIDNumber, out int id) && id == source.thingIDNumber
                    && (item.stackCount >= item.def.stackLimit || ++waiting >= 3)) return true;
            return false;
        }

        // A belt holds its load off the map, so the floor below it can look empty.
        private IBeltConveyorLinkable BeltAt(IntVec3 cell)
        {
            if (!cell.InBounds(map)) return null;
            foreach (var thing in cell.GetThingList(map))
                if (thing is IBeltConveyorLinkable belt && belt.CanReceiveFromLevel(ConveyorLevel.Ground)) return belt;
            return null;
        }

        // Only a machine that stands on this map waits for its belt. The product
        // of a removed machine goes to the floor.
        private IBeltConveyorLinkable WaitsFor(Thing item)
        {
            if (deliverySources?.TryGetValue(item.thingIDNumber, out int id) != true) return null;
            if (!waitingMachines.TryGetValue(id, out var source))
            {
                source = map.listerBuildings.allBuildingsColonist.Find(b => b.thingIDNumber == id);
                if (source != null) waitingMachines[id] = source;
            }
            if (source is not { Spawned: true } || source.Map != map
                || source.GetComp<CompOutputAdjustable>() is not { OutputCells.Count: > 0 } output) return null;
            // The player may have chosen another cell in the meantime.
            item.Position = output.CurrentCell;
            return BeltAt(item.Position);
        }

        private bool WaitingForBelt()
        {
            foreach (var item in unplacedCargo)
                if (WaitsFor(item) != null) return true;
            return false;
        }

        // Null when the product does not wait for a belt.
        private bool? RetryBelt(Thing item) => WaitsFor(item) is { } belt
            ? belt.AcceptsThing(item, waitingMachines[deliverySources[item.thingIDNumber]] as IPRF_Building)
            : null;
    }
}
