using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

internal static class Patch_DubsMintMenus_GetBills
{
    internal static void Install(Harmony harmony)
    {
        var mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
            m.PackageId == "dubwise.dubsmintmenus");
        if (mod == null) return;

        var menuType = mod.assemblies.loadedAssemblies.Select(a => a.GetType("DubsMintMenus.Patch_BillStack_DoListing"))
            .FirstOrDefault(type => type != null);
        var target = menuType?.GetMethod("GetBills", [typeof(Thing)]);
        if (target == null || target.ReturnType != typeof(List<RecipeDef>))
        {
            Log.Warning("RimFactory Evolved - Dubs Mint Menus bill compatibility could not be applied");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(Patch_DubsMintMenus_GetBills), nameof(Prefix)));
        Log.Message("RimFactory Evolved - Dubs Mint Menus bill compatibility applied");
    }

    private static bool Prefix(Thing table, ref List<RecipeDef> __result)
    {
        if (table is not Building_DynamicBillGiver) return true;
        __result = Patch_ITab_Bills_FillTab.GetAllRecipes(table)
            .Where(recipe => recipe.AvailableNow && recipe.AvailableOnNow(table, null)).Distinct().ToList();
        return false;
    }
}
