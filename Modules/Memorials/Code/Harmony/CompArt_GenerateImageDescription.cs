using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches
{
    [HarmonyPatch(typeof(CompArt))]
    internal static class MemorialArt
    {
        // GenRecipe has rolled quality, but has not recorded the tale or sent its letter yet.
        [HarmonyPostfix, HarmonyPatch(nameof(CompArt.JustCreatedBy))]
        private static void CreditPrinter(CompArt __instance, Pawn pawn, ref TaggedString ___authorNameInt)
        {
            if (__instance.parent.def.defName != "SculptureLarge") return;
            var assembler = Building_ProgrammableAssembler.ProducingFor(pawn);
            if (assembler?.PrintingLargeSculpture == true &&
                Current.Game.GetComponent<PRFGameComponent>().TryPrintMemorial(__instance.parent))
                ___authorNameInt = assembler.LabelCap;
        }

        private static string SteleKey(Thing item) => item.def.defName switch
        {
            "RFE_SteleAncientConveyor" => "RFE.Memorial.AncientConveyor",
            "RFE_StelePegasusWing" => "RFE.Memorial.PegasusWing",
            "RFE_SteleSplitter" => "RFE.Memorial.Splitter",
            _ => null
        };

        [HarmonyPrefix, HarmonyPatch(nameof(CompArt.Title), MethodType.Getter)]
        private static bool Title(CompArt __instance, ref string __result)
        {
            var item = __instance.parent;
            var key = SteleKey(item) is string stele ? stele + ".Title" : SpecialSculpture.For(item)?.titleKey;
            if (key == null) return true;
            __result = key.Translate();
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(nameof(CompArt.GenerateImageDescription))]
        private static bool Description(CompArt __instance, ref TaggedString __result)
        {
            var item = __instance.parent;
            var key = SteleKey(item) is string stele ? stele + ".Description" : SpecialSculpture.For(item)?.descKey;
            if (key == null) return true;
            __result = key.Translate();
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(nameof(CompArt.PostExposeData))]
        private static void RestoreGraphic(CompArt __instance)
        {
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                SpecialSculpture.For(__instance.parent)?.ApplyGraphic(__instance.parent);
        }
    }

    // A placed install order normally uses SculptureLarge's random graphic, even for a unique print.
    [HarmonyPatch(typeof(Blueprint_Install), nameof(Blueprint_Install.SpawnSetup))]
    internal static class MemorialInstall
    {
        private static void Postfix(Blueprint_Install __instance)
        {
            if (__instance.Spawned)
                SpecialSculpture.For(__instance.ThingToInstall)?.ApplyInstallGraphic(__instance);
        }
    }

    // RimWorld clears the cached graphic on repaint. Reapply the material mask only to editions.
    [HarmonyPatch(typeof(Thing), nameof(Thing.Notify_ColorChanged))]
    internal static class MemorialColor
    {
        private static void Postfix(Thing __instance)
        {
            if (__instance is Building_Art)
                SpecialSculpture.For(__instance)?.ApplyGraphic(__instance);
        }
    }
}
