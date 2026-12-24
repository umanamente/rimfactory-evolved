using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Keep the item available to construction, bills, consumption and manual orders.
// In particular, do not change IsForbidden, storage priority or reservations.
[HarmonyPatch(typeof(HaulAIUtility), nameof(HaulAIUtility.HaulToStorageJob))]
internal static class OutputHauling
{
    internal static bool Held(Thing item) => item is { Spawned: true } &&
        PatchStorageUtil.GetPRFMapComponent(item.Map).OutputCells.Holds(item);

    private static bool Prefix(Thing t, bool forced) => forced || !Held(t);
}

// These searches choose a candidate before (or instead of) calling
// HaulToStorageJob. Exclude a held candidate early so the next one can win.
[HarmonyPatch]
internal static class OutputHaulSearch
{
    [ThreadStatic] internal static bool Searching;

    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryOpportunisticJob));
        yield return AccessTools.Method(typeof(JobGiver_Haul), "TryGiveJob");

        // Pick Up And Haul builds its own inventory job and collects nearby stacks.
        var inventory = AccessTools.TypeByName("PickUpAndHaul.WorkGiver_HaulToInventory");
        if (inventory == null) yield break;
        foreach (var name in new[] { "HasJobOnThing", "JobOnThing" })
            if (AccessTools.DeclaredMethod(inventory, name) is { } search) yield return search;
    }

    private static void Prefix(out bool __state)
    {
        __state = Searching;
        Searching = true;
    }

    private static void Finalizer(bool __state) => Searching = __state;
}

// Builders use this same predicate. Only apply the restriction while searching
// for a storage haul, never when a pawn needs materials for its actual work.
[HarmonyPatch(typeof(HaulAIUtility), nameof(HaulAIUtility.PawnCanAutomaticallyHaulFast_NewTemp))]
internal static class OutputHaulCandidate
{
    private static bool Prefix(Thing t, bool forced) =>
        !OutputHaulSearch.Searching || forced || !OutputHauling.Held(t);
}

// A storage hauler can collect extra matching stacks after picking up the
// original target. Other users of this toil include medicine and construction.
[HarmonyPatch(typeof(Toils_Haul), nameof(Toils_Haul.CheckForGetOpportunityDuplicate))]
internal static class OutputExtraPickup
{
    private static void Prefix(Toil getHaulTargetToil, TargetIndex storeCellInd, ref Predicate<Thing> extraValidator)
    {
        if (storeCellInd != TargetIndex.B) return;
        var previous = extraValidator;
        extraValidator = item =>
        {
            var job = getHaulTargetToil.actor?.CurJob;
            if (job?.def == JobDefOf.HaulToCell && job.haulMode == HaulMode.ToCellStorage &&
                OutputHauling.Held(item)) return false;
            return previous == null || previous(item);
        };
    }
}
