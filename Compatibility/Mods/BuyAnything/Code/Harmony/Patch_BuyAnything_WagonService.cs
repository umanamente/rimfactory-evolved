using System.Reflection;
using HarmonyLib;
using ProjectRimFactory.Wagons;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch]
internal static class Patch_BuyAnything_WagonService
{
    private static MethodInfo CatalogEligibility()
    {
        var database = AccessTools.TypeByName("BuyAnything.Source.Trading.MerchantDatabase");
        return database == null ? null : AccessTools.Method(database, "IsCatalogEligible", [typeof(ThingDef)]);
    }

    private static bool Prepare() =>
        ModLister.GetActiveModWithIdentifier("drake.buyanything", ignorePostfix: true) != null &&
        CatalogEligibility()?.ReturnType == typeof(bool);

    private static MethodBase TargetMethod() => CatalogEligibility();

    private static void Postfix(ThingDef __0, ref bool __result)
    {
        // Buy Anything uses this predicate for both catalog generation and purchase validation,
        // but does not check ThingDef.tradeability.
        if (__0?.defName == nameof(WagonDefs.RFE_WagonService))
            __result = false;
    }
}
