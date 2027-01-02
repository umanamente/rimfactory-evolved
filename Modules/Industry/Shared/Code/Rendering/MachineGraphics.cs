using System;
using System.Runtime.CompilerServices;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Industry.Machines
{
    [StaticConstructorOnStartup]
    internal static class MachineGraphics
    {
        private static readonly Shader Program = DefDatabase<ShaderTypeDef>.GetNamed("RFE_Industry").Shader;
        private static readonly MaterialPropertyBlock Data = new();
        private static readonly ConditionalWeakTable<Texture, Material> Materials = new();
        private static readonly int Region = Shader.PropertyToID("_Region");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Surface = Shader.PropertyToID("_Surface");
        internal static readonly Material White = Get(BaseContent.WhiteTex),
            Blocks = Load("Blocks"), Rotors = Load("Rotors"), Sparks = Load("Sparks"), Recycle = Load("Recycle"),
            Haze = Load("Haze"), Unknown = Load("Unknown"), RefineryCycle = Load("RefineryCycle"), PartsGear = Load("PartsGear");

        private static Material Load(string name) => Get(ContentFinder<Texture2D>.Get("Industry/Machines/" + name));
        internal static Material Get(Texture texture) =>
            Materials.GetValue(texture, static key => new Material(Program) { mainTexture = key });

        // Each model uses a 300-unit square, independent of its map footprint.
        internal readonly struct Canvas(Vector3 center, float unitsPerCell, float tilt = 0)
        {
            // The same slope as GraphicData.addTopAltitudeBias: a model covers the lower edge of the one behind it.
            internal static Canvas Biased(Vector3 center, float unitsPerCell) =>
                new(center + Vector3.down * .034f, unitsPerCell, 2);

            internal Matrix4x4 Model => Matrix4x4.TRS(center + Vector3.up * .036f, Quaternion.identity,
                new Vector3(1 / unitsPerCell, 1, 1 / unitsPerCell));

            internal Vector3 Position(Vector2 point, int layer) => center + new Vector3(
                (point.x - 150) / unitsPerCell, .036f + .006f * layer, (150 - point.y) / unitsPerCell);

            internal void Draw(Material mat, float x, float y, float width, float height, int layer,
                Color? tint = null, Vector4 surface = default, Vector4? region = null, float angle = 0)
            {
                if (width <= 0 || height <= 0 || mat == null) return;
                Vector3 pos = Position(new Vector2(x + width * .5f, y + height * .5f), layer);
                var rotation = angle == 0 ? Quaternion.identity : Quaternion.AngleAxis(angle, Vector3.up);
                if (tilt != 0)
                {
                    var slope = Quaternion.AngleAxis(-tilt, Vector3.right);
                    pos = center + slope * (pos - center);
                    rotation = slope * rotation;
                }
                var matrix = Matrix4x4.TRS(pos, rotation, new Vector3(width / unitsPerCell, 1, height / unitsPerCell));
                Data.SetVector(Region, region ?? new Vector4(0, 0, 1, 1));
                Data.SetVector(Tint, tint ?? Color.white);
                Data.SetVector(Surface, surface);
                Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0, null, 0, Data);
            }

            internal void Bar(float progress, bool titled, bool tiny)
            {
                Draw(White, tiny ? 66 : 122, titled ? 250 : 229, tiny ? 168 : 113,
                    titled ? 8 : 16, 9, surface: new Vector4(progress, 0, 0, 4));
            }
        }
    }

    // Scan each source texture only once. The resulting bounds exclude the
    // transparent margin that varies widely among modded pieces of art.
    internal sealed class PrintImage
    {
        private static readonly ConditionalWeakTable<Texture2D, PrintImage> Images = new();
        internal static PrintImage For(Texture2D t)
        {
            if (t == null || t == BaseContent.BadTex) return null;
            return Images.GetValue(t, static key => new PrintImage(key));
        }

        private readonly Material material;
        private readonly Vector4 bounds;
        private readonly float ratio;
        private readonly Vector2[] rows;

        private PrintImage(Texture2D t)
        {
            material = MachineGraphics.Get(t);
            int w = t.width, h = t.height;
            bounds = new Vector4(0, 0, 1, 1);
            ratio = w / (float)h;
            if (w is <= 0 or > 2048 || h is <= 0 or > 2048 || !t.isReadable) return;
            var pixels = TexturePixels.Read(t, 0, out bool topDown);
            if (pixels.Length / 4 < w * h) return;
            int left = w, right = -1, bottom = h, top = -1;
            var spans = new Vector2[h];
            for (int y = 0; y < h; y++)
            {
                int row = topDown ? h - 1 - y : y;
                if (!SpriteRows.Edges(pixels.Slice(row * w * 4, w * 4), out int first, out int last)) continue;
                spans[y] = new Vector2(first, last + 1);
                left = Math.Min(first, left);
                right = Math.Max(last, right);
                bottom = Math.Min(y, bottom);
                top = y;
            }
            if (right < left) return;
            int width = right - left + 1, height = top - bottom + 1;
            bounds = new Vector4(left / (float)w, (h - top - 1) / (float)h, width / (float)w, height / (float)h);
            ratio = width / (float)height;
            rows = new Vector2[height];
            float mid = left + width * .5f;
            for (int i = 0; i < height; i++)
            {
                var span = spans[bottom + i];
                if (span.y > 0) rows[i] = new Vector2(span.x - mid, span.y - mid) / Math.Max(width, height);
            }
        }

        internal Vector2 NozzleSpan(float fraction)
        {
            if (rows == null) return new Vector2(-.325f, .325f);
            return rows[Math.Clamp((int)(fraction * rows.Length), 0, rows.Length - 1)];
        }

        internal float Height(float size) => size / Math.Max(1, ratio);

        internal void Draw(MachineGraphics.Canvas canvas, Color color, float x, float bottom,
            float size, float fraction, int layer)
        {
            float h = Height(size), w = h * ratio;
            var uv = bounds;
            uv.y += (1 - fraction) * uv.w;
            uv.w *= fraction;
            canvas.Draw(material, x - w * .5f, bottom - h * fraction, w, h * fraction, layer, color, region: uv);
        }
    }
}
