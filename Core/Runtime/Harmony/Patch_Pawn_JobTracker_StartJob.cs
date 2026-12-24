using HarmonyLib;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches
{

    /// <summary>
    /// Patch for the Building_AdvancedStorageUnitIOPort
    /// Pawns starting Jobs check the IO Port for Items
    /// This affects mostly Bills on Workbenches
    /// </summary>
    [HarmonyPatch(typeof(Pawn_JobTracker), "StartJob")]
    class Patch_Pawn_JobTracker_StartJob
    {
        
        /// <summary>
        /// Returns the Target Position of a Job
        /// </summary>
        /// <param name="targetPos"></param>
        /// <param name="isHaulJobType"></param>
        /// <param name="newJob"></param>
        /// <param name="pawnPosition"></param>
        /// <returns></returns>
        private static bool TryGetTargetPos(out IntVec3 targetPos, bool isHaulJobType, Job newJob, IntVec3 pawnPosition)
        {
            if (isHaulJobType)
            {
                //Haul Type Job
                targetPos = newJob.targetB.Thing?.Position ?? newJob.targetB.Cell;
                if (targetPos == IntVec3.Invalid) targetPos = pawnPosition;
                if (newJob.targetA == null) return false;

            }
            else
            {
                //Bill Type Job
                targetPos = newJob.targetA.Thing?.Position ?? newJob.targetA.Cell;
                if (newJob.targetB == IntVec3.Invalid && (newJob.targetQueueB == null || newJob.targetQueueB.Count == 0)) return false;
            }
            return true;
        }
        
        /// <summary>
        /// Returns a list of LocalTargetInfos via <para>TargetItems</para> depending on the Job type
        /// </summary>
        /// <param name="targetItems"></param>
        /// <param name="isHaulJobType"></param>
        /// <param name="newJob"></param>
        private static void GetTargetItems(out List<LocalTargetInfo> targetItems, bool isHaulJobType, Job newJob)
        {
            if (isHaulJobType)
            {
                targetItems = [newJob.targetA];
                return;
            }

            if (newJob.targetQueueB == null || newJob.targetQueueB.Count == 0)
            {
                targetItems = [newJob.targetB];
            }
            else
            {
                targetItems = newJob.targetQueueB;
            }
        }


        /// <summary>
        /// Hands over an item the pawn cannot walk to.
        /// Further items of the same job wait for the tray that the job already uses.
        /// </summary>
        private static void DeliverRemotely(Thing item, Pawn pawn, Job job,
            ref List<Storage.Building_AdvancedStorageUnitIOPort> jobPorts)
        {
            if (jobPorts?.Find(used => AdvancedIO_PatchHelper.CanMoveItem(used, item.Position)) is { } shared)
            {
                shared.AddItemToQueue(item, pawn, job);
                return;
            }

            var port = Patch_Reachability_CanReach.FindPort(item, pawn.Map, pawn.Position, TraverseParms.For(pawn));
            if (port == null) return;
            port.PlaceThingNow(item, pawn, job);
            if (item.Position == port.Position) (jobPorts ??= []).Add(port);
        }

        public static bool Prefix(Job newJob, ref Pawn ___pawn, JobCondition lastJobEndCondition = JobCondition.None,
            ThinkNode jobGiver = null, bool resumeCurJobAfterwards = false, bool cancelBusyStances = true
        , ThinkTreeDef thinkTree = null, JobTag? tag = null, bool fromQueue = false, bool canReturnCurJobToPool = false)
        {
            // No random moths eating my cloths
            if (___pawn?.Faction is not { IsPlayer: true }) return true;
            // PickUpAndHaul "Compatibility" (by not messing with it)
            if (newJob.def.defName == "HaulToInventory") return true;
            // These drivers reserve their material before Notify_Starting.
            if (SmartPortDelivery.Handles(newJob)) return true;
            
            // Cache Variables for Performance
            var pawnMap = ___pawn.Map;
            var pawnPos = ___pawn.Position;
            var prfMapComponent = PatchStorageUtil.GetPRFMapComponent(pawnMap);
            if (prfMapComponent == null || prfMapComponent.GetAdvancedIOLocations.Count == 0) return true;

            
            // Check if this is a Haul Job
            bool usHaulJobType = newJob.targetA.Thing?.def?.category == ThingCategory.Item;
            
            // Get Target Position, Exit on fail
            if (!TryGetTargetPos(out var targetPos, usHaulJobType, newJob, pawnPos)) return true;

            List<KeyValuePair<float, Storage.Building_AdvancedStorageUnitIOPort>> ports = null;
            List<Storage.Building_AdvancedStorageUnitIOPort> jobPorts = null;
            GetTargetItems(out var targetItems, usHaulJobType, newJob);
            foreach (var target in targetItems)
            {
                if (target.Thing == null)
                {
                    //Log.Error($"ProjectRimfactory - Patch_Pawn_JobTracker_StartJob - Null Thing as Target: {target} - pawn:{___pawn} - Job:{newJob}");
                    continue;
                }

                //Quick check if the Item could be in a DSU
                //Might have false Positives They are then filterd by AdvancedIO_PatchHelper.CanMoveItem
                //But should not have false Negatives
                if (!prfMapComponent.ShouldHideItemsAtPos(target.Cell)) continue;
                var traverse = TraverseParms.For(___pawn);
                if (ConditionalPatchHelper.PatchReachabilityCanReach.Status &&
                    Patch_Reachability_CanReach.NeedsPort(target.Thing, ___pawn))
                {
                    DeliverRemotely(target.Thing, ___pawn, newJob, ref jobPorts);
                    continue;
                }

                ports ??= AdvancedIO_PatchHelper.GetOrderedAdvancedIOPorts(pawnMap, pawnPos, targetPos);
                var distanceToTarget = AdvancedIO_PatchHelper.CalculatePath(pawnPos, target.Cell, targetPos);
                foreach (var port in ports)
                {
                    if (port.Key >= distanceToTarget) break;
                    if (!AdvancedIO_PatchHelper.CanMoveItem(port.Value, target.Cell) ||
                        !AdvancedIO_PatchHelper.CanUse(port.Value, ___pawn, pawnPos, traverse)) continue;

                    // StartJob has not installed newJob yet. Only subsequent
                    // requests have to wait for the current delivery.
                    if (port.Value.CanGetNewItem)
                        port.Value.PlaceThingNow(target.Thing, ___pawn, newJob);
                    else
                        port.Value.AddItemToQueue(target.Thing, ___pawn, newJob);
                    break;
                }
            }
            return true;
        }
    }
}
