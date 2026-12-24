using System;

namespace ProjectRimFactory.Common.Output;

// Coordinates start at the top left of the occupied rectangle. Offset runs
// from -1 to +1 along a side. Corners have two non-zero direction components.
internal readonly record struct OutputEdge(int X, int Y, double Offset = 0)
{
    internal static OutputEdge At(int x, int y, int width, int height, int turns = 0)
    {
        for (int i = 0; i < turns; i++)
            (x, y, width, height) = (y, width - 1 - x, height, width);

        static int Side(int n, int length) => n < 0 ? -1 : n >= length ? 1 : 0;
        static double Position(int n, int length) => length <= 1 ? 0 : 2.0 * n / (length - 1) - 1;
        int dx = Side(x, width);
        int dy = Side(y, height);
        return new(dx, dy, dx == 0 ? Position(x, width) : dy == 0 ? Position(y, height) : 0);
    }

    // A deliberate click on a specific spot takes precedence over a better
    // receiver elsewhere. Use the environment only to break geometric ties.
    internal int Compare(OutputEdge a, int rankA, OutputEdge b, int rankB)
    {
        double difference = Math.Abs(Offset - a.Offset) - Math.Abs(Offset - b.Offset);
        return Math.Abs(difference) > 1e-8 ? Math.Sign(difference) : rankB.CompareTo(rankA);
    }

    internal static int Rank(bool valid, bool receiver, bool current) =>
        !valid ? 0 : (receiver ? 4 : 2) + (current ? 1 : 0);
}
