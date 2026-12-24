using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Let the driver accept the job and claim the actual stack before moving it.
[HarmonyPatch(typeof(JobDriver), nameof(JobDriver.Notify_Starting))]
internal static class SmartPortDelivery
{
    internal static bool Handles(Job job)
    {
        var def = job.def;
        var driver = def.driverClass;
        // Leave the optional remote-access mode and third-party jobs on their existing hooks.
        return ((def == JobDefOf.HaulToContainer && driver == typeof(JobDriver_HaulToContainer)) ||
                (def == JobDefOf.HaulToCell && driver == typeof(JobDriver_HaulToCell)) ||
                (def == JobDefOf.DoBill && driver == typeof(JobDriver_DoBill)) ||
                (def == JobDefOf.HaulToTransporter && driver == typeof(JobDriver_HaulToTransporter))) &&
               !ConditionalPatchHelper.PatchReachabilityCanReach.Status;
    }

    private static void Postfix(JobDriver __instance)
    {
        // Transporter jobs acquire the primary reservation after base.Notify_Starting.
        if (__instance is not JobDriver_HaulToTransporter && Handles(__instance.job))
            Deliver(__instance);
    }

    internal static void Deliver(JobDriver driver)
    {
        var pawn = driver.pawn;
        var job = driver.job;
        if (pawn is not { Spawned: true, Faction.IsPlayer: true } || pawn.CurJob != job) return;
        var component = PatchStorageUtil.GetPRFMapComponent(pawn.Map);
        if (component.GetAdvancedIOLocations.Count == 0) return;

        bool bill = driver is JobDriver_DoBill;
        LocalTargetInfo destination = bill ? job.targetA : job.targetB;
        if (!destination.IsValid || (destination.HasThing && destination.Thing.Map != pawn.Map)) return;

        var route = new SmartPortRoute(pawn, destination, bill);
        if (bill && !job.targetQueueB.NullOrEmpty())
        {
            foreach (var ingredient in job.targetQueueB)
                Dispatch(component, pawn, job, ingredient.Thing, ref route);
        }
        else
        {
            Dispatch(component, pawn, job, (bill ? job.targetB : job.targetA).Thing, ref route);
        }
    }

    private static void Dispatch(PRFMapComponent component, Pawn pawn, Job job, Thing item, ref SmartPortRoute route)
    {
        if (item is not { Spawned: true } || item.Map != pawn.Map ||
            !component.ShouldHideItemsAtPos(item.Position) ||
            item.GetSlotGroup()?.parent is not Building_MassStorageUnit store ||
            !store.Powered || !store.AdvancedIOAllowed || store.ForbidPawnOutput ||
            store.Faction != pawn.Faction || item.IsForbidden(pawn) || item.IsBurning() ||
            !pawn.Map.reservationManager.ReservedBy(item, pawn, job) ||
            !StockReservations.CanDeliver(pawn.Map, item, pawn, job)) return;

        route.ClearCandidates();
        foreach (var port in component.GetAdvancedIOLocations.Values)
        {
            if (port.BoundStorageUnit != store || !port.Spawned || port.Map != pawn.Map ||
                port.Faction != pawn.Faction || (!port.CanGetNewItem && !route.Used(port)) ||
                port.IsForbidden(pawn) || port.Position.IsForbidden(pawn) || port.IsBurning()) continue;
            route.Add(port);
        }
        Port best = route.Choose(item.Position);
        if (best == null) return;
        if (best.CanGetNewItem)
        {
            best.PlaceThingNow(item, pawn, job);
            if (job.targetQueueB?.Count > 1 && item.Position == best.Position) route.Remember(best);
        }
        else if (route.Used(best))
        {
            // A previous ingredient of this bill is already on this port.
            best.AddItemToQueue(item, pawn, job);
        }
    }
}
