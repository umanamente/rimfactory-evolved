using System;

namespace ProjectRimFactory.Storage;

// Art tuning shared by both refrigerator integrations. Never serialized into player saves.
internal sealed partial class PortCooling(int frostAmount, int mistAmount, bool frost = true, bool mist = true,
    int restingMistAmount = 80)
{
    internal static readonly PortCooling Chest = new(frostAmount: 55, mistAmount: 53, restingMistAmount: 80);

    internal readonly bool Frost = frost, Mist = mist;
    internal readonly int FrostAmount = Math.Clamp(frostAmount, 0, 100);
    internal readonly int MistAmount = Math.Clamp(mistAmount, 0, 100);

    internal readonly float RestingMist = Math.Clamp(restingMistAmount, 0, 100) * .01f;

    // Match the layout of the shared PortBillows sheet. Offset adjacent chests without storing any state.
    internal const int Columns = 16, Rows = 10, Frames = Columns * Rows;
    internal bool ShowBillows(PortTransfer transfer) =>
        Mist && RestingMist > 0 && (transfer.Moving
            ? transfer.Intake && transfer.Age < 12
            : transfer.Occupied && (transfer.Intake || transfer.Age > PortMotion.Duration));

    internal float FrostOpacity(int frame) =>
        Frost ? FrostAmount * .01f * IcePattern.Smooth((frame - 1) / 9f) : 0f;
}

// Generated once per sprite, without using game RNG or changing the source texture.
internal static class IcePattern
{
    internal const string Kernel = "RFE_PortFrost.comp.glsl";
    internal const int MaxSide = 128;

    internal static bool CanCompute(int width, int height, float u, float v, float scaleX, float scaleY) =>
        width is > 0 and <= MaxSide && height is > 0 and <= MaxSide &&
        u == 0 && v == 0 && scaleX == 1 && scaleY == 1;

    internal static float Smooth(float value)
    {
        float t = Math.Clamp(value, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    internal static float Hash(int x, int y)
    {
        unchecked
        {
            uint k = (uint)(7919 * x + 671481 * y + 3113);
            k ^= k >> 16;
            k *= 0x7feb352d;
            k ^= k >> 15;
            k *= 0x846ca68b;
            k ^= k >> 16;
            return (k & 65535) / 65535f;
        }
    }

    internal static float Noise(float x, float y)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y);
        float u = Smooth(x - i), v = Smooth(y - j);
        return (Hash(i, j) * (1 - u) + Hash(i + 1, j) * u) * (1 - v) +
            (Hash(i, j + 1) * (1 - u) + Hash(i + 1, j + 1) * u) * v;
    }

    // Approximate the distance to the nearest transparent pixel with two passes.
    internal static bool Frost(ReadOnlySpan<byte> alpha, int w, int h, Span<byte> rgba)
    {
        if (w <= 0 || h <= 0 || (long)w * h > Math.Min(alpha.Length, rgba.Length / 4)) return false;
        rgba.Clear();
        var distance = new float[w * h];
        int left = w, right = 0, top = 0, bottom = h;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (alpha[y * w + x] < 100) continue;
            left = Math.Min(x, left);
            right = Math.Max(right, x);
            bottom = Math.Min(bottom, y);
            top = Math.Max(top, y);
            distance[y * w + x] = Math.Min(Math.Min(x + 1, w - x), Math.Min(y + 1, h - y));
        }
        if (left > right) return false;

        float At(int x, int y) => x >= 0 && x < w && y >= 0 && y < h ? distance[y * w + x] : 0;
        for (int direction = 1; direction >= -1; direction -= 2)
        {
            for (int y = direction > 0 ? bottom : top; y >= bottom && y <= top; y += direction)
            for (int x = direction > 0 ? left : right; x >= left && x <= right; x += direction)
            {
                int i = y * w + x;
                float across = 1 + MathF.Min(At(x - direction, y), At(x, y - direction));
                float diagonal = 1.414f + MathF.Min(At(x - direction, y - direction), At(x + direction, y - direction));
                distance[i] = MathF.Min(distance[i], MathF.Min(across, diagonal));
            }
        }

        for (int y = bottom; y <= top; y++)
        for (int x = left; x <= right; x++)
        {
            int k = y * w + x;
            if (distance[k] <= 0) continue;
            float u = (x - left) / (float)(right + 1 - left);
            float v = (y - bottom) / (float)(top + 1 - bottom);
            float side = MathF.Abs(2 * u - 1);
            float d = (distance[k] - .5f) / w;
            float grain = Hash(x, y);
            float broken = .45f * Noise(u * 8 + 1, v * 6 + 1) + .30f * Noise(u * 22, v * 19) + .25f * grain;
            float coverage = MathF.Min(1, Smooth((v - .38f) * 2.4f) + .5f * Smooth((side - .68f) * 4));
            float depth = (.017f + .124f * Smooth((broken - .23f) * 2.3f)) * coverage;
            float crust = Smooth((depth - d + .019f) * 31f);
            float glaze = Smooth((.14f - d) * 6f) * coverage;
            float a = (crust * (.58f + .38f * grain) + .23f * glaze) * (.44f + .56f * Smooth(d * 65));
            a += .1f * Smooth((.38f - v) * 2.6f);
            float highlight = MathF.Min(1f, .14f + crust * .60f + grain * .34f);
            rgba[4 * k] = (byte)(255 * (.31f + .63f * highlight));
            rgba[4 * k + 1] = (byte)(255 * (.80f + .19f * highlight));
            rgba[4 * k + 2] = 255;
            rgba[4 * k + 3] = (byte)(MathF.Min(a, 1f) * alpha[k]);
        }
        return true;
    }
}
