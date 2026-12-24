using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Wagons;

public sealed partial class Wagon
{
    internal bool DronesEnabled = true;
    private List<Pawn_Drone> launchedDrones = [];
    private int lostDrones, nextDroneSearch;
    internal int DroneCapacity => Level(Module.DroneBay);
    internal int DroneRadius => DroneCapacity == 0 ? 0 : 6 + DroneCapacity * 6;
    internal int DronesAway => launchedDrones.Count;
    internal int DronesDocked => Math.Max(0, DroneCapacity - DronesAway - lostDrones);
    internal int DronesLost => lostDrones;
    internal IReadOnlyList<Pawn_Drone> LaunchedDrones => launchedDrones;
    internal int ServiceRadius => DronesEnabled && DronesDocked + DronesAway > 0 ? Math.Max(Radius, DroneRadius) : Radius;

    internal static ResearchProjectDef DroneResearch(int level) => DefDatabase<ResearchProjectDef>.GetNamed(
        level <= 1 ? "PRF_BasicDrones" : level == 2 ? "PRF_ImprovedDrones" : "PRF_AdvancedDrones");

    private void ExposeDrones()
    {
        Scribe_Values.Look(ref DronesEnabled, "wagonDronesEnabled", true);
        Scribe_Values.Look(ref lostDrones, "wagonDronesLost");
        Scribe_Values.Look(ref nextDroneSearch, "nextWagonDroneSearch");
        Scribe_Collections.Look(ref launchedDrones, "launchedWagonDrones", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            launchedDrones ??= [];
            int missing = launchedDrones.RemoveAll(d => d == null || d.Destroyed);
            lostDrones = Math.Clamp(lostDrones + missing, 0, Math.Max(0, DroneCapacity - launchedDrones.Count));
        }
    }

    private sealed record Delivery(Thing Source, Thing Site, IntVec3 Dock, int Amount, float Score, float Fuel);

    internal void TickDrones(int now)
    {
        if (DroneCapacity == 0 || !DronesEnabled || !Ready || Destination.IsValid || DronesDocked == 0 ||
            now < nextDroneSearch || now < LastPark + Setup * 2 / 3) return;
        nextDroneSearch = now + 90;
        var cargo = Cargo.Where(item => item.Spawned && !item.IsBurning() && !item.IsForbidden(Faction) &&
            !Excluded.Contains(item.def) && !StockReservations.Busy(Map, item)).ToArray();
        if (cargo.Length == 0 || Tank.Fuel < .15f) return;

        var docks = GenAdj.CellsAdjacent8Way(this).Where(c => c.InBounds(Map) && c.Standable(Map) &&
            !c.Fogged(Map) && c.GetFirstPawn(Map) == null && !c.ContainsStaticFire(Map)).Distinct().ToArray();
        if (docks.Length == 0) return;
        var available = new List<Delivery>();
        foreach (var site in GenRadial.RadialDistinctThingsAround(Position, Map, DroneRadius, true))
        {
            if (!(site is Blueprint_Build && UsePlans || site is Frame && UseFrames) ||
                site.Faction != Faction || !site.Spawned || site.IsBurning() || site.IsForbidden(Faction) ||
                site is not IHaulEnroute target || GenConstruct.FirstBlockingThing(site, null) != null) continue;
            float distance = (site.Position - Position).LengthHorizontal;
            float fuel = .15f + 2f * distance / (Range * 3f);
            if (fuel > Tank.Fuel) continue;
            var dock = docks.OrderBy(c => c.DistanceToSquared(site.Position)).First();
            foreach (var item in cargo)
            {
                int count = Math.Min(item.stackCount, target.GetSpaceRemainingWithEnroute(item.def));
                if (count <= 0) continue;
                float score = Math.Min(count, 75) * (site is Frame ? 1.4f : 1f) / (2 + distance);
                available.Add(new(item, site, dock, count, score, fuel));
            }
        }

        // Use the map's region reachability before creating a pawn. The pawn
        // itself then confirms ordinary reservations and the live work target.
        foreach (var order in available.OrderByDescending(o => o.Score).Take(24))
        {
            if (!Map.reachability.CanReach(order.Dock, order.Site, PathEndMode.Touch, TraverseParms.For(TraverseMode.PassDoors))) continue;
            int slot = Current.Game.GetComponent<PRFGameComponent>().DroneLaunches.Reserve(now);
            if (slot > now) { nextDroneSearch = slot; return; }
            var drone = Pawn_Drone.CreateForWagon(this);
            launchedDrones.Add(drone);
            GenSpawn.Spawn(drone, order.Dock, Map);
            drone.Flight.LaunchTick = now;
            int quantity = Math.Min(order.Amount, drone.carryTracker.MaxStackSpaceEver(order.Source.def));
            if (quantity <= 0 || !drone.CanReserveAndReach(order.Source, PathEndMode.ClosestTouch, Danger.Some) ||
                !drone.CanReach(order.Site, PathEndMode.Touch, Danger.Some) ||
                !GenConstruct.CanConstruct(order.Site, drone, checkSkills: false, forced: false, jobForReservation: JobDefOf.HaulToContainer))
            {
                DockDrone(drone);
                continue;
            }
            var job = JobMaker.MakeJob(WagonDefs.RFE_WagonDroneDeliver, order.Source, order.Site);
            job.targetC = order.Site;
            job.count = quantity;
            job.haulMode = HaulMode.ToContainer;
            drone.jobs.StartJob(job, JobCondition.InterruptForced);
            if (drone.CurJob == job)
            {
                Tank.ConsumeFuel(order.Fuel);
                nextDroneSearch = now + 30;
                return;
            }
            if (drone.Spawned) DockDrone(drone);
        }
    }

