using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Industry.Drills;

// Commit only the final command before the game's usual lighting pass.
// No intermediate brightness levels are registered in GlowGrid.
[HarmonyPatch(typeof(GlowGrid), nameof(GlowGrid.GlowGridUpdate_First))]
internal static class DrillLights
{
    private sealed class Fades
    {
        internal readonly List<CompDrillDisplay> Pending = new();
        internal readonly HashSet<CompDrillDisplay> Active = new();
        internal readonly HashSet<DrillLightMesh> Overlays = new();
        internal int Expires = int.MaxValue;
    }

    private static readonly ConditionalWeakTable<GlowGrid, Fades> ByGrid = new();

    internal static void Schedule(GlowGrid grid, CompDrillDisplay drill)
    {
        if (drill.FadeIndex >= 0) return;
        var fades = ByGrid.GetValue(grid, static _ => new Fades());
        drill.FadeIndex = fades.Pending.Count;
        fades.Pending.Add(drill);
    }

    internal static void Cancel(Map map, CompDrillDisplay drill)
    {
        if (!ByGrid.TryGetValue(map.glowGrid, out var fades)) return;
        if (drill.FadeIndex >= 0)
        {
            var pending = fades.Pending;
            int index = drill.FadeIndex;
            var last = pending[^1];
            pending[index] = last;
            last.FadeIndex = index;
            pending.RemoveAt(pending.Count - 1);
            drill.FadeIndex = -1;
        }
        if (fades.Active.Remove(drill))
        {
            // An already deregistered light may still be fading on screen.
            foreach (var c in CellRect.CenteredOn(drill.parent.Position, drill.Radius).ClipInsideMap(map))
                map.mapDrawer.MapMeshDirty(c, MapMeshFlagDefOf.GroundGlow);
            fades.Expires = 0;
        }
    }

    private static void Prefix(GlowGrid __instance)
    {
        if (!ByGrid.TryGetValue(__instance, out var fades)) return;
        int tick = Find.TickManager.TicksGame;
        if (tick >= fades.Expires)
        {
            fades.Expires = int.MaxValue;
            foreach (var source in fades.Active)
            {
                if (source.LightEnd <= tick) fades.Active.Remove(source);
                else fades.Expires = Math.Min(fades.Expires, source.LightEnd);
            }
        }
        foreach (var source in fades.Pending)
        {
            source.FadeIndex = -1;
            if (source.UpdateLight(__instance, tick))
            {
                fades.Active.Add(source);
                fades.Expires = Math.Min(fades.Expires, source.LightEnd);
            }
            else fades.Active.Remove(source);
        }
        fades.Pending.Clear();
        // Release the native mesh without dirtying or rebuilding it.
        if (fades.Active.Count == 0 && fades.Overlays.Count != 0)
        {
            foreach (var overlay in fades.Overlays) overlay.Release();
            fades.Overlays.Clear();
        }
    }

    internal static void Rebuild(Section section, SectionLayer_LightingOverlay layer)
    {
        if (!ByGrid.TryGetValue(section.map.glowGrid, out var fades) || fades.Active.Count == 0) return;
        if (section.GetLayer(typeof(SectionLayer_Drills)) is not SectionLayer_Drills drills) return;
        drills.Lighting?.Release();
        if (layer.subMeshes.Count == 0 || layer.subMeshes[0].disabled) return;
        foreach (var source in fades.Active)
        {
            if (!section.CellRect.ExpandedBy(source.Radius + 1).Contains(source.parent.Position)) continue;
            var overlay = drills.Lighting ??= new DrillLightMesh();
            if (overlay.Rebuild(section, layer.subMeshes[0], fades.Active))
                fades.Overlays.Add(overlay);
            return;
        }
    }
}

[HarmonyPatch(typeof(SectionLayer_LightingOverlay), nameof(SectionLayer_LightingOverlay.Regenerate))]
internal static class DrillLightOverlayPatch
{
    private static void Postfix(Section ___section, SectionLayer_LightingOverlay __instance) =>
        DrillLights.Rebuild(___section, __instance);
}
