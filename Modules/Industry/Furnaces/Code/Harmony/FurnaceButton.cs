using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.HarmonyPatches;

// The normal stuff preview tints every part of the icon and applies the tall
// smoke bounds to a square image. Keep vanilla's material picker and caption.
[HarmonyPatch(typeof(Designator_Build), nameof(Designator_Build.DrawIcon))]
internal static class FurnaceButton
{
    private static bool Prefix(Designator_Build __instance, Rect rect, Material buttonMat, GizmoRenderParms parms)
    {
        if (__instance.PlacingDef?.defName != "PRF_FurnaceI" || __instance.icon == null)
            return true;

        Color previous = GUI.color;
        try
        {
            if (parms.lowLight) GUI.color = previous.ToTransparent(.6f);
            if (!parms.shrunk) rect.y -= rect.height * .105f;
            Widgets.DrawTextureFitted(rect, __instance.icon, parms.shrunk ? .96f : .79f,
                Vector2.one, __instance.iconTexCoords, 0f, __instance.overrideMaterial ?? buttonMat);
        }
        finally
        {
            GUI.color = previous;
        }
        return false;
    }
}
