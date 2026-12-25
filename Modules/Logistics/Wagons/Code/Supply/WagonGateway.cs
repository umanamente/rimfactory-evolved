using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Wagons;

internal enum LinkDirection { Receive, Send, Both }

public sealed partial class Wagon
{
    internal bool ClearRoad;
    internal bool CanClear => ClearRoad && Level(Module.Clearing) > 0;
    internal bool SendEnabled;
    internal bool PreferSend;
    internal int InputSlots = 1;
    internal ThingFilter SendFilter = new();
    internal bool HasGateway => Network && Level(Module.Gateway) > 0;
    internal bool CanSend => HasGateway && SendEnabled && Wireless;
    private Dictionary<ThingDef, int> remoteStock = [];
    private List<ThingDef> remoteKeys;
    private List<int> remoteValues;

    private void ExposeGateway()
    {
        Scribe_Values.Look(ref SendEnabled, "sendEnabled");
        Scribe_Values.Look(ref PreferSend, "preferSend");
        Scribe_Values.Look(ref InputSlots, "inputSlots", 1);
        Scribe_Deep.Look(ref SendFilter, "sendFilter");
        Scribe_Collections.Look(ref remoteStock, "receivedNetworkStock", LookMode.Def, LookMode.Value, ref remoteKeys, ref remoteValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            SendFilter ??= new ThingFilter();
            remoteStock ??= [];
            InputSlots = Math.Clamp(InputSlots, 1, Capacity);
        }
    }

    // Treat existing cargo conservatively when a gateway is first fitted.
    // Later arrivals directly from a network have a protected provenance count.
    private void ProtectExistingCargo()
    {
        if (!Spawned) return;
        remoteStock = Cargo.GroupBy(t => t.def).ToDictionary(g => g.Key, g => g.Sum(t => t.stackCount));
        foreach (var link in Links) link.Direction = LinkDirection.Both;
    }
    internal void ReleaseNetworkSurplus()
    {
        remoteStock.Clear();
        Changed();
    }

    private void ReconcileRemoteStock()
    {
        foreach (var def in remoteStock.Keys.ToArray())
        {
            int count = Math.Min(remoteStock[def], Count(def));
            if (count > 0) remoteStock[def] = count;
            else remoteStock.Remove(def);
        }
    }

    private void RecordRemote(ThingDef def, int amount)
    {
        if (amount > 0) remoteStock[def] = Math.Min(Count(def), remoteStock.GetValueOrDefault(def) + amount);
    }

    internal int ProtectedQuantity(ThingDef def) => Math.Max(Math.Min(remoteStock.GetValueOrDefault(def), Count(def)),
        Math.Max(Targets.GetValueOrDefault(def), Pins.Find(p => p.Material == def)?.Minimum ?? 0));

    internal int OutputQuantity(ThingDef def) => SendFilter.Allows(def) ? Math.Max(0, Count(def) - ProtectedQuantity(def)) : 0;

    internal int QueuedStacks => Cargo.Select(t => t.def).Distinct().Sum(d =>
        (OutputQuantity(d) + d.stackLimit - 1) / Math.Max(1, d.stackLimit));

    internal int QueuedUnits => Cargo.Select(t => t.def).Distinct().Sum(OutputQuantity);

    private bool CanAcceptForSend(Thing item)
    {
        if (!CanSend || !SendFilter.Allows(item) ||
            !Links.Any(l => l.Enabled && l.Sends && l.Store != null && !l.Store.Destroyed &&
                (!l.LimitSend || l.SendFilter.Allows(item)) && l.Depot.GetSettings.AllowedToAccept(item))) return false;
        // Do not haul a stack out of the same network and immediately send
        // it back. This also covers linked output ports and shared warehouses.
        if (item.Spawned && item.Map == Map)
        {
            var parent = item.GetSlotGroup()?.parent;
            if (parent is Building_MassStorageUnit source && Links.Any(l => l.Store == source)) return false;
            if (parent is Building_StorageUnitIOBase port && Links.Any(l => l.Depot == port.BoundStorageUnit)) return false;
            if (item.Position.GetEdifice(Map) is Building_MassStorageUnit edifice && Links.Any(l => l.Store == edifice)) return false;
        }
        return true;
    }

    private int GatewayNeed(ThingDef def, int incomingSlots)
    {
        int limit = Math.Max(1, def.stackLimit);
        int queued = OutputQuantity(def);
        int remainder = queued % limit == 0 ? 0 : limit - queued % limit;
        int free = Math.Max(0, Math.Clamp(InputSlots, 1, Capacity) - QueuedStacks - incomingSlots);
        return Math.Max(0, ProtectedQuantity(def) - Count(def)) + remainder + free * limit;
    }

    private bool TrySend(int now)
    {
        if (!CanSend) return false;
        foreach (var item in Cargo.ToArray())
        {
            if (!item.Spawned || item.Map != Map || item.IsForbidden(Faction) || item.IsBurning() ||
                StockReservations.Busy(Map, item) || !SendFilter.Allows(item)) continue;
            int quantity = Math.Min(30, Math.Min(item.stackCount, OutputQuantity(item.def)));
            if (quantity <= 0) continue;
            foreach (var link in Links)
            {
                if (!link.Sends || !Valid(link) || link.LimitSend && !link.SendFilter.Allows(item) ||
                    !link.Depot.CanReceiveThing(item) || StockReservations.Busy(Map, item)) continue;
                var source = item.Position;
                var part = item.SplitOff(quantity);
                if (part == item && part.Spawned) part.DeSpawn();
                // HandleNewItem is the same intake used by the storage port.
                // The capacity/filters and reservations were checked on this
                // map tick. Never discard an unaccepted remainder.
                link.Depot.HandleNewItem(part);
                if (part.Destroyed || part.Spawned && link.Depot.StoredItems.Contains(part))
                {
                    Spend(WagonPower.Delivery);
                    NextTransfer = now + Interval;
                    ReconcileRemoteStock();
                    return true;
                }
                int returned = part.stackCount;
                if (!part.Spawned)
                {
                    if (item != part && item.Spawned) item.TryAbsorbStack(part, true);
                    if (!part.Destroyed && !part.Spawned) GenSpawn.Spawn(part, source, Map);
                }
                if (returned < quantity)
                {
                    Spend(WagonPower.Delivery);
                    NextTransfer = now + Interval;
                    ReconcileRemoteStock();
                    return true;
                }
            }
        }
        return false;
    }
}
