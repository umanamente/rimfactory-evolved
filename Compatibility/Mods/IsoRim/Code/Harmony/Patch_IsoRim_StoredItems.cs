using HarmonyLib;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>
/// IsoRim bakes 3D models in its own prefix on TakePrintFrom, before Thing.Print, where Patch_Thing_Print hides
/// the contents of closed storage. Without this patch every stored stack appears in a long row outside the building.
/// </summary>
internal static class Patch_IsoRim_StoredItems
{
    private static readonly string[] PackageIds = ["peren.isorim17", "zabinga73.isorim3d"];

    internal static void Install(Harmony harmony)
    {
        if (!PackageIds.Any(id => ModLister.GetActiveModWithIdentifier(id, ignorePostfix: true) != null)) return;

        var target = AccessTools.DeclaredMethod(typeof(SectionLayer_ThingsGeneral), "TakePrintFrom", [typeof(Thing)]);
        if (target == null)
        {
            Log.Warning("RimFactory Evolved - IsoRim stored item compatibility could not be applied");
            return;
        }

        // Harmony skips IsoRim's prefix once an earlier one returns false, whichever mod loads first.
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(Patch_IsoRim_StoredItems), nameof(Prefix)) { priority = Priority.First });
        Log.Message("RimFactory Evolved - IsoRim stored item compatibility applied");
    }

    private static bool Prefix(Thing __0) =>
        __0.def.category != ThingCategory.Item ||
        PatchStorageUtil.GetPRFMapComponent(__0.Map)?.ShouldHideItemsAtPos(__0.Position) != true;
}
