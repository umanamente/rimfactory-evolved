using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

// A local region search can exhaust all connected regions without consulting
// global reachability. Only rescue a failed, unrestricted search for an item
// definition while the optional remote access mode is active.
[HarmonyPatch(typeof(GenClosest), nameof(GenClosest.ClosestThingReachable))]
internal static class RemotePortSearch
{
    private static void Postfix(IntVec3 root, Map map, ThingRequest thingReq, TraverseParms traverseParams,
        float maxDistance, Predicate<Thing> validator, IEnumerable<Thing> customGlobalSearchSet,
        int searchRegionsMax, bool forceAllowGlobalSearch, RegionType traversableRegionTypes, ref Thing __result)
    {
        if (__result != null || !ConditionalPatchHelper.PatchReachabilityCanReach.Status ||
            thingReq.singleDef?.category != ThingCategory.Item || traverseParams.pawn?.Faction?.IsPlayer != true ||
            customGlobalSearchSet != null || (searchRegionsMax >= 0 && !forceAllowGlobalSearch) ||
            traversableRegionTypes != RegionType.Set_Passable ||
            PatchStorageUtil.GetPRFMapComponent(map)?.GetAdvancedIOLocations.Count is not > 0) return;

        __result = GenClosest.ClosestThing_Global(root, map.listerThings.ThingsOfDef(thingReq.singleDef),
            maxDistance, item => Patch_Reachability_CanReach.FindPort(item, map, root, traverseParams) != null &&
                (validator == null || validator(item)));
    }
}
