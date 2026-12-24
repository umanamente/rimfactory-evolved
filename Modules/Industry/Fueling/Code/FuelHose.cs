using System.IO;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry;

[StaticConstructorOnStartup]
internal static class FuelHose
{
    // Finish both pulses before the next rare tick. Only the overlay is dynamic.
    internal const int Duration = 240;
    private static readonly Mesh[] Hoses = Load();
    private static readonly Material Liquid = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_FuelHose").Shader);
    private static readonly MaterialPropertyBlock Properties = new();
    private static readonly int Cycle = Shader.PropertyToID("_Cycle");

    internal static void Draw(Vector3 position, Rot4 rotation, int age)
    {
        position.y += .036f;
        Properties.SetVector(Cycle, new Vector4((float)age / Duration, 0, 0, 0));
        Graphics.DrawMesh(Hoses[rotation.AsInt], Matrix4x4.TRS(position, Quaternion.identity, Vector3.one),
            Liquid, 0, null, 0, Properties);
    }

    // Paired vertices exported with the sprites, in Rot4 order. UV.x is the fraction
    // travelled around the projected hose, UV.y runs across its width.
    private static Mesh[] Load()
    {
        using var stream = typeof(FuelHose).Assembly.GetManifestResourceStream("RFE.FuelHose.mesh");
        using var reader = new BinaryReader(stream!);
        var hoses = new Mesh[4];
        int count = (int)stream.Length / (hoses.Length * 3 * sizeof(float));
        var triangles = new int[(count / 2 - 1) * 6];
        for (int i = 0, j = 0; i < count - 2; i += 2)
        {
            triangles[j++] = i;
            triangles[j++] = i + 1;
            triangles[j++] = i + 2;
            triangles[j++] = i + 2;
            triangles[j++] = i + 1;
            triangles[j++] = i + 3;
        }
        for (int direction = 0; direction < hoses.Length; direction++)
        {
            var positions = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(reader.ReadSingle(), 0, reader.ReadSingle());
                uv[i] = new Vector2(reader.ReadSingle(), i % 2);
            }
            hoses[direction] = new Mesh
            {
                name = "RFE fuel hose " + direction, vertices = positions, uv = uv, triangles = triangles,
                bounds = new Bounds(Vector3.zero, new Vector3(1.4f, 1, 1.4f))
            };
        }
        return hoses;
    }
}
