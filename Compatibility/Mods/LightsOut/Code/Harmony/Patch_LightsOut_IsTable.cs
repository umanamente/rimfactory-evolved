using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

internal static class Patch_LightsOut_IsTable
{
    internal static void Install(Harmony harmony)
    {
        var mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
            m.PackageId == "juanlopez2008.lightsout");
        if (mod == null) return;

        var tableType = mod.assemblies.loadedAssemblies.Select(a => a.GetType("LightsOut.Common.Tables"))
            .FirstOrDefault(type => type != null);
        var target = tableType?.GetMethod("IsTable", [typeof(ThingWithComps)]);
        if (target == null || target.ReturnType != typeof(bool))
        {
            Log.Warning("RimFactory Evolved - LightsOut table compatibility could not be applied");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(Patch_LightsOut_IsTable), nameof(Prefix)));
        Log.Message("RimFactory Evolved - LightsOut table compatibility applied");
    }

    private static bool Prefix(ThingWithComps thing, ref bool __result)
    {
        if (thing is not Building_ProgrammableAssembler) return true;
        __result = false;
        return false;
    }
}
