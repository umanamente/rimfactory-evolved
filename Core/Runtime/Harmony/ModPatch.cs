using HarmonyLib;
using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    [HarmonyPatch(typeof(ModContentPack), "LoadPatches")]
    internal static class Patch_ModContentPack_LoadPatches
    {
        // Keep settings last, but include them in the same list that startup profilers inspect.
        [HarmonyBefore("ilyvion.loadingprogress")]
        private static void Postfix(ModContentPack __instance, List<PatchOperation> ___patches)
        {
            var mod = LoadedModManager.GetMod<ProjectRimFactory_ModComponent>();
            if (mod?.Content != __instance) return;

            int index = 0;
            foreach (var patch in mod.Settings.Patches)
            {
                patch.sourceFile = $"PRF_SettingsPatch_{++index}_";
                ___patches.Add(patch);
            }
        }
    }
}
