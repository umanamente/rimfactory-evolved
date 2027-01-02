using System;
using System.Runtime.InteropServices;

namespace ProjectRimFactory.Common;

internal static class SpriteRows
{
    // The sprite of the building behind may hang this far over the common edge.
    internal const float Seam = .3f;

    // The part of the sprite that lies behind the back edge of the building, with the seam.
    internal static float Share(float center, float height, float edge) =>
        center + height / 2 <= edge ? 0 : Math.Clamp((center + height / 2 - edge + Seam) / height, 0, 1);

    // Both port fitting and printer travel use alpha >= 32. Skip the interior of opaque rows.
    internal static bool Edges(ReadOnlySpan<byte> rgba, out int first, out int last)
    {
        if (BitConverter.IsLittleEndian)
        {
            var pixels = MemoryMarshal.Cast<byte, uint>(rgba);
            const uint threshold = 32u << 24;
            first = pixels.IndexOfAnyInRange(threshold, uint.MaxValue);
            last = first < 0 ? -1 : pixels.LastIndexOfAnyInRange(threshold, uint.MaxValue);
            return first >= 0;
        }

        int end = rgba.Length / 4;
        first = 0;
        last = end - 1;
        while (first < end && rgba[4 * first + 3] < 32) first++;
        while (last >= first && rgba[4 * last + 3] < 32) last--;
        return first <= last;
    }
}
