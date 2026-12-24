using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Industry.Machines
{
    // Only the narrow build button needs a short caption. Keep the names in
    // the expanded menu, the inspector and the bills unchanged.
    [HarmonyPatch(typeof(Designator_Dropdown), nameof(Designator_Dropdown.Label), MethodType.Getter)]
    internal static class IndustrialButton
    {
        private static void Postfix(Designator ___activeDesignator, ref string __result)
        {
            if (___activeDesignator is not Designator_Build { PlacingDef.designatorDropdown.defName: "PRF_IndustryGroup" } build)
                return;
            string key = build.PlacingDef.defName switch
            {
                "PRF_StoneWorks" => "RFE_MasonButton",
                "PRF_Recycler" => "RFE_RecyclerButton",
                "PRF_MrTsArtMachine" => "RFE_PrinterButton",
                "PRF_MetalRefinery" => "RFE_RefineryButton",
                "PRF_PartAssembler" => "RFE_PartsButton",
                _ => null
            };
            if (key != null) __result = key.Translate();
        }
    }
}
