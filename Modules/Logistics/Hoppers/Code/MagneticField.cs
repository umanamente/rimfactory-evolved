using System.Runtime.CompilerServices;
using ProjectRimFactory.Storage;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

// Shared, fixed geometry. Only the event payload changes between pickups.
internal struct MagneticField
{
    private Material material;
    private MaterialPropertyBlock parameters;
    internal bool Prepared => material != null;
    internal void Clear() => material = null;

    internal readonly void Draw(Vector3 center)
    {
        TransitDisplay.PublishClock();
        center.y = AltitudeLayer.ItemImportant.AltitudeFor(3);
        Graphics.DrawMesh(Effect.Mesh, Matrix4x4.TRS(center, Quaternion.identity, Vector3.one),
            material, 0, null, 0, parameters);
    }

    internal bool Prepare(Thing received, Rot4 facing, Vector3 source, Vector4 motion,
        Vector4 beltCargo = default, Vector4 output = default)
    {
        var sprite = PortSprite.Capture(received);
        var mat = sprite.Material;
        // Keep native rendering for corpses and custom materials. They still get the field.
        bool drawCargo = mat != null && (mat.shader == ShaderDatabase.Cutout || mat.shader == ShaderDatabase.Transparent)
            && mat.mainTextureOffset == Vector2.zero && mat.mainTextureScale == Vector2.one;
        // A held harvest is no longer on the map. Use its icon for nonstandard graphics.
        var fallback = !drawCargo && output.w > 0 ? received.def.uiIcon : null;
        bool icon = fallback != null && fallback != BaseContent.BadTex;
        material = Effect.Materials.GetValue(drawCargo ? mat.mainTexture : icon ? fallback : BaseContent.WhiteTex,
            static texture => new Material(DefDatabase<ShaderTypeDef>.GetNamed("RFE_MagneticHopper").Shader)
            {
                mainTexture = texture
            });
        parameters ??= new MaterialPropertyBlock();
        parameters.SetVector(Effect.Start, motion);
        parameters.SetVector(Effect.Source, new Vector4(source.x, source.z, sprite.Offset.x, sprite.Offset.z));
        parameters.SetVector(Effect.BeltCargo, beltCargo);
        parameters.SetVector(Effect.Output, output);
        var size = drawCargo ? sprite.Size : icon ? Vector2.one : Vector2.zero;
        parameters.SetVector(Effect.Shape, new Vector4(sprite.Flip ? -size.x : size.x, size.y,
            drawCargo ? sprite.Turns : 0, facing.AsInt));
        parameters.SetColor(Effect.Tint, drawCargo ? mat.color : icon ? received.def.uiIconColor : Color.white);
        return drawCargo;
    }

    private static class Effect
    {
        internal static readonly ConditionalWeakTable<Texture, Material> Materials = new();
        internal static readonly int Start = Shader.PropertyToID("_PickupStart");
        internal static readonly int Output = Shader.PropertyToID("_FieldExit");
        internal static readonly int Source = Shader.PropertyToID("_PickupSource");
        internal static readonly int BeltCargo = Shader.PropertyToID("_BeltCargo");
        internal static readonly int Shape = Shader.PropertyToID("_PickupShape");
        internal static readonly int Tint = Shader.PropertyToID("_PickupTint");
        internal static readonly Mesh Mesh = CreateMesh();

        // A single fixed mesh for every hopper. Vertex Y identifies the pad, three waves and cargo.
        private static Mesh CreateMesh()
        {
            var points = new Vector3[20];
            var indices = new int[30];
            for (int i = 0; i < 5; i++)
            {
                int p = 4 * i, t = 6 * i;
                points[p] = new(-.5f, i, -.5f);
                points[p + 1] = new(.5f, i, -.5f);
                points[p + 2] = new(-.5f, i, .5f);
                points[p + 3] = new(.5f, i, .5f);
                indices[t] = indices[t + 3] = p;
                indices[t + 1] = p + 2;
                indices[t + 2] = indices[t + 4] = p + 3;
                indices[t + 5] = p + 1;
            }
            var mesh = new Mesh { name = "RFE magnetic pickup" };
            mesh.SetVertices(points);
            mesh.SetTriangles(indices, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(24f, 1f, 24f));
            return mesh;
        }
    }
}
