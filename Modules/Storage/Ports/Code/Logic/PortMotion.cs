using System;
using ProjectRimFactory.Common;

namespace ProjectRimFactory.Storage;

// Extents in the sprite's own coordinates. Bottom-left UV is (0, 0).
internal readonly record struct PortSilhouette(float Left, float Right, float Bottom, float Top)
{
    internal static readonly PortSilhouette Full = new(-.5f, .5f, -.5f, .5f);
    internal float Width => Right - Left;
    internal float CenterX => (Right + Left) * .5f;

    internal PortSilhouette Orient(int turns, bool flip)
    {
        var box = this;
        for (int i = 0; i < turns; ++i)
            box = new(box.Bottom, box.Top, -box.Right, -box.Left);
        return flip ? new(-box.Right, -box.Left, box.Bottom, box.Top) : box;
    }

    // A material may sample a sub-rectangle of an atlas, including reversed UVs.
    internal static PortSilhouette Measure(ReadOnlySpan<byte> rgba, int width, int height,
        float u = 0f, float v = 0f, float du = 1f, float dv = 1f, bool topDown = false)
    {
        if (width <= 0 || height <= 0 || (long)width * height > rgba.Length / 4 ||
            du == 0 || dv == 0 || !float.IsFinite(u + v + du + dv)) return Full;

        int x0 = (int)MathF.Round(MathF.Min(u, u + du) * width);
        int x1 = (int)MathF.Round(MathF.Max(u, u + du) * width);
        int y0 = (int)MathF.Round(MathF.Min(v, v + dv) * height);
        int y1 = (int)MathF.Round(MathF.Max(v, v + dv) * height);
        if (x0 < 0 || y0 < 0 || x1 > width || y1 > height || x0 >= x1 || y0 >= y1) return Full;
        int left = x1, right = x0, bottom = y1, top = y0;
        for (int y = y0; y < y1; ++y)
        {
            int row = topDown ? height - 1 - y : y;
            var pixels = rgba.Slice((row * width + x0) * 4, (x1 - x0) * 4);
            if (!SpriteRows.Edges(pixels, out int first, out int last)) continue;
            left = Math.Min(left, x0 + first);
            right = Math.Max(right, x0 + last + 1);
            bottom = Math.Min(bottom, y);
            top = Math.Max(top, y + 1);
        }

        if (left >= right) return Full;
        float xMin = (float)(left - x0) / (x1 - x0) - .5f, xMax = (float)(right - x0) / (x1 - x0) - .5f;
        float yMin = (float)(bottom - y0) / (y1 - y0) - .5f, yMax = (float)(top - y0) / (y1 - y0) - .5f;
        return new(du > 0 ? xMin : -xMax, du > 0 ? xMax : -xMin,
            dv > 0 ? yMin : -yMax, dv > 0 ? yMax : -yMin);
    }
}

// Lights and mist follow the transfer even if the cargo needs its native renderer.
internal readonly record struct PortTransfer(int Age, bool Intake, bool Powered, bool Occupied, bool Received)
{
    internal bool MatchesMode => Intake == Received;
    internal bool Moving => Powered && MatchesMode && Age is >= 0 and < PortMotion.Duration &&
        (Intake ? !Occupied : Occupied);
    internal bool CoversItem(bool hasSprite) => Occupied && Moving && hasSprite;
}

// Draw the same path backwards on intake. The front lip holds still until the cargo clears it.
internal readonly struct PortMotion
{
    internal const int Travel = 24, Duration = Travel + 16;
    internal const float Aperture = .696f, ChestWidth = .766f;
    private readonly bool chest;
    internal readonly float Scale, X, Z;
    private readonly float halfWidth, height, low, high, clearance;

    internal static int Frame(int age, bool intake) => intake ? Duration - age : age;

    internal PortMotion(int frame, PortSilhouette sprite, float width, float depth,
        float offsetX = 0f, float offsetZ = 0f, bool chest = false)
    {
        this.chest = chest;
        float initial = MathF.Min(1f, (chest ? ChestWidth : Aperture) / (sprite.Width * width));
        float front = chest ? -.154f : -.278f;
        float apex = chest ? .110f : .096f;
        float start = MathF.Min(chest ? -.385f : -.535f, (chest ? -.171f : -.294f) - initial * sprite.Top * depth);
        float growth = Ease(frame, 10, 37);
        Scale = Lerp(initial, 1f, growth);
        X = Lerp(-sprite.CenterX * width * initial, offsetX, growth);
        Z = Lerp(start, apex + offsetZ, Ease(frame, 0, Travel)) - apex * Ease(frame, Travel, Duration);
        halfWidth = width * Scale * .5f;
        height = depth * Scale;
        clearance = Ease(frame, 16, Travel);
        float bottom = Z - height * .5f;
        low = MathF.Max(bottom, Lerp(front, MathF.Min(-.508f, bottom), Ease(frame, chest ? 20 : 23, 31)));
        high = Z + height * .5f;
    }

    internal bool Visible => high > low;

    // Reference bounds for validating the native material path against RFE_PortCargo.vert.glsl.
    internal (float HalfWidth, float Height, float Low, float High, float Clearance) Geometry =>
        (halfWidth, height, low, high, clearance);

    internal (float Left, float Right, float Z, float U0, float U1, float V) Row(float fraction)
    {
        float z = Lerp(low, high, fraction);
        float relative = Math.Clamp(chest ? (-.099f - z) / .055f : (.06f - z) / .338f, 0f, 1f);
        float arc = MathF.Sqrt(1f - relative * relative);
        float chord = chest ? ChestWidth * .5f - .055f * (1f - arc) : Aperture * .5f * arc;
        float left = Lerp(Math.Clamp(-chord, X - halfWidth, X + halfWidth), X - halfWidth, clearance);
        float right = Lerp(Math.Clamp(chord, X - halfWidth, X + halfWidth), X + halfWidth, clearance);
        return (left, right, z, .5f + (left - X) / (2 * halfWidth),
            .5f + (right - X) / (2 * halfWidth), .5f + (z - Z) / height);
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static float Ease(float frame, int first, int last)
    {
        float t = Math.Clamp((frame - first) / (last - first), 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}
