using UnityEngine;
using Verse;
using Point = System.Numerics.Vector2;

namespace ProjectRimFactory.AnimalStation
{
    internal sealed class ShearArm(Thing station, Pawn pawn, int tick, Vector3 socket)
        : HarvestTool(station, pawn, tick, socket)
    {
        protected override void Render(Vector3 origin, Point delta, int age, int detached) =>
            ShearRenderer.Draw(milking: false, origin, delta, age, detached, Seed, default);
    }

    [StaticConstructorOnStartup]
    internal static class ShearRenderer
    {
        private static readonly Material Tools = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Shearing").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Farm/ShearingTools")
        };
        private static readonly Material Cup = new(DefDatabase<ShaderTypeDef>.GetNamed("RFE_Milking").Shader)
        {
            mainTexture = ContentFinder<Texture2D>.Get("Farm/MilkingCup")
        };
        private static readonly Mesh Hose = HoseMesh.Build("Milking hose", 1);
        private static readonly Mesh Arm = HoseMesh.Build("Shearing arm", 4 + 15);
        private static readonly MaterialPropertyBlock Params = new();
        private static readonly int Guide = Shader.PropertyToID("_Guide");
        private static readonly int Head = Shader.PropertyToID("_Head");
        private static readonly int Cycle = Shader.PropertyToID("_Cycle");

        internal static void Draw(bool milking, Vector3 origin, Point offset, int age, int detached, uint seed, Color liquid)
        {
            Params.SetVector(Guide, new Vector4(offset.X, offset.Y, age, detached));
            Params.SetVector(Head, new Vector4(ShearMotion.PathBits(seed), ShearMotion.ParticleBits(seed),
                ShearMotion.RetractionTicks, 0));
            if (milking) Params.SetVector(Cycle, liquid);
            Graphics.DrawMesh(milking ? Hose : Arm, Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one),
                milking ? Cup : Tools, 0, null, 0, Params);
        }
    }

    internal static class HoseMesh
    {
        // One draw per hose. UV.x is zero for the tube and 1..sprites for attachments.
        internal static Mesh Build(string name, int sprites, float extent = 12)
        {
            const int spans = 64, strip = 2 * (spans + 1);
            var vertices = new Vector3[strip + 4 * sprites];
            var parts = new Vector2[vertices.Length];
            var triangles = new int[6 * (spans + sprites)];
            for (int i = 0; i < strip; i++)
                vertices[i] = new Vector3((i / 2) / (float)spans, 0, (i % 2) * 2 - 1);
            for (int i = 0; i < 4 * sprites; i++)
            {
                vertices[strip + i] = new Vector3((i % 2) * 2 - 1, 0, (i / 2 % 2) * 2 - 1);
                parts[strip + i] = new Vector2(1 + i / 4, 0);
            }
            for (int i = 0; i < spans + sprites; i++)
            {
                int k = i < spans ? 2 * i : strip + 4 * (i - spans);
                int n = 6 * i;
                triangles[n] = k;
                triangles[n + 1] = triangles[n + 3] = k + 1;
                triangles[n + 2] = triangles[n + 5] = k + 2;
                triangles[n + 4] = k + 3;
            }
            return new Mesh
            {
                name = name,
                vertices = vertices, uv = parts, triangles = triangles,
                bounds = new Bounds(Vector3.zero, new Vector3(2 * extent, 1, 2 * extent))
            };
        }
    }
}