    internal Job DroneReturnJob(Pawn_Drone drone)
    {
        if (!Spawned || drone.Map != Map || !launchedDrones.Contains(drone))
            return JobMaker.MakeJob(PRFDefOf.PRFDrone_SelfTerminate);
        if (drone.CanReach(this, PathEndMode.Touch, Danger.Deadly))
            return JobMaker.MakeJob(WagonDefs.RFE_WagonDroneReturn, this);
        // A locked door or changed terrain must not destroy the drone or let
        // the wagon leave without it. Recheck the real route after a delay.
        var wait = JobMaker.MakeJob(WagonDefs.RFE_WagonDroneWait);
        wait.expiryInterval = 60;
        wait.checkOverrideOnExpire = true;
        return wait;
    }

    internal void DockDrone(Pawn_Drone drone)
    {
        if (!Spawned || drone.Map != Map || !launchedDrones.Contains(drone) ||
            !this.OccupiedRect().ExpandedBy(1).Contains(drone.Position)) return;
        ReturnDroneCargo(drone, true);
        drone.Flight.Returned = true;
        launchedDrones.Remove(drone);
        drone.WagonStation = null;
        drone.Destroy();
        Fleet.Request();
    }

    // The delivery driver can be interrupted with an item in its carry
    // container. Return that exact Thing, preserving quantities and identity.
    private void ReturnDroneCargo(Pawn_Drone drone, bool docked)
    {
        if (!drone.Spawned || drone.Map == null) return;
        var map = drone.Map;
        var position = drone.Position;
        if (drone.carryTracker?.CarriedThing is { } carried)
        {
            var item = drone.carryTracker.innerContainer.Take(carried, carried.stackCount);
            if (docked && Spawned && map == Map)
            {
                var def = item.def;
                int before = Count(def);
                foreach (var other in Cargo.Where(t => t.CanStackWith(item) && t.stackCount < t.def.stackLimit &&
                    !StockReservations.Busy(map, t)).ToArray())
                {
                    if (item.Destroyed) break;
                    other.TryAbsorbStack(item, true);
                }
                if (!item.Destroyed && slotGroup.HeldThingsCount < Capacity)
                {
                    foreach (var cell in AllSlotCellsList())
                    {
                        if (cell.GetItemCount(map) >= cell.GetMaxItemsAllowedInCell(map) ||
                            map.reservationManager.IsReserved(cell)) continue;
                        GenSpawn.Spawn(item, cell, map);
                        break;
                    }
                }
                RecordRemote(def, Math.Max(0, Count(def) - before));
            }
            if (!item.Destroyed && !item.Spawned)
            {
                if (!PlaceThingUtility.TryPlaceNear(item, position, map,
                    cell => !Spawned || map != Map || !this.OccupiedRect().Contains(cell)))
                    map.GetComponent<PRFMapComponent>().KeepProduct(this, item, position);
            }
        }
        drone.inventory?.DropAllNearPawn(position);
    }

    internal void DroneLost(Pawn_Drone drone)
    {
        if (!launchedDrones.Remove(drone)) return;
        ReturnDroneCargo(drone, false);
        drone.WagonStation = null;
        lostDrones = Math.Min(DroneCapacity - launchedDrones.Count, lostDrones + 1);
        if (Spawned) Fleet.Request();
    }

    internal bool ReplaceLostDrone()
    {
        if (!Ready || lostDrones <= 0) return false;
        var module = Cargo.FirstOrDefault(t => t.def == PRFDefOf.PRF_DroneModule &&
            !t.IsBurning() && !t.IsForbidden(Faction) && !StockReservations.Busy(Map, t));
        if (module == null) return false;
        module.SplitOff(1).Destroy();
        lostDrones--;
        return true;
    }

    internal void ReleaseDronesForRemoval()
    {
        // Ordinary travel waits for docking. An externally removed/destroyed
        // wagon cannot be the destination of a return job; salvage any live
        // drone as its existing module in the original map.
        foreach (var drone in launchedDrones.ToArray())
        {
            if (drone is { Spawned: true })
            {
                var position = drone.Position;
                var map = drone.Map;
                drone.Destroy();
                var module = ThingMaker.MakeThing(PRFDefOf.PRF_DroneModule);
                if (!PlaceThingUtility.TryPlaceNear(module, position, map))
                    map.GetComponent<PRFMapComponent>().KeepProduct(this, module, position);
            }
            else
            {
                launchedDrones.Remove(drone);
                lostDrones = Math.Min(DroneCapacity - launchedDrones.Count, lostDrones + 1);
            }
        }
    }
}
