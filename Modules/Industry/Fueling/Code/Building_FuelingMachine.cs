using RimWorld;
using System;
using System.Linq;
using System.Collections.Generic;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry
{
    public class Building_FuelingMachine : Building
    {
        private IntVec3 FuelableCell => Rotation.FacingCell + Position;
        private Thing flowTarget;
        private int flowTick;

        private void StartFlow(Thing target)
        {
            flowTarget = target;
            flowTick = Find.TickManager.TicksGame;
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            flowTarget = null;
        }

        public override void DynamicDrawPhaseAt(DrawPhase phase, Vector3 drawLoc, bool flip = false)
        {
            base.DynamicDrawPhaseAt(phase, drawLoc, flip);
            if (phase != DrawPhase.Draw || flowTarget == null || !Spawned) return;

            int age = Find.TickManager.TicksGame - flowTick;
            if ((uint)age >= FuelHose.Duration || !flowTarget.Spawned || flowTarget.Map != Map ||
                !GetComp<CompPowerTrader>().PowerOn)
            {
                flowTarget = null;
                return;
            }

            FuelHose.Draw(drawLoc, Rotation, age);
        }

        private bool needsSupply;
        private PickupWait pickupWait;

        public override void DrawGUIOverlay()
        {
            base.DrawGUIOverlay();
            if (needsSupply && GetComp<CompPowerTrader>().PowerOn && !pickupWait.Draw(this))
                MachineOverlay.Draw(this, MachineIssue.Supply);
        }

        protected override void Tick()
        { // in case you *really* want to use Tick
            base.Tick();
            if (!Spawned) return;
            if (this.IsHashIntervalTick(10)) Refuel();
        }
        public override void TickRare()
        { // prefer to use TickRare
            base.TickRare();
            if (!Spawned) return;
            Refuel();
        }

        private void Refuel()
        {
            needsSupply = false;
            pickupWait = default;
            if (!GetComp<CompPowerTrader>().PowerOn) return;
            // Get what we are supposed to refuel:
            //   (only refuel one thing - if you need to adjust this to fuel more
            //    than one thing, make the loop here and put some breaking logic
            //    instead of all the "return;"s below)
            CompRefuelable refuelableComp = null;

            var thingsOnRefuelCell = Map.thingGrid.ThingsListAt(FuelableCell);

            // Refuel action might cause thing to to be added to that cell, this ensures no list modification while iterating.
            var clonedThingsOnRefuelCell = new List<Thing>(thingsOnRefuelCell);

            foreach (var tmpThing in clonedThingsOnRefuelCell)
            {
                if (Claimed(tmpThing)) continue;
                if (tmpThing is Building building)
                {
                    refuelableComp = building.GetComp<CompRefuelable>();
                    // Check if there is already enough fuel:
                    //  (because Fuel is a float, we check the current fuel + .99, so it
                    //   only refuels when Fuel drops at least one full unit below taret level)
                    if (refuelableComp != null && refuelableComp.Fuel + 0.9999f < refuelableComp.TargetFuelLevel)
                    {
                        // Finish the search before removing a whole stack from a shelf or holder.
                        while (refuelableComp.Fuel + 0.9999f < refuelableComp.TargetFuelLevel)
                        {
                            var stock = new MachineStock(this);
                            var item = FindFuel(refuelableComp.Props.fuelFilter, stock);
                            if (item == null || !stock.CanTake(item)) break;
                            var needed = Mathf.Max(1, Mathf.FloorToInt(refuelableComp.TargetFuelLevel - refuelableComp.Fuel));
                            var num = Mathf.Min(item.stackCount, needed);
                            stock.Take(item, num).Destroy();
                            refuelableComp.Refuel(num);
                            StartFlow(building);
                        }
                        if (refuelableComp.Fuel + 0.9999f >= refuelableComp.TargetFuelLevel) goto Fueled;
                        needsSupply = true;
                    }
                } // end if is Building
            Fueled:
                //This is a generalized system for mod compatibility - mostly for Mortar like buildings
                foreach (var rr in registeredRefuelables)
                {
                    // basically, if (tmpThing is Building_From_rr)
                    if (rr.buildingType.IsAssignableFrom(tmpThing.GetType()))
                    {
                        object o = rr.objectThatNeedsFueling(tmpThing as Building);
                        if (o == null) continue; // it needs "refueling" - or ammo loaded
                        var stock = new MachineStock(this);
                        foreach (var t in stock.WithPorts(NearbyItems(stock)))
                        {
                            var count = rr.fuelTest(o, t);
                            if (count <= 0 || count > t.stackCount) continue;
                            if (!stock.CanTake(t))
                            {
                                pickupWait.Skipped(t, 260);
                                continue;
                            }
                            pickupWait = default;
                            var fuel = stock.Take(t, count);
                            rr.refuelAction(o, fuel);
                            StartFlow(tmpThing);
                            goto Fueled; // jump back to beginning to make sure it's fully fueled.
                        }
                        needsSupply = true;
                    }
                }
            } // end loop checking for things that need fuel
        }

        // A colonist who fires a turret holds a claim on it all the time. It can be loaded while they stay in place.
        private bool Claimed(Thing thing)
        {
            var gunner = thing.TryGetComp<CompMannable>() is { MannedNow: true } post ? post.ManningPawn : null;
            if (gunner == null) return StockReservations.Busy(Map, thing);
            foreach (var claim in Map.reservationManager.ReservationsReadOnly)
                if (claim.Target.Thing == thing && claim.Claimant != gunner) return true;
            return false;
        }

        private Thing FindFuel(ThingFilter filter, MachineStock stock)
        {
            pickupWait = default;
            var scan = new StockReservations.Scan(Map);
            foreach (var item in stock.WithPorts(NearbyItems(stock), filter))
            {
                if (!filter.Allows(item) || !pickupWait.Available(ref scan, item, 260)) continue;
                pickupWait = default;
                return item;
            }
            return null;
        }

        private IEnumerable<Thing> NearbyItems(MachineStock stock)
        {
            foreach (var cell in GenAdj.CellsAdjacent8Way(this))
            {
                stock.Visit(cell);
                foreach (var item in cell.AllThingsInCellForUse(Map, false))
                    if (!item.Destroyed && item.stackCount > 0) yield return item;
            }
        }

        protected IEnumerable<Thing> AllThingsForFueling
        {
            get
            {
                var scan = new StockReservations.Scan(Map);
                var stock = new MachineStock(this);
                return stock.WithPorts(NearbyItems(stock)).Where(t => scan.Available(t));
            }
        }

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            GenDraw.DrawFieldEdges(new List<IntVec3>(GenAdj.CellsAdjacent8Way(this)));
            GenDraw.DrawFieldEdges(new List<IntVec3>() { FuelableCell }, Color.yellow);
        }
        //****************************** Registering Refuelables from other mods *****************//
        public static void RegisterRefuelable(Type buildingType, Func<Building, object> objectThatNeedsFueling,
                                              Func<object, Thing, int> fuelTest,
                                              Action<object, Thing> refuelAction)
        {
            registeredRefuelables.Add(new RegisteredRefuelable(buildingType, objectThatNeedsFueling, fuelTest,
                refuelAction));
        }
        protected static List<RegisteredRefuelable> registeredRefuelables = [];

        protected class RegisteredRefuelable
        {
            public readonly Type buildingType;
            public readonly Func<Building, object> objectThatNeedsFueling;
            public readonly Func<object, Thing, int> fuelTest;
            public readonly Action<object, Thing> refuelAction;
            public RegisteredRefuelable(Type b, Func<Building, object> nf, Func<object, Thing, int> test, Action<object, Thing> a)
            {
                buildingType = b;
                objectThatNeedsFueling = nf;
                fuelTest = test;
                refuelAction = a;
            }
        }
    }

    [StaticConstructorOnStartup]
    internal static class RegisterVanillaMortarsAsRefuelable
    {
        static RegisterVanillaMortarsAsRefuelable()
        {
            // This handler ships in the same assembly as the dispenser. It does not
            // depend on a particular mod display name or an external provider.
            Building_FuelingMachine.RegisterRefuelable(typeof(Building_TurretGun),
                FindEmptyMortar,
                (target, item) => ((CompChangeableProjectile)target).allowedShellsSettings.AllowedToAccept(item) ? 1 : 0,
                (target, shell) =>
                {
                    ((CompChangeableProjectile)target).LoadShell(shell.def, 1);
                    shell.Destroy();
                });
        }

        private static object FindEmptyMortar(Building building)
        {
            if (!building.def.building.IsMortar) return null;
            var loader = ((Building_TurretGun)building).gun?.TryGetComp<CompChangeableProjectile>();
            return loader is { Loaded: false, allowedShellsSettings: not null } ? loader : null;
        }
    }
}
