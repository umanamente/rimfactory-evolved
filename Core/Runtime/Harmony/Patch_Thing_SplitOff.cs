using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(Thing), nameof(Thing.SplitOff))]
internal static class Patch_Thing_SplitOff
{
    public static void Prefix(Thing __instance, int count, out (Building_MassStorageUnit Store, int Count) __state)
    {
        __state = default;
        // A full split despawns the original stack and notifies the warehouse.
        // A partial split changes its quantity without changing its slot.
        if (count >= __instance.stackCount || !__instance.Spawned ||
            __instance.GetSlotGroup()?.parent is not Building_MassStorageUnit store ||
            !store.StoredItems.Contains(__instance)) return;
        __state = (store, __instance.stackCount);
    }

    public static void Postfix(Thing __instance, (Building_MassStorageUnit Store, int Count) __state)
    {
        if (__state.Store != null && __instance.stackCount < __state.Count)
            __state.Store.ItemCountsRemoved(__instance.def, __state.Count - __instance.stackCount);
    }
}
