using System;
using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Industry.Drills;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.HarmonyPatches;

// RimWorld uses the same building preview for both sizes. Only replace
// textures on the new menu entries, leaving the designators unchanged.
[HarmonyPatch(typeof(Designator_Dropdown), "SetupFloatMenu")]
internal static class DrillMenuIcons
{
    private static readonly AccessTools.FieldRef<FloatMenu, List<FloatMenuOption>> Options =
        AccessTools.FieldRefAccess<FloatMenu, List<FloatMenuOption>>("options");
    private static readonly AccessTools.FieldRef<FloatMenuOption, Texture2D> Icon =
        AccessTools.FieldRefAccess<FloatMenuOption, Texture2D>("iconTex");

    private static void Postfix(Designator_Dropdown __instance, Window __result)
    {
        if (__result is not FloatMenu menu || __instance.Elements.Count == 0 ||
            __instance.Elements[0] is not Designator_Build { PlacingDef.designatorDropdown.defName: "PRF_MinersGroup" })
            return;

        foreach (var option in Options(menu))
        {
            ref var texture = ref Icon(option);
            if (texture != null && Icons.ByPreview.TryGetValue(texture, out var small))
                texture = small;
        }
    }

    private static class Icons
    {
        internal static readonly Dictionary<Texture2D, Texture2D> ByPreview = new();

        static Icons()
        {
            foreach (var model in Enum.GetValues<DrillModel>())
            {
                string path = "Industry/Drills/" + model;
                var preview = ContentFinder<Texture2D>.Get(path + "Preview");
                var small = ContentFinder<Texture2D>.Get(path + "Icon");
                if (preview != null && small != null) ByPreview[preview] = small;
            }
        }
    }
}
