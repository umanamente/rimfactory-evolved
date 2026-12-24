using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Materials also supplies a malformed PatchOperation. Repair its own XML before
// RimWorld creates the operations, while the owning package is still known.
[HarmonyPatch(typeof(DirectXmlLoader), nameof(DirectXmlLoader.XmlAssetsInModFolder))]
internal static class Patch_MaterialsXml
{
    private static bool Prepare() =>
        VersionControl.CurrentVersionStringWithoutBuild == "1.7" &&
        ModLister.GetActiveModWithIdentifier(MaterialsXml.PackageId, ignorePostfix: true) != null &&
        ModLister.GetActiveModWithIdentifier("spdskatr.projectrimfactory", ignorePostfix: true) == null &&
        ModLister.GetActiveModWithIdentifier("zymex.prf.lite", ignorePostfix: true) == null;

    private static void Postfix(ModContentPack mod, string folderPath, LoadableXmlAsset[] __result)
    {
        if (folderPath is not ("Defs/" or "Patches/") || __result == null ||
            !MaterialsXml.IsMaterials(mod.ModMetaData?.PackageIdNonUnique))
            return;

        foreach (var asset in __result)
            MaterialsXml.Adapt(asset.xmlDoc?.DocumentElement);
    }
}
