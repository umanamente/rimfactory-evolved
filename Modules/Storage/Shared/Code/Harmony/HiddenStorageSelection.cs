using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(ThingSelectionUtility), nameof(ThingSelectionUtility.SelectableByMapClick))]
internal static class HiddenStorageSelection
{
    private static void Postfix(Thing t, ref bool __result)
    {
        if (__result && t.Spawned && t.def.category == ThingCategory.Item &&
            (PatchStorageUtil.GetPRFMapComponent(t.Map)?.ShouldHideItemsAtPos(t.Position) ?? false))
            __result = false;
    }
}
