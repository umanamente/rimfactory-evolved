using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ProjectRimFactory.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

// Keep the existing Thing classes (and their deep-saved owners) in both directions.
[HarmonyPatch(typeof(Building_BeltConveyor), nameof(Building_BeltConveyor.DynamicDrawPhaseAt))]
internal static class TransitDrawing
{
    private static bool Prefix(Building_BeltConveyor __instance, DrawPhase phase, Vector3 drawLoc, bool flip)
    {
        if (!TransitDisplay.Handles(__instance) || !__instance.Spawned) return true;
        if (phase == DrawPhase.Draw && (!__instance.IsUnderground || OverlayDrawHandler_UGConveyor.ShouldDraw))
        {
            __instance.Transit?.CheckStack();
            __instance.DrawTransportComps(drawLoc, flip);
            __instance.Transit?.DrawReplaced(__instance);
        }
        return false;
    }
}

[HarmonyPatch(typeof(CompPowerWorkSetting), nameof(CompPowerWorkSetting.SupplyPowerForSpeed), MethodType.Setter)]
internal static class TransitSpeedChange
{
    private static void Postfix(CompPowerWorkSetting __instance)
    {
        if (__instance.parent is Building_BaseMachine<Thing> machine) machine.Transit?.Changed();
    }
}

[HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls))]
internal static class TransitOverlayButton
{
    private static void Postfix(WidgetRow row, bool worldView)
    {
        if (worldView || Find.CurrentMap == null) return;
        row.ToggleableIcon(ref OverlayDrawHandler_UGConveyor.ShowNetwork, TransitDisplay.OverlayIcon,
            "RFE_TunnelView".Translate(), SoundDefOf.Mouseover_ButtonToggle);
    }
}

[StaticConstructorOnStartup]
internal static class TransitDisplay
{
    private const string Folder = "Transit/";
    internal static bool Handles(Building_BeltConveyor belt) =>
        belt.def.uiIconPath?.StartsWith(Folder, StringComparison.Ordinal) == true;

    internal static readonly Texture2D OverlayIcon = ContentFinder<Texture2D>.Get(Folder + "Tunnel");
    private static readonly int Clock = Shader.PropertyToID("_RFETransitTick");
    private static readonly AccessTools.FieldRef<TickManager, float> Remainder =
        AccessTools.FieldRefAccess<TickManager, float>("realTimeToTickThrough");
    private static int lastFrame = -1;
    private static BeltClock beltClock;
    internal static float BeltPhase(int tier) => beltClock.Phase(tier);
    internal static readonly Mesh Straight = Strip(1), Curve = Strip(12);
    internal static readonly Mesh Horizontal = Slit(1, .26f), Vertical = Slit(.26f, 1);
    internal static readonly Material Rubber = Make("RFE_TransitBelt");
    private static readonly Dictionary<string, Material> Parts = new();
    private static readonly ConditionalWeakTable<Texture, Material> Cargo = new();

    internal static Vector4 Fixed(float progress) => new(0, progress, 0, 0);
    internal static Vector4 Start(int tick, float progress, float rate) =>
        new(tick % TransitMotion.Period, progress, rate, tick / TransitMotion.Period);

    internal static float Progress(int tick, Vector4 motion) =>
        TransitMotion.Travel(tick, motion.x, motion.y, motion.z, (int)motion.w);

    // The time of the current picture. It can be a fraction of a tick behind the simulation.
    private static Vector4 now;
    internal static float Elapsed(Vector4 motion) =>
        (now.y - motion.w) * TransitMotion.Period + (now.x - motion.x);

    internal static void PublishClock()
    {
        int frame = Time.frameCount;
        if (frame == lastFrame) return;
        lastFrame = frame;
        var tm = Find.TickManager;
        float multiplier = tm.Paused ? 0 : tm.TickRateMultiplier;
        float residue = multiplier > 0 ? Remainder(tm) * (60 * multiplier) : 0;
        beltClock.Advance(Time.unscaledDeltaTime, multiplier);
        int tick = tm.TicksGame;
        now = new Vector4(TransitMotion.Clock(tick, residue), tick / TransitMotion.Period, beltClock.Cycle, 0);
        Shader.SetGlobalVector(Clock, now);
    }

    private static Material Make(string name) =>
        new(DefDatabase<ShaderTypeDef>.GetNamed(name).Shader) { enableInstancing = true };

