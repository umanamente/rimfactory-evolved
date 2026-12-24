using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Both hauling and construction ask InstallJob about a reinstall blueprint.
[HarmonyPatch(typeof(WorkGiver_ConstructDeliverResources), "InstallJob")]
internal static class Patch_DroneInstallJob
{
    private static bool Prefix(Pawn pawn, Blueprint_Install install)
    {
        return pawn is not Pawn_Drone { BaseStation: { } station }
            || !ReferenceEquals(install.ThingToInstall, station);
    }
}

[HarmonyPatch(typeof(JobDriver_HaulToContainer), "MakeNewToils")]
internal static class Patch_DroneReinstallDriver
{
    private static void Prefix(JobDriver_HaulToContainer __instance)
    {
        // Previously assigned jobs resume here on load, bypassing the work giver.
        // Fail the job normally so the next worker can reserve the same blueprint.
        if (__instance.pawn is Pawn_Drone { BaseStation: { } station }
            && ReferenceEquals(__instance.job.targetA.Thing, station)
            && __instance.job.targetB.Thing is Blueprint_Install)
        {
            __instance.AddFailCondition(static () => true);
        }
    }
}

[HarmonyPatch(typeof(MinifyUtility), nameof(MinifyUtility.MakeMinified))]
internal static class Patch_PackDroneStation
{
    private static void Prefix(Thing thing)
    {
        // The worker has finished uninstalling. The station and its drones still have a map.
        if (thing is Building_DroneStation { Spawned: true } station && station.def.Minifiable)
            station.RecallDronesForPacking();
    }
}
