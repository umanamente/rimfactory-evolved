using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

// PlantCollected can append a new stump or blighted neighbours after the
// driver's initial reservations. Other workers must see these claims too.
[HarmonyPatch(typeof(Plant), nameof(Plant.PlantCollected))]
internal static class Patch_DronePlantReservations
{
    private static void Prefix(Plant __instance, Pawn by, PlantDestructionMode plantDestructionMode,
        out (Job Job, int Count) __state)
    {
        __state = default;
        if (plantDestructionMode == PlantDestructionMode.Cut && by is Pawn_Drone
            && by.CurJob is { targetQueueA: { } targets } job && job.targetA.Thing == __instance)
            __state = (job, targets.Count);
    }

    private static void Postfix(Pawn by, (Job Job, int Count) __state)
    {
        var (job, count) = __state;
        if (job == null || by.CurJob != job || !by.Spawned || job.targetQueueA == null) return;
        var area = ((Pawn_Drone)by).BaseStation?.DroneAllowedArea;
        for (int i = job.targetQueueA.Count - 1; i >= count; i--)
        {
            var target = job.targetQueueA[i];
            if (target.Thing is not Plant plant) continue;
            // Launch jobs are marked playerForced. Check before Reserve so a
            // follow-up can never displace another worker's reservation.
            if (plant.Map != by.Map || (area != null && !area[plant.Position])
                || plant.IsForbidden(by) || !by.CanReserve(target) || !by.Reserve(target, job))
                job.targetQueueA.RemoveAt(i);
        }
    }
}
