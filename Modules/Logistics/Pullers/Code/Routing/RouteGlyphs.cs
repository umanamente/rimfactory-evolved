using System;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

// Draw small UI glyphs in one pass so diagonal strokes remain legible at normal UI scale.
[StaticConstructorOnStartup]
internal static class RouteGlyphs
{
    internal static readonly Texture2D[] Arrows = MakeArrows();
    internal static readonly Texture2D Star = Mask((x, y) =>
    {
        const float sector = (float)Math.PI * .4f;
        float theta = Math.Abs((float)Math.Atan2(x, -y));
        float t = Math.Abs(theta - sector * (float)Math.Round(theta / sector));
        return Math.Sqrt(x * x + y * y) * (Math.Cos(t) + 2.13f * Math.Sin(t)) < 1;
    });
    internal static readonly Texture2D Ring = Mask((x, y) => x * x + y * y is > .27f and < .99f);
    internal static readonly Texture2D Disk = Mask((x, y) => x * x + y * y < .99f);
    internal static readonly Texture2D Disabled = Mask((x, y) => Math.Abs(x + y) < .13f && Math.Abs(x - y) < 1.65f,
        new Color32(255, 132, 104, 255));
    internal static readonly Texture2D Base = ContentFinder<Texture2D>.Get("Storage/IO_Port");
    internal static readonly Texture2D Outlet = ContentFinder<Texture2D>.Get("Storage/PortOutlet");
    internal static readonly Texture2D Intake = ContentFinder<Texture2D>.Get("Storage/PortIntake");
    internal static readonly Texture2D OutMark = ContentFinder<Texture2D>.Get("Storage/PortOutMark");
    internal static readonly Texture2D InMark = ContentFinder<Texture2D>.Get("Storage/PortInMark");

    private static Texture2D[] MakeArrows()
    {
        static bool Shape(float x, float y) => (x > -.95f && x < .63f && Math.Abs(y) < .17f) ||
            (Math.Abs(y) < .8f && x + Math.Abs(y) is > .51f and < 1f && x > -.18f);
        return [Mask((x, y) => Shape(-y, x)), Mask(Shape), Mask((x, y) => Shape(y, x)), Mask((x, y) => Shape(-x, y))];
    }
    private static Texture2D Mask(Func<float, float, bool> shape, Color32? tint = null)
    {
        const int n = 64;
        Color32 color = tint ?? new Color32(255, 255, 255, 255);
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true);
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int alpha = 0;
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 4; j++)
                        if (shape((x + (i + .5f) / 4) * 2 / n - 1, 1 - (y + (j + .5f) / 4) * 2 / n)) alpha++;
                pixels[y * n + x] = new Color32(color.r, color.g, color.b, (byte)(alpha * color.a / 16));
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }
}
