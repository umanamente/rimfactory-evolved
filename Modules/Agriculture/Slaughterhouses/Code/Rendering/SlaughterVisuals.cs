using System.Runtime.CompilerServices;
using HarmonyLib;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AnimalStation;

[HarmonyPatch]
internal static class SlaughterVisuals
{
    // Only suppress the normal map draw during the carry. Never move a pawn in the
    // thing grid or modify its job. Weak keys do not retain a game after unloading.
    private static readonly ConditionalWeakTable<Pawn, Building_Slaughterhouse> Owners = new();

    internal static void Track(Pawn pawn, Building_Slaughterhouse station) => Owners.AddOrUpdate(pawn, station);

    internal static bool Claimed(Pawn pawn) => Owners.TryGetValue(pawn, out var owner) && owner.Spawned;

    internal static void Release(Pawn pawn, Building_Slaughterhouse station)
    {
        if (Owners.TryGetValue(pawn, out var owner) && owner == station) Owners.Remove(pawn);
    }

    // The slaughter designation normally kicks up dust in the pen. Redirect
    // only the finishing animal's puff, without moving the pawn in the grid.
    [HarmonyPrefix, HarmonyPatch(typeof(FleckMaker), nameof(FleckMaker.ThrowMetaPuffs), typeof(TargetInfo))]
    private static void OutputPuff(ref TargetInfo targ)
    {
        if (targ.Thing is Pawn pawn && Owners.TryGetValue(pawn, out var station) &&
            station.Moving(pawn, out var pose) && pose.Closed >= FarmCycle.ProcessingTicks)
            targ = new TargetInfo(station.OutputCell(), station.Map);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Pawn), nameof(Pawn.DynamicDrawPhaseAt))]
    private static bool DrawPawn(Pawn __instance, DrawPhase phase) =>
        phase == DrawPhase.EnsureInitialized || DrawNormally(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(Pawn), nameof(Pawn.DrawShadowAt))]
    private static bool DrawShadow(Pawn __instance) => DrawNormally(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(Pawn), nameof(Pawn.DrawGUIOverlay))]
    private static bool DrawNormally(Pawn __instance) =>
        !Owners.TryGetValue(__instance, out var owner) || !owner.DrawingPose(__instance, out var pose) ||
        !(pose.Carrying || pose.Inside);

    // The map's zoomed-out highlight pass uses the last silhouette even when
    // normal drawing was skipped or the carried animal is already inside.
    [HarmonyPostfix, HarmonyPatch(typeof(SilhouetteUtility), nameof(SilhouetteUtility.ShouldDrawSilhouette))]
    private static void Highlight(Thing thing, ref bool __result)
    {
        if (__result && thing is Pawn pawn) __result = DrawNormally(pawn);
    }

    [StaticConstructorOnStartup]
    internal static class Parts
    {
        internal static readonly Material Scorch = MaterialPool.MatFrom("Farm/SlaughterScorched", ShaderDatabase.Cutout);
        internal static readonly Material Panels = PanelMaterial();
        private static readonly MaterialPropertyBlock Motion = new();
        private static readonly int Target = Shader.PropertyToID("_Target");
        private static readonly int DoorHeight = Shader.PropertyToID("_DoorHeight");
        private static readonly int Pose = Shader.PropertyToID("_Pose");
        internal static readonly Mesh Doors = Build("Station doors", 2.5f, 0, -1, 1);
        internal static readonly Mesh Jaws = Build("Station jaws", 22, 2, -2);
        internal static readonly Mesh Finger = Build("Middle finger", 22, 6);
        internal static readonly Mesh Pickup = Build("Doors and jaws", 22, 0, -1, 1, 2, -2);
        internal static readonly Material Middle = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_StationParts").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Farm/SlaughterFinger")
        };
        internal static readonly Material Steel = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Shearing").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Farm/SlaughterGrip")
        };
        internal static readonly Mesh Arm = HoseMesh.Build("Slaughter arm", 0, 20);
        internal static readonly MaterialPropertyBlock Params = new();
        internal static readonly int Guide = Shader.PropertyToID("_Guide");
        internal static readonly int Head = Shader.PropertyToID("_Head");

        internal static readonly Material Blood = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_StationSpray").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Things/Mote/BloodSplash")
        };
        internal static readonly Mesh Drops = Build("Station spray", 5, 0, 1, 2, 3, 4, 5, 6, 7);
        internal static readonly MaterialPropertyBlock Splash = new();
        internal static readonly int Timing = Shader.PropertyToID("_Timing");
        internal static readonly int Tint = Shader.PropertyToID("_Tint");
        internal static readonly int[] Pairs = [Shader.PropertyToID("_Pair0"), Shader.PropertyToID("_Pair1"),
            Shader.PropertyToID("_Pair2"), Shader.PropertyToID("_Pair3")];

        private static Material PanelMaterial()
        {
            var material = new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_StationParts").Shader)
            {
                mainTexture = ContentFinder<Texture2D>.Get("Farm/SlaughterGrip")
            };
            material.SetTexture("_Doorway", ContentFinder<Texture2D>.Get("Farm/SlaughterOpen"));
            material.SetTexture("_LeftDoor", ContentFinder<Texture2D>.Get("Farm/SlaughterLeft"));
            material.SetTexture("_RightDoor", ContentFinder<Texture2D>.Get("Farm/SlaughterRight"));
            material.SetTexture("_Window", material.mainTexture);
            return material;
        }

        // The vertex height selects the moving part. Keep the original front-to-back offsets in the shader.
        internal static Mesh Build(string name, float extent, params int[] parts)
        {
            var vertices = new Vector3[parts.Length * 4];
            var triangles = new int[parts.Length * 6];
            for (int i = 0; i < parts.Length; i++)
            {
                int v = i * 4, t = i * 6;
                vertices[v] = new(-.5f, parts[i], -.5f);
                vertices[v + 1] = new(-.5f, parts[i], .5f);
                vertices[v + 2] = new(.5f, parts[i], .5f);
                vertices[v + 3] = new(.5f, parts[i], -.5f);
                triangles[t] = triangles[t + 3] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            return new Mesh
            {
                name = name, vertices = vertices, triangles = triangles,
                bounds = new Bounds(Vector3.zero, new Vector3(2 * extent, 1, 2 * extent))
            };
        }

        internal static void Draw(Material material, Mesh mesh, Vector3 center, Vector4 pose,
            Vector4 target = default, float doorHeight = 0)
        {
            Motion.SetVector(Pose, pose);
            Motion.SetVector(Target, target);
            Motion.SetFloat(DoorHeight, doorHeight);
            Graphics.DrawMesh(mesh, Matrix4x4.Translate(center),
                material, 0, null, 0, Motion);
        }
    }

    internal const float Unit = 3.15f / 292;

    internal static void Plane(Material material, Vector3 pos, float w, float h)
    {
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(w, 1, h)), material, 0);
    }

    internal static void DrawScorch(Vector3 center)
    {
        center.y += .012f;
        Plane(Parts.Scorch, center, 3.15f, 3.15f);
    }

    internal static void Spray(Vector3 center, IntVec3[] drops, ThingDef blood, int elapsed, int duration)
    {
        int burst = elapsed < FarmCycle.ImpactTick(duration, 0) ? 0 : 1;
        int remaining = FarmCycle.ImpactTick(duration, burst) - elapsed;
        if (remaining <= 0 || remaining > FarmCycle.SprayTicks) return;

        center.y = AltitudeLayer.MoteOverhead.AltitudeFor();
        var matrix = Matrix4x4.Translate(center);
        Parts.Splash.SetColor(Parts.Tint, blood.graphicData.color);
        // Send up to eight alternating destinations per draw. The actual stains
        // still use the same cell order and impact ticks in the machine.
        for (int start = burst; start < drops.Length; start += 16)
        {
            int count = System.Math.Min(8, (drops.Length - start + 1) / 2);
            for (int i = 0; i < count; i += 2)
            {
                var first = drops[start + 2 * i].ToVector3Shifted() - center;
                var second = i + 1 < count ? drops[start + 2 * i + 2].ToVector3Shifted() - center : default;
                Parts.Splash.SetVector(Parts.Pairs[i / 2], new Vector4(first.x, first.z, second.x, second.z));
            }
            Parts.Splash.SetVector(Parts.Timing, new Vector4(remaining, FarmCycle.SprayTicks, count, 0));
            Graphics.DrawMesh(Parts.Drops, matrix, Parts.Blood, 0, null, 0, Parts.Splash);
        }
    }

    internal static Vector3 CarryPosition(Vector3 start, Vector3 center, float pull)
    {
        var held = Vector3.Lerp(start, center, pull);
        held.z += Mathf.Sin(pull * Mathf.PI) * .65f;
        held.y = start.y;
        return held;
    }

    internal static bool Owns(Building_Slaughterhouse station, Pawn pawn) =>
        Owners.TryGetValue(pawn, out var owner) && owner == station;

    internal static void Draw(Building_Slaughterhouse station, Vector3 center, Pawn pawn, FarmCycle.Pose pose)
    {
        if (!Owns(station, pawn)) return;
        var armored = station as Building_ArmoredSlaughterhouse;
        var clock = new Vector4(pose.Time, pose.Closed, Unit, -1);
        float doorHeight = center.y + .012f;
        bool combined = pose.DrawDoorsWithJaws;
        if (pose.DoorVisible && !combined)
        {
            center.y = doorHeight;
            if (armored != null) ArmoredHatch.Draw(center, pawn, clock, armored.WindowEffect);
            else Parts.Draw(Parts.Panels, Parts.Doors, center, clock);
        }
        if (!pose.ArmVisible) return;

        var start = pawn.DrawPos;
        float side = start.x < center.x ? -1 : 1;
        var held = pose.Inside ? center : start;
        if (pose.Carrying)
        {
            // RenderPawnAt needs the actual world position. Pass that same point
            // to both shaders so the grip follows even a modded pawn renderer.
            held = CarryPosition(start, center, pose.Pull);
            var renderer = pawn.Drawer.renderer;
            if (pose.CarryingFullSize || renderer.BodyGraphic == null)
                renderer.RenderPawnAt(held);
            else
            {
                float drop = pose.Drop;
                var body = renderer.BodyGraphic;
                var scale = Vector3.one * (1 - drop);
                held.z -= .27f * drop;
                Graphics.DrawMesh(body.MeshAt(pawn.Rotation), Matrix4x4.TRS(held, Quaternion.identity, scale),
                    body.MatAt(pawn.Rotation, pawn), 0);
            }
        }
        var target = new Vector4(held.x - center.x, held.z - center.z, pawn.BodySize, armored != null ? 2 * side : side);
        // The middle finger closes behind the animal, the two jaws in front of it.
        center.y = start.y - .01f;
        Parts.Draw(Parts.Middle, Parts.Finger, center, clock, target);
        center.y = AltitudeLayer.MoteOverheadLow.AltitudeFor();
        Parts.Params.SetVector(Parts.Guide, target);
        Parts.Params.SetVector(Parts.Head, clock);
        Graphics.DrawMesh(Parts.Arm, Matrix4x4.Translate(center),
            Parts.Steel, 0, null, 0, Parts.Params);
        center.y += .02f;
        if (combined)
        {
            // Sort the transparent mesh at the jaws so their edges blend over
            // the animal. The shader places the doors back at hatch height.
            if (armored != null) clock.w = 0;
            Parts.Draw(armored != null ? ArmoredHatch.Pickup : Parts.Panels, Parts.Pickup, center, clock, target,
                doorHeight - center.y);
        }
        else Parts.Draw(Parts.Panels, Parts.Jaws, center, clock, target);
    }
}
