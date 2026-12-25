using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    [HarmonyPatch(typeof(Pawn_JobTracker), "EndCurrentJob")]
    class Patch_EndCurrentJob_DroneJobs
    {
        private static readonly MethodInfo Cleanup = AccessTools.Method(typeof(Pawn_JobTracker), "CleanupCurrentJob");
        private static readonly object[] KeepCargo = [JobCondition.Errored, true, true, false, true];

        // ReSharper disable once UnusedMember.Local
        // ReSharper disable once UnusedParameter.Local
        static bool Prefix(Pawn_JobTracker __instance,Pawn ___pawn, JobCondition condition, bool startNewJob = true, bool canReturnToPool = true)
        {
            // The mod that added this job is gone, so the save has restored neither its def nor its driver.
            // Drop the job and keep the cargo. The drone looks for work on its next tick, when it is on the map.
            if (___pawn is Pawn_Drone && __instance.curJob is { } lost && (lost.def == null || __instance.curDriver == null))
            {
                Cleanup.Invoke(__instance, KeepCargo);
                return false;
            }
            // A wagon drone retains its load and retries a blocked return.
            // The stationary station fallback intentionally destroys a drone
            // on a pathing error and must not apply to this dock.
            if (___pawn is Pawn_Drone { WagonStation: not null }) return true;
            //Only run the Prefix if it's a Drone and the Expected Error Condition did occur
            if (___pawn.kindDef == PRFDefOf.PRFDroneKind && condition is JobCondition.ErroredPather or JobCondition.Errored)
            {
                //Check for an error during PRFDrone_ReturnToStation
                if (__instance.curJob.def == PRFDefOf.PRFDrone_ReturnToStation)
                {
                    var pos = ___pawn.Position;
                    var map = ___pawn.Map;
                    //no path home -> Power down
                    ___pawn.Destroy();
                    
                    //Spawn a drone Module where the drone was
                    GenSpawn.Spawn(PRFDefOf.PRF_DroneModule, pos, map);

                    Log.Warning($"PRF - Drone could not return home from {pos} - Powering down");
                    return false;
                }

                //Display Warning & Affected Cell info
                Log.Warning($"Vanilla Pathing Failed - Drone Returning to Station - {___pawn.Position}->{__instance.curJob.GetTarget(TargetIndex.A).Cell}");

                //Run default Code (may need to update that in the Future (if RW Updates This Method))
                Cleanup.Invoke(__instance, [condition, true, true, canReturnToPool, null]);
                //Send the Drone Home
                var drone = (Pawn_Drone)___pawn;
                __instance.StartJob(new Job(PRFDefOf.PRFDrone_ReturnToStation, drone.BaseStation));


                return false;
            }
            return true;


        }
    }


    //This Patch Prevents Drones from Uninstalling or Deconstructing their own Station
    [HarmonyPatch(typeof(WorkGiver_RemoveBuilding), "PotentialWorkThingsGlobal")]
    class Patch_PotentialWorkThingsGlobal_DronesRenoveOwnBase
    {

        // ReSharper disable once UnusedMember.Local
        static void Postfix(Pawn pawn, ref IEnumerable<Thing> __result)
        {
            if (pawn.kindDef == PRFDefOf.PRFDroneKind)
            {
                var drone = (Pawn_Drone)pawn;
                var home = (Thing)drone.BaseStation ?? drone.WagonStation;
                if (home == null) return;
                var droneStationPos = home.Position;

                //Remove work on the station itself
                __result = __result.Where(u => u.Position != droneStationPos).ToList();
            }
        }
    }

}
