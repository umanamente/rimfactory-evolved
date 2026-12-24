using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectRimFactory.Drones;

// Map coordinates, never an offset truncated to the current station radius.
// A station can override CreateFieldIndex for other coverage patterns.
internal abstract class DroneFieldIndex
{
    internal abstract int Count { get; }
    internal abstract void Set(int x, int z, bool available);
    internal abstract bool TrySelect(int x, int z, out (int X, int Z) cell);
    internal abstract void Clear();
}

internal sealed class DroneFieldMasks : DroneFieldIndex
{
    // Squared distance, then row, then column, just like the full search.
    private static readonly (int X, int Z)[] nearby =
    [
        (0, 0), (0, -1), (-1, 0), (1, 0), (0, 1),
        (-1, -1), (1, -1), (-1, 1), (1, 1),
        (0, -2), (-2, 0), (2, 0), (0, 2)
    ];

    // Each row can span any number of words. Allocate only nonempty words.
    private readonly Dictionary<(int Z, int Word), uint> rows = new();
    private int count;
    internal override int Count => count;

    internal override void Set(int x, int z, bool available)
    {
        var key = (z, x >> 5);
        uint bit = 1u << (x & 31);
        rows.TryGetValue(key, out var bits);
        if (((bits & bit) != 0) == available) return;
        bits ^= bit;
        if (bits == 0) rows.Remove(key);
        else rows[key] = bits;
        count += available ? 1 : -1;
    }

    internal override void Clear()
    {
        rows.Clear();
        count = 0;
    }

    internal override bool TrySelect(int x, int z, out (int X, int Z) cell)
    {
        // Avoid traversing a large dense index when the drone can continue
        // locally. Read only the station's bits, never probe the map here.
        if (rows.Count > nearby.Length)
        {
            foreach (var (dx, dz) in nearby)
            {
                int col = x + dx, row = z + dz;
                if (!rows.TryGetValue((row, col >> 5), out uint word) || (word & (1u << (col & 31))) == 0) continue;
                cell = (col, row);
                return true;
            }
        }
        long best = long.MaxValue;
        (int X, int Z) choice = default;
        foreach (var ((row, word), bits) in rows)
        {
            long dz = (long)row - z;
            if (dz * dz > best) continue;
            int start = word << 5;
            int offset = x - start;
            uint left = offset < 0 ? 0u : offset >= 31 ? uint.MaxValue : (1u << (offset + 1)) - 1;
            uint a = bits & left, b = bits & ~left;
            if (a != 0) Consider(start + 31 - BitOperations.LeadingZeroCount(a), row, dz);
            if (b != 0) Consider(start + BitOperations.TrailingZeroCount(b), row, dz);
        }
        cell = choice;
        return best != long.MaxValue;

        void Consider(int column, int row, long dz)
        {
            long dx = (long)column - x;
            long distance = dx * dx + dz * dz;
            if (distance > best || distance == best && (row > choice.Z || row == choice.Z && column >= choice.X)) return;
            best = distance;
            choice = (column, row);
        }
    }
}
