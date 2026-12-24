using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    /// <summary>
    /// Adds items that the game does not see to "Do until you have X" bills:
    /// assembler queues, belts and cold storage.
    /// Old Note: Art & maybe other things to need a separate patch
    /// </summary>
    [HarmonyPatch(typeof(RecipeWorkerCounter), "CountProducts")]
    class Patch_RecipeWorkerCounter_CountProducts
    {
        // ReSharper disable once UnusedMember.Local
        static void Postfix(RecipeWorkerCounter __instance, ref int __result, Bill_Production bill)
        {
            //Only run if Check everywhere is set
            // TODO Check if that is the correct replacement
            if (bill.GetIncludeSlotGroup() != null) return;

            Map billMap = bill.Map;
            ThingDef targetDef = __instance.recipe.products[0].thingDef;
            var component = PatchStorageUtil.GetPRFMapComponent(billMap);
            bool fromCounter = ReadsResourceCounter(bill, targetDef);

            foreach (var queue in Current.Game.GetComponent<PRFGameComponent>().AssemblerQueue)
            {
                //Don't count Resources of other maps
                if (billMap != queue.Map) continue;
                foreach (var item in queue.GetThingQueue())
                    // Products made since the last update are not in the counter yet.
                    if (!fromCounter || !component.QueuedInCounter.Contains(item.thingIDNumber))
                        __result += Count(__instance, bill, targetDef, item);
            }

            // The counter already includes belts. It is refreshed every 204 ticks, so adding them
            // here would lose a stack between leaving a belt and the next refresh.
            if (!fromCounter && ProjectRimFactory_ModSettings.CountBeltCargo)
                foreach (var belt in component.Belts)
                    foreach (var item in belt.CountedCargo)
                        __result += Count(__instance, bill, targetDef, item);

            // The counter includes the archives as well, unless the player has switched that off.
            if (!fromCounter)
                foreach (var item in Storage.ArchiveStock.Items(billMap, targetDef))
                    __result += Count(__instance, bill, targetDef, item);
            else if (!ProjectRimFactory_ModSettings.CountArchive)
                __result += Storage.ArchiveStock.Count(billMap, targetDef);
        }

        // The same condition as in RecipeWorkerCounter.CountProducts.
        private static bool ReadsResourceCounter(Bill_Production bill, ThingDef def) =>
            def.CountAsResource && !bill.includeEquipped &&
            (bill.includeTainted || !def.IsApparel || !def.apparel.careIfWornByCorpse) &&
            bill.hpRange.min == 0f && bill.hpRange.max == 1f &&
            bill.qualityRange.min == QualityCategory.Awful && bill.qualityRange.max == QualityCategory.Legendary &&
            !bill.limitToAllowedStuff;

        private static int Count(RecipeWorkerCounter counter, Bill_Production bill, ThingDef def, Thing item)
        {
            var inner = item.GetInnerIfMinified();
            return inner.def == def && counter.CountValidThing(inner, bill, def) ? inner.stackCount : 0;
        }
    }
}
