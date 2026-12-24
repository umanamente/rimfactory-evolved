using System.Collections.Generic;
using UnityEngine;
using UnityStubs.Gui;
using Verse;

namespace ProjectRimFactory.Common;

// A caption attached to the glass must participate in map depth testing.
// The game owns the atlas. A repack can move even previously cached glyphs.
internal sealed class MapDisplayText
{
    // Map draws run on the main thread. Mesh uploads copy these scratch buffers.
    private static readonly List<Vector3> Vertices = new();
    private static readonly List<Vector2> UVs = new();
    private static readonly List<Vector4> GlyphBounds = new();
    private static readonly List<int> Indices = new();
    private Mesh mesh;
    private Material material;
    private string text;
    private int fontIndex, atlasVersion;
    private float em;

    internal void Draw(Vector3 center, Vector2 area, string value, Font font, float fontSize)
    {
        var backend = TextMeshProBackend.Current;
        if (backend == null || string.IsNullOrEmpty(value) || fontSize <= 0) return;
        int index = font.GameFontIndex;
        if (mesh == null || text != value || fontIndex != index || atlasVersion != backend.AtlasVersion)
        {
            if (!Build(backend, index, value)) return;
            text = value;
            fontIndex = index;
            atlasVersion = backend.AtlasVersion;
        }

        var bounds = mesh.bounds;
        float scale = Mathf.Min(fontSize / em, Mathf.Min(area.x / bounds.size.x, area.y / bounds.size.z));
        var transform = Matrix4x4.TRS(center - bounds.center * scale, Quaternion.identity, Vector3.one * scale);
        Graphics.DrawMesh(mesh, transform, material, 0);
    }

    private bool Build(ITextMeshProBackend backend, int index, string value)
    {
        if (!backend.TryGetFontMetrics(index, out var metrics) || metrics.bakedPixelSize <= 0) return false;
        var atlas = backend.GetAtlasTexture(index);
        if (atlas == null) return false;
        if (material == null || material.mainTexture != atlas)
            material = MaterialPool.MatFrom(atlas, DefDatabase<ShaderTypeDef>.GetNamed("RFE_DisplayText").Shader, Color.white);
        em = metrics.bakedPixelSize;
        Vertices.Clear();
        UVs.Clear();
        GlyphBounds.Clear();
        Indices.Clear();
        float x = 0, y = 0;
        int start = 0;
        foreach (char c in value)
        {
            if (c == '\n')
            {
                CenterLine(start, x);
                start = Vertices.Count;
                x = 0;
                y -= metrics.lineHeight;
                continue;
            }
            // Size-specific GUI glyphs use a different atlas layout.
            if (!backend.TryGetGlyph(index, c, out var g) && !backend.TryGetGlyph(index, '?', out g)) continue;
            if (g.visible)
            {
                int n = Vertices.Count;
                Vertices.Add(new Vector3(x + g.x0, 0, y - g.y0));
                Vertices.Add(new Vector3(x + g.x1, 0, y - g.y0));
                Vertices.Add(new Vector3(x + g.x1, 0, y - g.y1));
                Vertices.Add(new Vector3(x + g.x0, 0, y - g.y1));
                // The display shader consumes the atlas coordinates directly.
                UVs.Add(new Vector2(g.u0, g.v0));
                UVs.Add(new Vector2(g.u1, g.v0));
                UVs.Add(new Vector2(g.u1, g.v1));
                UVs.Add(new Vector2(g.u0, g.v1));
                var bounds = new Vector4(g.u0, g.v0, g.u1, g.v1);
                for (int i = 0; i < 4; i++) GlyphBounds.Add(bounds);
                Indices.Add(n); Indices.Add(n + 1); Indices.Add(n + 2);
                Indices.Add(n); Indices.Add(n + 2); Indices.Add(n + 3);
            }
            x += g.advanceX;
        }
        if (Vertices.Count == 0) return false;
        if (start > 0) CenterLine(start, x);
        mesh ??= new Mesh { name = "RFE display text" };
        mesh.Clear();
        mesh.SetVertices(Vertices);
        mesh.SetUVs(0, UVs);
        mesh.SetUVs(1, GlyphBounds);
        mesh.SetTriangles(Indices, 0);
        return true;
    }

    private static void CenterLine(int start, float width)
    {
        for (int i = start; i < Vertices.Count; i++)
            Vertices[i] -= Vector3.right * (width * .5f);
    }

    internal void Release()
    {
        if (mesh != null) Object.Destroy(mesh);
        mesh = null;
    }
}
