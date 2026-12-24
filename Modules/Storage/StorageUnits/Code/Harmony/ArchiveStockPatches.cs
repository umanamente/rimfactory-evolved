using System;
using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Common.HarmonyPatches;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Storage;

// These two bills read only the resource counter. Without the archive in the counter it is added here.
[HarmonyPatch(typeof(RecipeWorkerCounter_MakeStoneBlocks), nameof(RecipeWorkerCounter_MakeStoneBlocks.CountProducts))]
internal static class ArchiveStoneBlocks
{
    private static void Postfix(Bill_Production bill, ref int __result) =>
        __result += ArchiveCategory.Missing(bill.Map, ThingCategoryDefOf.StoneBlocks);
}

[HarmonyPatch(typeof(RecipeWorkerCounter_ButcherAnimals), nameof(RecipeWorkerCounter_ButcherAnimals.CountProducts))]
internal static class ArchiveMeat
{
    private static void Postfix(Bill_Production bill, ref int __result) =>
        __result += ArchiveCategory.Missing(bill.Map, ThingCategoryDefOf.MeatRaw);
}

internal static class ArchiveCategory
{
    internal static int Missing(Map map, ThingCategoryDef category)
    {
        if (ProjectRimFactory_ModSettings.CountArchive) return 0;
        int count = 0;
        foreach (var def in category.childThingDefs)
            if (def.CountAsResource) count += ArchiveStock.Count(map, def);
        return count;
    }
}

// Colonists cannot eat or use anything inside an archive. The list shows it, but the warnings
// about food and medicine and the decision to pack food leave it out.
[HarmonyPatch(typeof(ResourceCounter), nameof(ResourceCounter.TotalHumanEdibleNutrition), MethodType.Getter)]
internal static class ArchiveIsNoFood
{
    private static void Postfix(Map ___map, ref float __result) => __result -= Nutrition(___map,
        def => def.IsNutritionGivingIngestible && def.ingestible.HumanEdible);

    internal static float Nutrition(Map map, Predicate<ThingDef> feeds)
    {
        var archived = PatchStorageUtil.GetPRFMapComponent(map)?.ArchivedInCounter;
        float total = 0;
        if (archived != null)
            foreach (var (def, count) in archived)
                if (feeds(def)) total += def.GetStatValueAbstract(StatDefOf.Nutrition) * count;
        return total;
    }
}

[HarmonyPatch(typeof(ResourceCounter), nameof(ResourceCounter.TotalHumanBabyEdibleNutrition), MethodType.Getter)]
internal static class ArchiveIsNoBabyFood
{
    private static void Postfix(Map ___map, ref float __result) =>
        __result -= ArchiveIsNoFood.Nutrition(___map, def => def.IsNutritionGivingIngestibleForHumanlikeBabies);
}

[HarmonyPatch(typeof(Alert_LowMedicine), "MedicineCount")]
internal static class ArchiveIsNoMedicine
{
    private static void Postfix(Map map, ref int ___medicineCount, ref int __result)
    {
        var archived = PatchStorageUtil.GetPRFMapComponent(map)?.ArchivedInCounter;
        if (archived == null) return;
        foreach (var (def, count) in archived)
            if (ThingRequestGroup.Medicine.Includes(def)) __result -= count;
        ___medicineCount = __result;
    }
}

// A second tooltip next to the description of the item in the resource list.
[HarmonyPatch(typeof(ResourceReadout), nameof(ResourceReadout.DrawResourceSimple))]
internal static class ArchiveInReadout
{
    private static void Postfix(Rect rect, ThingDef thingDef) => Tip(new Rect(rect.x, rect.y, 27f, 27f), thingDef, Find.CurrentMap);

    internal static void Tip(Rect rect, ThingDef def, Map map)
    {
        if (!Mouse.IsOver(rect)) return;
        var archived = PatchStorageUtil.GetPRFMapComponent(map)?.ArchivedInCounter;
        if (archived == null || !archived.TryGetValue(def, out int count)) return;
        TooltipHandler.TipRegion(rect, new TipSignal("RFE_InArchive".Translate(count), Gen.HashCombineInt(def.shortHash, 0x52464541)));
    }
}

[HarmonyPatch(typeof(Listing_ResourceReadout), "DoThingDef")]
internal static class ArchiveInReadoutTree
{
    private static void Prefix(float ___curY, out float __state) => __state = ___curY;

    private static void Postfix(Listing_ResourceReadout __instance, Map ___map, ThingDef thingDef, int nestLevel, float ___curY, float __state)
    {
        // An item without stock has no line.
        if (___curY == __state) return;
        var rect = new Rect(0f, __state, __instance.ColumnWidth, __instance.lineHeight);
        rect.xMin = nestLevel * __instance.nestIndentWidth + 18f;
        ArchiveInReadout.Tip(rect, thingDef, ___map);
    }
}
