using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Wagons;

public sealed class StockPin : IExposable
{
    public ThingDef Material;
    public int Minimum, Maximum;
    internal bool Refilling;
    internal Pin Snapshot(int stock)
    {
        Refilling = stock < Maximum && (Refilling || stock < Minimum || Minimum == 0);
        return new Pin(Material.shortHash, Minimum, Maximum, Material.stackLimit, Refilling);
    }
    public void ExposeData()
    {
        Scribe_Defs.Look(ref Material, "material");
        Scribe_Values.Look(ref Minimum, "minimum");
        Scribe_Values.Look(ref Maximum, "maximum");
        Scribe_Values.Look(ref Refilling, "refilling");
    }
}

public sealed class SupplyLink : IExposable
{
    // A digital storage unit or an archive. Older saves have the same reference.
    public Building Store;
    internal ILinkableStorageParent Depot => Store as ILinkableStorageParent;
    // An archive takes nothing back. It is always a source, whatever the direction says.
    internal bool SupplyOnly => Store is Building_ColdStorage;
    public bool Enabled = true;
    // With a power link, the wagon may charge from the grid of this storage.
    internal bool Power = true;
    public int Reserve;
    internal LinkDirection Direction;
    internal bool LimitSend;
    internal ThingFilter SendFilter = new();
    internal bool Receives => SupplyOnly || Direction is LinkDirection.Receive or LinkDirection.Both;
    internal bool Sends => !SupplyOnly && Direction is LinkDirection.Send or LinkDirection.Both;
    public void ExposeData()
    {
        Scribe_References.Look(ref Store, "store");
        Scribe_Values.Look(ref Enabled, "enabled", true);
        Scribe_Values.Look(ref Power, "power", true);
        Scribe_Values.Look(ref Reserve, "reserve");
        Scribe_Values.Look(ref Direction, "direction", LinkDirection.Receive);
        Scribe_Values.Look(ref LimitSend, "limitSend");
        Scribe_Deep.Look(ref SendFilter, "sendFilter");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) SendFilter ??= new ThingFilter();
    }
}

