using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(Thing), "TryAbsorbStack")]
public class Patch_Thing_TryAbsorbStack
{
    public static void Prefix(Thing __instance, Thing other, out (Building_MassStorageUnit storage, int count) __state)
    {
        __state = default;
        if (__instance.GetSlotGroup()?.parent is not Building_MassStorageUnit { HideItems: true } storage) return;

        // Both stacks are already counted, even when the donor disappears.
        if (other.GetSlotGroup()?.parent == storage) return;
        __state = (storage, other.stackCount);
    }

    public static void Postfix(Thing other, (Building_MassStorageUnit storage, int count) __state)
    {
        if (__state.storage != null && __state.count > other.stackCount)
            __state.storage.ItemCountsAdded(other.def, __state.count - other.stackCount);
    }
}
