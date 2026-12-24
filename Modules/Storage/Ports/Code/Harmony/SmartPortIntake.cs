using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Keep the original storage cell, reservations and drop logic. Only the walk
// after the last pickup may end at a port. No extra toils or saved job targets.
[HarmonyPatch(typeof(JobDriver_HaulToCell), "MakeNewToils")]
internal static class SmartPortIntake
{
    private static void Postfix(JobDriver_HaulToCell __instance, ref IEnumerable<Toil> __result)
    {
        var job = __instance.job;
        if (job?.def != JobDefOf.HaulToCell || __instance.GetType() != typeof(JobDriver_HaulToCell) ||
            job.haulMode != HaulMode.ToCellStorage || !job.targetB.IsValid || job.targetB.HasThing) return;
        // On load the map's buildings may not yet have registered their slot groups.
        if (Scribe.mode != LoadSaveMode.PostLoadInit &&
            (__instance.pawn is not { Spawned: true, Faction.IsPlayer: true } pawn ||
             !job.targetB.Cell.InBounds(pawn.Map) ||
             job.targetB.Cell.GetSlotGroup(pawn.Map)?.parent is not Building_MassStorageUnit ||
             PatchStorageUtil.GetPRFMapComponent(pawn.Map).GetAdvancedIOLocations.Count == 0)) return;
        __result = Observe(__result, __instance);
    }

    private static IEnumerable<Toil> Observe(IEnumerable<Toil> toils, JobDriver_HaulToCell driver)
    {
        Toil carry = null;
        foreach (var toil in toils)
        {
            if (toil.debugName == nameof(Toils_Haul.CarryHauledThingToCell)) carry = toil;
            else if (toil.debugName == nameof(Toils_Haul.PlaceHauledThingInCell) &&
                carry?.initAction != null && toil.initAction != null)
            {
                Attach(driver, carry, toil);
                carry = null;
            }
            yield return toil;
        }
    }

    private static void Attach(JobDriver_HaulToCell driver, Toil carry, Toil place)
    {
        var walk = carry.initAction;
        var drop = place.initAction;
        Port port = null;
        Building_MassStorageUnit store = null;
        bool resuming = Scribe.mode == LoadSaveMode.PostLoadInit;
        bool direct = false;

        carry.initAction = () =>
        {
            resuming = false;
            var pawn = driver.pawn;
            port = null;
            if (!direct && Destination(driver) is { } target)
            {
                store = target;
                var route = new SmartPortRoute(pawn, driver.job.targetB, bill: false, unloading: true);
                foreach (var candidate in PatchStorageUtil.GetPRFMapComponent(pawn.Map).GetAdvancedIOLocations.Values)
                    if (candidate.CanReceiveFrom(pawn, store)) route.Add(candidate);
                port = route.Choose(driver.job.targetB.Cell);
            }
            if (port == null) walk();
            else pawn.pather.StartPath(port.Position, PathEndMode.ClosestTouch);
        };

        place.initAction = () =>
        {
            var pawn = driver.pawn;
            if (resuming)
            {
                // The game restores the path and current toil without running
                // the walk initializer again. Never drop remotely on trust.
                resuming = false;
                var cell = driver.job.targetB.Cell;
                if (cell.InBounds(pawn.Map) && cell.GetSlotGroup(pawn.Map)?.parent is Building_MassStorageUnit target &&
                    !At(pawn, cell))
                {
                    store = target;
                    PatchStorageUtil.GetPRFMapComponent(pawn.Map).GetAdvancedIOLocations
                        .TryGetValue(pawn.pather.Destination.Cell, out port);
                    if (port == null)
                    {
                        GoDirect();
                        return;
                    }
                }
            }
            if (port == null)
            {
                drop();
                return;
            }
            var intake = port;
            port = null;
            if (Destination(driver) != store || !intake.CanReceiveFrom(pawn, store) || !At(pawn, intake.Position))
            {
                GoDirect();
                return;
            }
            var cargo = pawn.carryTracker.CarriedThing;
            int before = cargo.stackCount;
            drop();
            if (cargo.Spawned || cargo.Destroyed || cargo.stackCount < before)
                intake.ShowTransfer(cargo, pawn, true);
        };

        // Retry once through the vanilla walk, even if another port becomes
        // available. The job still owns its original destination reservation.
        void GoDirect()
        {
            direct = true;
            driver.JumpToToil(carry);
        }
    }

    private static bool At(Pawn pawn, IntVec3 cell) =>
        ReachabilityImmediate.CanReachImmediate(pawn.Position, cell, pawn.Map,
            GenPath.ResolveClosestTouchPathMode(pawn, pawn.Map, cell), pawn);

    private static Building_MassStorageUnit Destination(JobDriver_HaulToCell driver)
    {
        var pawn = driver.pawn;
        var job = driver.job;
        if (pawn is not { Spawned: true, Faction.IsPlayer: true } || pawn.CurJob != job ||
            job.haulMode != HaulMode.ToCellStorage || job.targetB.HasThing ||
            pawn.carryTracker.CarriedThing is not { } cargo || cargo.TryGetComp<CompPushable>() != null)
            return null;
        var map = pawn.Map;
        var cell = job.targetB.Cell;
        if (!cell.InBounds(map) || cell.GetSlotGroup(map)?.parent is not Building_MassStorageUnit store ||
            store.Map != map || store.Faction != pawn.Faction || !store.CanUseIOPort || !store.AdvancedIOAllowed ||
            store.ForbidPawnInput || store.IsBurning() || store.IsForbidden(pawn) || cell.IsForbidden(pawn) ||
            !map.reservationManager.ReservedBy(cell, pawn, job) ||
            !store.CanReceiveThing(cargo) || !cell.IsValidStorageFor(map, cargo)) return null;
        return store;
    }
}
