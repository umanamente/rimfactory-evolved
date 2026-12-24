using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.Drills;

// Materials and meshes live for the lifetime of the loaded content, never per building.
[StaticConstructorOnStartup]
internal sealed class DrillArt
{
    internal readonly Vector2 Size;
    internal readonly float Offset;
    internal readonly int ChipCount, LightCount;
    internal readonly Material Housing, Tool, Chips, Lights;
    internal readonly Mesh Geometry;
    internal static readonly Mesh Particle = MakeMesh("RFE.Drill.Particle",
        [new(-1.75f, -1.01f, 0), new(1.75f, -1.01f, 0), new(0, 2.02f, 0)], [0, 1, 2]);
    private static readonly Mesh Quad = MakeMesh("RFE.Drill.Window",
        [Vector3.zero, new(1, 0, 0), new(1, 1, 0), new(0, 1, 0)], [0, 1, 2, 0, 2, 3]);

    private static readonly DrillArt[] Models =
    [
        new(DrillModel.AugerMkI, "Drill", new Vector2(2f, 2f), 0, 44, 3),
        new(DrillModel.PulseMkI, "DeepQuarry", new Vector2(2.196f, 2.196f), .069f, 26, 3),
        new(DrillModel.PulseMkII, "DrillT32", new Vector2(3f, 3.12f), .08f, 32, 6),
        new(DrillModel.Plasma, "DrillT3", new Vector2(3f, 3.12f), .08f, 24, 12)
    ];

    internal static DrillArt For(DrillModel model) => Models[(int)model];

    private DrillArt(DrillModel model, string path, Vector2 size, float offset, int chips, int lights)
    {
        Size = size;
        Offset = offset;
        ChipCount = chips;
        LightCount = lights;
        Geometry = model == DrillModel.AugerMkI ? ReadAuger() : Quad;
        Housing = MaterialPool.MatFrom(ContentFinder<Texture2D>.Get("Industry/" + path),
            ShaderDatabase.Cutout, Color.white);
        Tool = Pass("Tool", model is DrillModel.PulseMkI or DrillModel.PulseMkII);
        Chips = Pass("Chips", false);
        Lights = Pass("Lights", true);

        Material Pass(string name, bool textured)
        {
            var shader = DefDatabase<ShaderTypeDef>.GetNamed("RFE_Drill" + model + name).Shader;
            var material = new Material(shader) { enableInstancing = true };
            if (textured) material.mainTexture = ContentFinder<Texture2D>.Get("Industry/Drills/" + model + name);
            return material;
        }
    }

    private static Mesh MakeMesh(string name, Vector3[] vertices, int[] indices, Color32[] normals = null)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices.ToList());
        if (normals != null) mesh.SetColors(normals.ToList());
        mesh.SetTriangles(indices.ToList(), 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3.3f);
        return mesh;
    }

    private static Mesh ReadAuger()
    {
        using var stream = typeof(DrillArt).Assembly.GetManifestResourceStream("RFE.AugerMkI.mesh");
        using var reader = new BinaryReader(stream!);
        int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
        var positions = new Vector3[vertices];
        var colors = new Color32[vertices];
        var triangles = new int[indices];
        byte Normal() => (byte)Math.Clamp(Mathf.RoundToInt((reader.ReadSingle() + 1) * 127.5f), 0, 255);
        for (int i = 0; i < vertices; i++)
        {
            positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            colors[i] = new Color32(Normal(), Normal(), Normal(), (byte)reader.ReadSingle());
        }
        for (int i = 0; i < indices; i++) triangles[i] = reader.ReadUInt16();
        return MakeMesh("RFE.Drill.Auger", positions, triangles, colors);
    }
}
