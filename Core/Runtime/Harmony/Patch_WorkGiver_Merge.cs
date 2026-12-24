using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(WorkGiver_Merge), nameof(WorkGiver_Merge.JobOnThing))]
internal static class Patch_WorkGiver_Merge
{
    // A standalone DSU can only offer internal merges. Avoid scanning all its
    // stacks for every hauler, even while the DSU is waiting for power.
    private static bool Prefix(Thing t, bool forced)
    {
        return (forced || !OutputHauling.Held(t)) &&
            t.GetSlotGroup()?.parent is not Building_MassStorageUnitPowered { storageGroup: null };
    }

    // Linked storage may still offer a valid transfer to a different building.
    private static void Postfix(Thing t, ref Job __result)
    {
        if (__result?.def == JobDefOf.HaulToCell &&
            t.GetSlotGroup()?.parent is Building_MassStorageUnitPowered storage &&
            __result.targetB.Cell.GetSlotGroup(t.Map)?.parent == storage)
            __result = null;
    }
}
