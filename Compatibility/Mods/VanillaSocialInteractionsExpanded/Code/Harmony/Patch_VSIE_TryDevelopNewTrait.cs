using HarmonyLib;
using System.Linq;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

internal static class Patch_VSIE_TryDevelopNewTrait
{
    internal static void Install(Harmony harmony)
    {
        var mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m =>
            m.PackageId == "vanillaexpanded.vanillasocialinteractionsexpanded");
        if (mod == null) return;

        var utils = mod.assemblies.loadedAssemblies.Select(a =>
            a.GetType("VanillaSocialInteractionsExpanded.VSIE_Utils")).FirstOrDefault(t => t != null);
        var target = utils?.GetMethod("TryDevelopNewTrait", [typeof(Pawn), typeof(string), typeof(float)]);
        if (target == null || !target.IsStatic || target.ReturnType != typeof(void))
        {
            Log.Warning("RimFactory Evolved - Vanilla Social Interactions Expanded trait compatibility could not be applied");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(Patch_VSIE_TryDevelopNewTrait), nameof(Prefix)));
    }

    // Skip the trait roll and its letter only for the hidden worker. Keep the underlying memory.
    private static bool Prefix(Pawn __0) => __0 == null || __0 != PRFGameComponent.PRF_StaticPawn;
}
