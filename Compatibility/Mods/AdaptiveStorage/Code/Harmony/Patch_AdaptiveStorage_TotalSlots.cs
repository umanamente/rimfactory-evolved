using HarmonyLib;
using ProjectRimFactory.Storage;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

internal static class Patch_AdaptiveStorage_TotalSlots
{
    internal static void Install(Harmony harmony)
    {
        var mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
            m.PackageId == "adaptive.storage.framework");
        if (mod == null) return;

        var utilityType = mod.assemblies.loadedAssemblies.Select(a => a.GetType("AdaptiveStorage.LegacyStorageUtility"))
            .FirstOrDefault(type => type != null);
        var target = utilityType?.GetMethod("TotalSlots", [typeof(object)]);
        if (target == null || target.ReturnType != typeof(int))
        {
            Log.Warning("RimFactory Evolved - Adaptive Storage Framework slot compatibility could not be applied");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(Patch_AdaptiveStorage_TotalSlots), nameof(Prefix)));
        Log.Message("RimFactory Evolved - Adaptive Storage Framework slot compatibility applied");
    }

    private static bool Prefix(object obj, ref int __result)
    {
        if (obj is not Building_MassStorageUnit { Spawned: true, ModExtensionCrate: { } storage }) return true;
        __result = storage.limit;
        return false;
    }
}
