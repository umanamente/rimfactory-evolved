using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common;

// Static map geometry. The GPU projects each silhouette and moves the dust around unique prints.
public sealed class Graphic_Memorial : Graphic_Single
{
    private const int Segments = 24;
    private static readonly Vector2[] Round = Outline(false);
    private static readonly Vector2[] Slab = Outline(true);

    private float baseWidth;
    private bool stele;
    private Material shadow;
    private Material dust;
    private Vector2[] dustCorners;
    private int design;
    private Color32[] height;
    internal float PreviewScale { get; private set; }
    internal float PreviewOffset { get; private set; }
    private Material preview;

    // The art tab, letters and collection share the map's mask and finish parameters.
    internal Material PreviewMaterial
    {
        get
        {
            if (preview == null && ShaderDatabase.TryGetUIShader(MatSingle.shader, out var shader) &&
                MaterialPool.TryGetRequestForMat(MatSingle, out var request))
            {
                request.shader = shader;
                preview = MaterialPool.MatFrom(request);
            }
            return preview;
        }
    }

    internal void DrawPreview(Rect area, bool silhouette = false)
    {
        float size = Mathf.Min(area.width, area.height);
        var picture = new Rect(area.center.x - size / 2f,
            area.center.y - size / 2f - size * PreviewOffset * PreviewScale, size, size);
        var previous = GUI.color;
        var material = silhouette ? null : PreviewMaterial;
        GUI.color = silhouette ? new Color(.28f, .30f, .32f) : material == null ? Color : Color.white;
        Widgets.DrawTextureFitted(picture, MatSingle.mainTexture, PreviewScale, material);
        GUI.color = previous;
    }

    public override void Init(GraphicRequest req)
    {
        base.Init(req);
        // The sprites have different transparent margins. Width is in cells, offset in texture units.
        (baseWidth, PreviewScale, PreviewOffset) = path switch
        {
            "RFE/Memorial/Printer"         => (.98f, 1.10f, .010f),
            "RFE/Memorial/InfinityBelt"    => (.88f, 1.31f, .105f),
            "RFE/Memorial/Handover"        => (1.04f, 1.24f, .119f),
            "RFE/Memorial/SharedPlan"      => (1.04f, 1.21f, .077f),
            "RFE/Memorial/Pegasus"         => (.80f, 1.09f, 0f),
            "RFE/Memorial/AncientConveyor" => (1.96f, 1.21f, .027f),
            "RFE/Memorial/PegasusWing"     => (2.74f, 1.15f, 0f),
            "RFE/Memorial/Splitter"        => (1.86f, 1.29f, .047f),
            _ => (1f, 1f, 0f)
        };
        stele = drawSize.x > 2f;
        if (data?.shaderType?.defName == "RFE_MemorialFinish" && mat.HasProperty("_Design"))
            design = Mathf.RoundToInt(mat.GetFloat("_Design"));
    }

    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo) =>
        newShader == Shader && data?.ignoreThingDrawColor == true ? this :
            GraphicDatabase.Get<Graphic_Memorial>(path, newShader, drawSize, newColor, newColorTwo, data);

    public override void Print(SectionLayer layer, Thing thing, float extraRotation)
    {
        base.Print(layer, thing, extraRotation);
        if (layer is not SectionLayer_ThingsGeneral || thing is not Building || !thing.Spawned) return;
        TallTop.Print(layer, thing, this);

        Vector3 origin = thing.TrueCenter() + DrawOffset(thing.Rotation);
        if (design > 0) PrintDust(layer, origin);
        if (!DebugViewSettings.drawShadows || thing.Map.Biome.disableShadows) return;

        float depth = baseWidth * (stele ? .16f : .135f);
        origin.z += (stele ? -.39f : -.41f) * drawSize.y + depth * .78f;
        origin.y = AltitudeLayer.Shadows.AltitudeFor();
        PrintContact(layer.GetSubMesh(MatBases.EdgeShadow), origin, depth);

        if (thing.Position.Roofed(thing.Map)) return;
        if (shadow == null)
        {
            var shader = DefDatabase<ShaderTypeDef>.GetNamed("RFE_MemorialShadow").Shader;
            shadow = MaterialPool.MatFrom((Texture2D)MatSingle.mainTexture, shader, Color.white);
            var v = new Color32(255, 255, 255, (byte)(255f * drawSize.y * (stele ? .174f : .212f)));
            height = [v, v, v, v];
        }

        origin.z -= depth * .35f;
        origin.y = 0f;
        Printer_Plane.PrintPlane(layer, origin, new Vector2(drawSize.x, .001f), shadow,
            colors: height, topVerticesAltitudeBias: 0f);
    }

    // Bake one batch of quads into the section. No per-tick particle state or draw callbacks.
    private void PrintDust(SectionLayer layer, Vector3 origin)
    {
        if (dust == null)
        {
            var shader = DefDatabase<ShaderTypeDef>.GetNamed("RFE_MemorialDust").Shader;
            dust = MaterialPool.MatFrom((Texture2D)MatSingle.mainTexture, shader, Color.white);
            dustCorners = [new(-drawSize.x, -drawSize.y), new(-drawSize.x, drawSize.y),
                           new(drawSize.x, drawSize.y), new(drawSize.x, -drawSize.y)];
        }
        origin.y = TallTop.Altitude + .02f;
        for (int i = 0; i < 12; i++)
            Printer_Plane.PrintPlane(layer, origin, drawSize, dust, uvs: dustCorners,
                topVerticesAltitudeBias: 0f, uvzPayload: design * 32 + i);
    }

    private static Vector2[] Outline(bool rectangular)
    {
        var points = new Vector2[Segments];
        for (int i = 0; i < Segments; ++i)
        {
            float angle = i * 2f * Mathf.PI / Segments;
            float x = Mathf.Sin(angle), z = Mathf.Cos(angle);
            points[i] = rectangular ? new Vector2(Corner(x), Corner(z)) : new Vector2(x, z);
        }
        return points;

        static float Corner(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), .52f);
    }

    // A soft contact shadow follows the pedestal, even under a roof.
    private void PrintContact(LayerSubMesh mesh, Vector3 center, float depth)
    {
        var outline = stele ? Slab : Round;
        float radius = baseWidth * .5f, feather = stele ? .23f : .135f;
        int root = mesh.verts.Count;
        mesh.verts.Add(center);
        mesh.colors.Add(new Color32(135, 135, 135, 255));
        for (int i = 0; i < Segments; ++i)
        {
            Vector2 p = outline[i];
            mesh.verts.Add(center + new Vector3(radius * p.x, 0f, depth * p.y));
            mesh.colors.Add(new Color32(175, 175, 175, 255));
            mesh.verts.Add(center + new Vector3((radius + feather) * p.x, 0f, (depth + feather) * p.y));
            mesh.colors.Add(new Color32(255, 255, 255, 255));
            int vertex = root + 1 + i * 2;
            int next = root + 1 + ((i + 1) % Segments) * 2;
            Triangle(root, vertex, next);
            Triangle(vertex, vertex + 1, next + 1);
            Triangle(next + 1, next, vertex);
        }

        void Triangle(int a, int b, int c)
        {
            mesh.tris.Add(a);
            mesh.tris.Add(b);
            mesh.tris.Add(c);
        }
    }
}