    internal static Material Sprite(Texture texture) => Cargo.GetValue(texture, static tex =>
    {
        var material = Make("RFE_TransitSprite");
        material.mainTexture = tex;
        return material;
    });

    internal static Material Part(string name)
    {
        if (!Parts.TryGetValue(name, out var material))
            Parts[name] = material = Sprite(ContentFinder<Texture2D>.Get(Folder + name));
        return material;
    }

    // Crop material-specific cargo to the slit without distorting the texture.
    private static Mesh Slit(float width, float height)
    {
        float x = width / 2, z = height / 2;
        var mesh = new Mesh { name = "RFE wall aperture" };
        mesh.SetVertices(new Vector3[] { new(-x, 0, -z), new(x, 0, -z), new(-x, 0, z), new(x, 0, z) });
        mesh.SetUVs(0, new Vector2[] { new(.5f-x,.5f-z), new(.5f+x,.5f-z), new(.5f-x,.5f+z), new(.5f+x,.5f+z) });
        mesh.SetTriangles(new int[] { 0, 2, 3, 0, 3, 1 }, 0);
        return mesh;
    }

    // Drop the front lip in world space even when travel reverses.
    private static Mesh Strip(int segments)
    {
        var points = new Vector3[(segments + 1) * 4];
        var triangles = new int[segments * 18];
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            int v = i * 4;
            points[v] = new(t, -.428f, 1);
            points[v + 1] = new(t, -.428f, 0);
            points[v + 2] = new(t, .428f, 0);
            points[v + 3] = new(t, .428f, 1);
            if (i == segments) break;
            for (int r = 0; r < 3; r++)
            {
                int j = i * 18 + r * 6, p = v + r;
                triangles[j] = p;
                triangles[j + 1] = triangles[j + 4] = p + 4;
                triangles[j + 2] = triangles[j + 3] = p + 1;
                triangles[j + 5] = p + 5;
            }
        }
        var mesh = new Mesh { name = "RFE belt strip" };
        mesh.SetVertices(points);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    internal static bool Wall(Building_BeltConveyor b) =>
        b.def.uiIconPath is "Transit/Wall" or "Transit/WallTable";

    // Only the structural wall may share an inspection window. Leave mounted devices unobscured.
    internal static bool Mounted(Thing owner)
    {
        foreach (var t in owner.Position.GetThingList(owner.Map))
        {
            if (t == owner || t is not Building || t is Building_BeltConveyor { IsUnderground: true }) continue;
            if (t.def.passability == Traversability.Impassable &&
                (t.def.graphicData.linkFlags & (LinkFlags.Wall | LinkFlags.Rock)) != 0) continue;
            if (t.def.altitudeLayer >= AltitudeLayer.Building) return true;
        }
        return false;
    }

    internal static Building_BeltConveyor Neighbor(Building_BeltConveyor b, Rot4 dir, bool outgoing)
    {
        var pos = b.Position + dir.FacingCell;
        if (!pos.InBounds(b.Map)) return null;
        bool below = b is Building_BeltConveyorUGConnector port ? port.ToUnderground == outgoing : b.IsUnderground;
        foreach (var thing in pos.GetThingList(b.Map))
        {
            if (thing is not Building_BeltConveyor other) continue;
            bool otherBelow = other is Building_BeltConveyorUGConnector end ?
                end.ToUnderground != outgoing : other.IsUnderground;
            if (otherBelow != below) continue;
            if (outgoing) return other is Building_BeltSplitter || other.Rotation != dir.Opposite ? other : null;
            if (other is Building_BeltSplitter unit)
            {
                if (unit.OutputLinks.TryGetValue(dir.Opposite, out var portLink) && portLink.Active) return unit;
            }
            else if (other.Rotation == dir.Opposite) return other;
        }
        return null;
    }

    // A single lateral input forms a bend. Opposite inputs and tees stay straight through the center.
    internal static int Turn(Building_BeltConveyor b)
    {
        if (b is Building_BeltSplitter or Building_BeltConveyorUGConnector || Wall(b)) return 0;
        var heading = b.Rotation;
        if (Neighbor(b, heading.Opposite, false) != null) return 0;
        bool left = Neighbor(b, new Rot4((heading.AsInt + 3) & 3), false) != null;
        bool right = Neighbor(b, new Rot4((heading.AsInt + 1) & 3), false) != null;
        return left == right ? 0 : left ? 1 : -1;
    }
}
