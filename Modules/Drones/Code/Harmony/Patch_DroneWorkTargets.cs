using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Only JobGiver_Work's scanner validator guarantees a forbidden check. Applying
// this to GenClosest itself would also restrict paths, ingredients and rescues.
[HarmonyPatch(typeof(JobGiver_Work), nameof(JobGiver_Work.TryIssueJobPackage))]
internal static class Patch_DroneWorkTargets
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var replacement = AccessTools.Method(typeof(Patch_DroneWorkTargets), nameof(Closest));
        var original = typeof(GenClosest).GetMethod(nameof(GenClosest.ClosestThingReachable),
            replacement.GetParameters().Select(parameter => parameter.ParameterType).ToArray());
        foreach (var instruction in instructions)
        {
            if (original != null && instruction.Calls(original)) instruction.operand = replacement;
            yield return instruction;
        }
    }

    private static Thing Closest(IntVec3 root, Map map, ThingRequest request, PathEndMode mode,
        TraverseParms traversal, float distance, Predicate<Thing> validator, IEnumerable<Thing> targets,
        int minRegions, int maxRegions, bool allowGlobal, RegionType regions, bool skipForbidden, bool haulSources)
    {
        // The global fallback checks reachability before invoking the scanner's
        // validator. Drop distant forbidden targets first, keeping the original
        // regional search, tie order, validator, and held-item handling.
        if (traversal.pawn is Pawn_Drone drone && (maxRegions < 0 || allowGlobal) && !haulSources
            && drone.playerSettings?.EffectiveAreaRestrictionInPawnCurrentMap is { TrueCount: > 0 } area
            && area.Map == map && ForbidUtility.CaresAboutForbidden(drone, false)
            && ForbidUtility.CaresAboutForbidden(drone, true))
        {
            var source = targets;
            if (source == null && !request.IsUndefined && request.group is not (ThingRequestGroup.Nothing or ThingRequestGroup.Everything))
                source = map.listerThings.ThingsMatching(request);
            if (source != null && source is not ICollection<Thing> { Count: 0 }) targets = InArea(source, area);
        }
        return GenClosest.ClosestThingReachable(root, map, request, mode, traversal, distance, validator,
            targets, minRegions, maxRegions, allowGlobal, regions, skipForbidden, haulSources);
    }

    private static IEnumerable<Thing> InArea(IEnumerable<Thing> targets, Area area)
    {
        foreach (var target in targets)
        {
            if (!target.Spawned || target.Map != area.Map || area[target.Position]) yield return target;
        }
    }
}