public sealed partial class Wagon : Building_Storage, IHideItem, IStorageGroupMember, IRenameable
{
    internal int Model => def == WagonDefs.RFE_WagonPlatform ? 1 : def == WagonDefs.RFE_WagonCourier ? 2 : 3;
    internal bool Network => Model != 1;
    internal bool Enabled = true, Auto = true, Drive, Wireless = true, UsePlans = true, UseFrames = true, Advanced;
    internal int Radius = 12, Policy;
    internal List<SupplyLink> Links = [];
    internal List<StockPin> Pins = [];
    internal List<ThingDef> Excluded = [];
    internal List<Module> Installed = [], Queue = [];
    internal Dictionary<ThingDef, int> Targets = [];
    private List<ThingDef> keys;
    private List<int> values;
    internal int LastPark, NextTransfer;
    internal bool Servicing;
    internal IntVec3 Destination = IntVec3.Invalid;
    internal string Status = "";
    internal int Level(Module m) => Installed.Count(x => x == m);
    internal Chassis Profile => new(Model, Level(Module.Steering), Level(Module.Tyres));
    internal int Capacity => Gain.Slots(Level(Module.Hold), Network);
    internal int LinkLimit => Gain.Links(Level(Module.Controller));
    internal int Interval => Gain.Interval(Level(Module.Receiver));
    internal int Setup => Gain.Setup(Level(Module.Jacks));
    internal int Range => Gain.Range(Level(Module.Tank));
    internal float Speed => Gain.Speed(Level(Module.Engine));
    internal CompRefuelable Tank => GetComp<CompRefuelable>();
    internal bool Ready => Spawned && Faction == Faction.OfPlayer && !this.IsBurning();
    internal WagonFleet Fleet => Map.GetComponent<WagonFleet>();
    public bool HideItems => true;
    internal IEnumerable<Thing> Cargo => slotGroup.HeldThings;
    private readonly List<Thing> display = new(8);
    internal IReadOnlyList<Thing> DisplayCargo(IEnumerable<Thing> contents)
    {
        display.Clear();
        display.AddRange(contents);
        return display;
    }
    internal int Count(ThingDef type) => Cargo.Where(t => t.def == type).Sum(t => t.stackCount);
    internal bool UpgradeResearched(Module m, int nextLevel) => WagonDefs.RFE_WagonUpgrades.IsFinished &&
        (m != Module.DroneBay || DroneResearch(nextLevel).IsFinished);
    internal bool CanInstall(Module m) => Level(m) < Price.Limit(m, Network) && UpgradeResearched(m, Level(m) + 1);
    internal void Install(Module m)
    {
        Installed.Add(m); Servicing = false;
        if (m == Module.Gateway) ProtectExistingCargo();
        if (Queue.Count > 0 && Queue[0] == m) Queue.RemoveAt(0);
        Changed();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref Enabled, "supply", true);
        Scribe_Values.Look(ref Auto, "autoMaterials", true);
        Scribe_Values.Look(ref Drive, "autoDrive");
        Scribe_Values.Look(ref Wireless, "remote", true);
        Scribe_Values.Look(ref UsePlans, "plans", true);
        Scribe_Values.Look(ref UseFrames, "frames", true);
        Scribe_Values.Look(ref Advanced, "advanced");
        Scribe_Values.Look(ref Radius, "radius", 12);
        Scribe_Values.Look(ref Policy, "policy");
        Scribe_Values.Look(ref Destination, "destination", IntVec3.Invalid);
        Scribe_Values.Look(ref LastPark, "lastPark");
        Scribe_Values.Look(ref NextTransfer, "nextTransfer");
        Scribe_Values.Look(ref Servicing, "service");
        Scribe_Values.Look(ref Charge, "charge");
        Scribe_Collections.Look(ref Links, "sources", LookMode.Deep);
        Scribe_Collections.Look(ref Pins, "pins", LookMode.Deep);
        Scribe_Collections.Look(ref Excluded, "excluded", LookMode.Def);
        Scribe_Collections.Look(ref Installed, "installed", LookMode.Value);
        Scribe_Collections.Look(ref Queue, "queue", LookMode.Value);
        Scribe_Collections.Look(ref Targets, "wagonStock", LookMode.Def, LookMode.Value, ref keys, ref values);
        Scribe_Values.Look(ref Number, "wagonNumber");
        ExposeGateway();
        ExposeDrones();
        Scribe_Values.Look(ref ClearRoad, "clearRoad");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            Pins.RemoveAll(p => p.Material == null); Links.RemoveAll(l => l.Depot == null);
            Excluded.RemoveAll(t => t == null);
            if (!Network) Drive = false;
        }
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        Fleet.Parked.Add(this);
        Fleet.Register(this);
        Fleet.EnsureStorageHooks();
        foreach (var cell in this.OccupiedRect()) map.GetComponent<PRFMapComponent>().RegisterIHideItemPos(cell, this);
        if (!respawningAfterLoad) { LastPark = Find.TickManager.TicksGame; Fleet.Request(); }
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        if (DronesAway > 0) ReleaseDronesForRemoval();
        Fleet.Forget(this);
        foreach (var cell in this.OccupiedRect()) Map.GetComponent<PRFMapComponent>().DeRegisterIHideItemPos(cell, this);
        base.DeSpawn(mode);
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (Spawned && Servicing) CancelService();
        base.Destroy(mode);
    }
    internal void CancelService()
    {
        StopService();
        Queue.Clear();
        Status = "";
        Changed();
    }

    // The first module in the queue may already be a building site next to the wagon.
    internal void Dequeue(int index)
    {
        if (index == 0 && Servicing) StopService();
        Queue.RemoveAt(index);
        if (Queue.Count == 0) Status = "";
        Changed();
    }

    private void StopService()
    {
        foreach (var f in Map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame).OfType<WagonFrame>().Where(f => f.Target == this).ToArray())
            f.Destroy(DestroyMode.Cancel);
        foreach (var bp in Map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint).OfType<WagonBlueprint>().Where(b => b.Target == this).ToArray())
            bp.Destroy(DestroyMode.Cancel);
        Servicing = false;
    }

    internal void Changed()
    {
        if (!Spawned) return;
        Fleet.Request();
        Apply(Enabled ? Targets : []);
    }

    internal void Apply(Dictionary<ThingDef, int> targets)
    {
        Targets = targets;
        // Retain already delivered stacks. The receiving cap is enforced separately
        // so a full stack does not immediately turn into a haul-away job.
        var wanted = targets.Keys.Concat(Pins.Select(p => p.Material)).ToHashSet();
        if (!Enabled) wanted = Cargo.Select(t => t.def).ToHashSet();
        if (CanSend) wanted.UnionWith(SendFilter.AllowedThingDefs);
        foreach (var d in settings.filter.AllowedThingDefs.ToArray())
            if (!wanted.Contains(d)) settings.filter.SetAllow(d, false);
        foreach (var d in wanted)
            if (!settings.filter.Allows(d)) settings.filter.SetAllow(d, true);
    }

    internal int Missing(ThingDef type)
    {
        if (!Enabled || !Targets.TryGetValue(type, out int target)) return 0;
        return Math.Max(0, target - Count(type));
    }
    internal int Accept(Thing from, IntVec3 destination, Pawn carrier)
    {
        if (!Ready || Destination.IsValid || !settings.AllowedToAccept(from)) return 0;
        int needed = Network && Wireless ? 0 : Missing(from.def);
        bool gateway = CanAcceptForSend(from);
        if (needed <= 0 && !gateway) return 0;
        int space = 0, stacks = 0;
        foreach (var item in Cargo)
        {
            if (item == from) return 0;
            stacks++;
            if (item.CanStackWith(from)) space += Math.Max(0, item.def.stackLimit - item.stackCount);
        }
        // Vanilla reserves the destination cell of a haul job, not a slot in this bed.
        // Account for a second hauler approaching another cell of the same wagon.
        var area = this.OccupiedRect();
        int promised = 0, incomingSlots = 0;
        foreach (var claim in Map.reservationManager.ReservationsReadOnly)
        {
            if (claim.Target.HasThing || claim.Claimant == carrier || !area.Contains(claim.Target.Cell)) continue;
            var job = claim.Job;
            if (job?.def != JobDefOf.HaulToCell || job.targetB.Cell != claim.Target.Cell) continue;
            if (job.targetA.Thing?.def == from.def) promised += job.count;
            else if (gateway && job.targetA.Thing is { } incoming && CanAcceptForSend(incoming)) incomingSlots++;
            stacks++;
        }
        if (gateway) needed = Math.Max(needed, GatewayNeed(from.def, incomingSlots));
        needed -= promised;
        if (needed <= 0) return 0;
        if (stacks >= Capacity && !destination.GetThingList(Map).Any(t => t.def == from.def && t.CanStackWith(from) && t.stackCount < t.def.stackLimit))
            return 0;
        return Math.Min(needed, space + Math.Max(0, Capacity - stacks) * from.def.stackLimit);
    }
    // An archive serves wagons although colonists cannot use it through an advanced port.
    internal static bool Supplies(Building store) => store is ILinkableStorageParent { CanUseIOPort: true } unit &&
        (unit.AdvancedIOAllowed || store is Building_ColdStorage);
    internal bool Valid(SupplyLink link) => link.Enabled && Reachable(link);
    internal bool Reachable(SupplyLink link) => Supplies(link.Store) &&
        link.Depot is { Powered: true, CanReceiveIO: true } && link.Store is { Spawned: true } store
        && store.Map == MapHeld && store.Faction == Faction && !store.IsBurning();
    internal IEnumerable<Thing> SourceItems(SupplyLink link, ThingDef material = null)
    {
        if (!link.Receives || !Valid(link)) yield break;
        if (link.Store is Building_ColdStorage archive)
        {
            var index = archive.OutputIndex();
            foreach (var item in material == null ? index.Ordered : index.OfDef(material))
                if (item.ParentHolder == archive && item.stackCount > 0 && !StockReservations.Busy(archive.Map, item)) yield return item;
            yield break;
        }
        var store = (Building_MassStorageUnit)link.Store;
        foreach (var item in store.StoredItems)
            if ((material == null || item.def == material) && item.Spawned && item.Map == store.Map && item.stackCount > 0 && (store.Position == item.Position || store.HoldsPos(item.Position))
                && !StockReservations.Busy(store.Map, item) && !item.IsBurning()) yield return item;
    }

    internal void Receive(int now)
    {
        if ((!Enabled && !CanSend) || !Network || !Wireless || !Ready || Destination.IsValid || now < NextTransfer || now < LastPark + Setup * 2 / 3 || Energy < .25f) return;
        ReconcileRemoteStock();
        NextTransfer = now + 30;
        if (PreferSend && TrySend(now)) { PreferSend = false; return; }
        if (Enabled && TryReceive(now)) { PreferSend = true; return; }
        if (!PreferSend && TrySend(now)) PreferSend = false;
    }

    private bool TryReceive(int now)
    {
        foreach (var entry in Targets)
        {
            int need = Missing(entry.Key);
            if (need <= 0) continue;
            foreach (var link in Links)
            {
                if (!link.Receives || !Valid(link)) continue;
                int available = -link.Reserve;
                Thing from = null;
                foreach (var t in SourceItems(link, entry.Key))
                {
                    from ??= t;
                    available += t.stackCount;
                    if (available >= 30) break;
                }
                if (from == null || available <= 0) continue;
                var merge = Cargo.FirstOrDefault(c => c.CanStackWith(from) && c.stackCount < c.def.stackLimit && !StockReservations.Busy(Map, c));
                var cell = IntVec3.Invalid;
                if (merge == null)
                {
                    if (slotGroup.HeldThingsCount >= Capacity) continue;
                    foreach (var c in AllSlotCellsList())
                        if (c.GetItemCount(Map) < c.GetMaxItemsAllowedInCell(Map) && !Map.reservationManager.IsReserved(c)) { cell = c; break; }
                    if (!cell.IsValid) continue;
                }
                int qty = Math.Min(Math.Min(30, available), Math.Min(need, from.stackCount));
                if (merge != null) qty = Math.Min(qty, merge.def.stackLimit - merge.stackCount);
                if (qty <= 0 || StockReservations.Busy(Map, from)) continue;
                int previous = Count(entry.Key);
                var part = from.SplitOff(qty);
                if (part == from) { link.Depot.HandleMoveItem(part); if (part.Spawned) part.DeSpawn(); }
                if (merge == null) GenSpawn.Spawn(part, cell, Map);
                else if (!merge.TryAbsorbStack(part, true))
                {
                    if (!part.Destroyed) GenPlace.TryPlaceThing(part, link.Store.Position, Map, ThingPlaceMode.Near);
                    continue;
                }
                Spend(.25f);
                RecordRemote(entry.Key, Math.Max(0, Count(entry.Key) - previous));
                NextTransfer = now + Interval;
                return true;
            }
        }
        return false;
    }

    public override string GetInspectString()
    {
        string info = base.GetInspectString() + "\n" + "RFE_WagonLoad".Translate(slotGroup.HeldThingsCount, Capacity);
        if (Network) info += "  ·  " + (Drive ? "RFE_WagonDrive" : "RFE_WagonManual").Translate();
        if (Network) info += "\n" + BatteryLine(Charging);
        if (DroneCapacity > 0) info += "\n" + "RFE_WagonDroneCounts".Translate(DronesDocked, DronesAway, DronesLost);
        if (!string.IsNullOrEmpty(Status)) info += "\n" + (Network && Status == "RFE_WagonFuel" ? "RFE_WagonEnergy" : Status).Translate();
        if (Spawned && Find.Selector.SingleSelectedThing == this) info += "\n" + WagonReach.Legend(Profile);
        return info;
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        // Generic clipboard and group commands would bypass the individual demand plan.
        foreach (var g in base.GetGizmos())
        {
            if (g is Command c && (c.defaultLabel == "CommandCopyZoneSettingsLabel".Translate()
                || c.defaultLabel == "CommandPasteZoneSettingsLabel".Translate()
                || c.defaultLabel == "LinkStorageSettings".Translate())) continue;
            yield return g;
        }
        foreach (var g in WagonCommands.Commands(this)) yield return g;
    }
    protected override void DrawAt(Vector3 loc, bool flip = false) => WagonArt.Parked(this, loc);
    public override void DrawExtraSelectionOverlays()
    {
        base.DrawExtraSelectionOverlays();
        Fleet.Overlay(this);
        if (DroneCapacity > 0 && DronesEnabled) GenDraw.DrawRadiusRing(Position, DroneRadius);
    }
}

[HarmonyPatch(typeof(StoreUtility), nameof(StoreUtility.IsGoodStoreCell))]
internal static class WagonStorageLimit
{
    static void Postfix(IntVec3 c, Map map, Thing t, Pawn carrier, ref bool __result)
    {
        if (__result && c.GetEdifice(map) is Wagon w && w.Accept(t, c, carrier) <= 0) __result = false;
    }
}

[HarmonyPatch(typeof(HaulAIUtility), nameof(HaulAIUtility.HaulToCellStorageJob))]
internal static class WagonHaulLimit
{
    static void Postfix(Pawn p, Thing t, IntVec3 storeCell, Job __result)
    {
        if (__result != null && storeCell.GetEdifice(p.Map) is Wagon w)
            __result.count = Math.Min(__result.count, w.Accept(t, storeCell, p));
    }
}
