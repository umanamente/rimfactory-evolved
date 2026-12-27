using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;
using static RimFactory.MachineTests.Events;

namespace RimFactory.MachineTests;

public sealed partial class InterfaceProbe
{
    private static Rect stockLine;

    // Notes where the tree of resources draws steel.
    private static void StockLine(ThingDef thingDef, float ___curY, Listing __instance)
    {
        if (thingDef == ThingDefOf.Steel) stockLine = new Rect(2, 7 + ___curY - 24, 124, 24);
    }

    private IEnumerable<int> Archive()
    {
        var archive = Place<Building_ColdStoragePowered>("PRF_ColdStorageUnit_I", -14, 9);
        for (int i = 0; i < 4; i++)
        {
            var steel = ThingMaker.MakeThing(ThingDefOf.Steel);
            steel.stackCount = 75;
            archive.GetDirectlyHeldThings().TryAdd(steel, false);
        }
        Map.resourceCounter.UpdateResourceCounts();
        string expected = "RFE_InArchive".Translate(300);
        var harmony = new Harmony("umanamente.rfe.interfacetests.stock");
        harmony.Patch(AccessTools.Method(typeof(Listing_ResourceReadout), "DoThingDef"),
            postfix: new HarmonyMethod(typeof(InterfaceProbe), nameof(StockLine)));
        bool tree = Prefs.ResourceReadoutCategorized;
        foreach (bool categories in new[] { false, true })
        {
            Prefs.ResourceReadoutCategorized = categories;
            foreach (var category in DefDatabase<ThingCategoryDef>.AllDefs) category.treeNode.SetOpen(32, true);
            yield return 8;
            if (!categories)
            {
                int row = Map.resourceCounter.AllCountedAmounts.Where(p => p.Value > 0 || p.Key.resourceReadoutAlwaysShow)
                    .TakeWhile(p => p.Key != ThingDefOf.Steel).Count();
                stockLine = new Rect(7, 7 + row * 24, 27, 27);
            }
            Events.Cursor = stockLine.center;
            Tips.Clear();
            Hover = true;
            float end = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < end && !Tips.Contains(expected)) yield return 1;
            yield return 4;
            string name = categories ? "stock-tree" : "stock";
            Check(name, Tips.Contains(expected) && Tips.Count == 2, $"{string.Join(" | ", Tips)} at {stockLine}");
            Shot(name, new Rect(0, 0, 420, Mathf.Min(420, UI.screenHeight)));
            yield return 5;
            Hover = false;
        }
        Prefs.ResourceReadoutCategorized = tree;
        harmony.UnpatchAll(harmony.Id);
    }
}
