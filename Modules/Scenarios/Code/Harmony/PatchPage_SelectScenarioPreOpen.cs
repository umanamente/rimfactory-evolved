using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;

namespace ProjectRimFactory.Common.HarmonyPatches;

[HarmonyPatch(typeof(Page_SelectScenario), nameof(Page_SelectScenario.PreOpen))]
internal static class PatchPage_SelectScenarioPreOpen
{
    private static void Prefix()
    {
        if (ProjectRimFactory_ModSettings.PRF_LiteMode)
            PRF_CustomizeDefs.RemoveScenario([.. PRF_CustomizeDefs.ExcludeScenario]);
    }
}

[HarmonyPatch(typeof(ScenarioLister), nameof(ScenarioLister.ScenariosInCategory))]
internal static class LiteScenarioList
{
    private static void Postfix(ScenarioCategory cat, ref IEnumerable<Scenario> __result)
    {
        if (cat == ScenarioCategory.FromDef)
            __result = __result.Where(PRF_CustomizeDefs.Visible);
    }
}
