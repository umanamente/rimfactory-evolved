using System;
using System.Numerics;

namespace ProjectRimFactory.Industry.Machines;

internal static class StonePalette
{
    private struct Bucket
    {
        internal int Count, R, G, B;
    }

    // The brightness key has only 2296 values. Channel sums fit in an int up to 2048².
    internal static bool TryMeasure(ReadOnlySpan<byte> rgba, out Vector3 body, out Vector3 light)
    {
        body = light = default;
        if (rgba.Length > 2048 * 2048 * 4 || rgba.Length % 4 != 0) return false;
        Span<Bucket> bins = stackalloc Bucket[9 * 255 + 1];
        bins.Clear();
        int n = 0;
        for (int i = 0; i < rgba.Length; i += 4)
        {
            if (rgba[i + 3] < 192) continue;
            int r = rgba[i], g = rgba[i + 1], b = rgba[i + 2];
            if (r + g + b <= 78) continue;
            ref var bin = ref bins[2 * r + 6 * g + b];
            bin.Count++;
            bin.R += r;
            bin.G += g;
            bin.B += b;
            n++;
        }
        if (n < 10) return false;
        body = Mean(bins, n / 5, n * 3 / 5);
        light = Mean(bins, n * 3 / 4, n / 6);
        return true;
    }

    private static Vector3 Mean(ReadOnlySpan<Bucket> bins, int start, int count)
    {
        int rank = 0, end = start + count;
        var sum = Vector3.Zero;
        foreach (ref readonly var bin in bins)
        {
            if (bin.Count == 0) continue;
            int next = rank + bin.Count;
            int take = Math.Min(next, end) - Math.Max(rank, start);
            // Share a boundary bin proportionally so equally bright colors are independent of row order.
            if (take > 0) sum += new Vector3(bin.R, bin.G, bin.B) * (take / (float)bin.Count);
            if (next >= end) break;
            rank = next;
        }
        return sum / (255f * count);
    }
}
