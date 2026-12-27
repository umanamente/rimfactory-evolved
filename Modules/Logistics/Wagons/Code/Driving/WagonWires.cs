using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Wagons;

// Where the power conduits were when the route was requested, and how much each of them could give. Read on the route thread.
// The reach is the half of a square, as when the game connects a parked device. Anywhere is what linked storages give at any distance.
internal sealed record WagonWires(int Width, int Height, float[] Cells, int Reach, float Anywhere = 0)
{
    // A conduit without power is not a place to charge, but it still counts as a wire, because the power can come back.
    internal const float Dead = 1, Useful = 2000;
    internal static int Cell(int wire) => wire - 1;

    // Finds the nearest wire once for every leg, so that nothing is searched during the trip.
    internal void Connect(List<DriveLeg> route)
    {
        for (int i = 0; i < route.Count; i++)
        {
            var leg = route[i];
            var from = leg.From.Head;
            var to = leg.Step.To(leg.From).Head;
            int wire = Nearest((from.X + to.X) * .5, (from.Z + to.Z) * .5);
            float watts = Math.Max(Anywhere, wire > 0 ? Cells[Cell(wire)] : 0);
            route[i] = leg with { Wire = wire, Watts = watts >= Useful ? watts : 0 };
        }
    }

    // One more than the cell index, or zero. A saved leg without the number has no wire.
    internal int Nearest(double x, double z)
    {
        int cx = (int)Math.Round(x), cz = (int)Math.Round(z), best = 0;
        double least = double.MaxValue;
        bool useful = false;
        for (int j = Math.Max(0, cz - Reach); j <= Math.Min(Height - 1, cz + Reach); j++)
            for (int i = Math.Max(0, cx - Reach); i <= Math.Min(Width - 1, cx + Reach); i++)
            {
                float watts = Cells[j * Width + i];
                if (watts <= 0 || useful && watts < Useful) continue;
                double distance = (i - x) * (i - x) + (j - z) * (j - z);
                if (distance >= least && (useful || watts < Useful)) continue;
                useful = watts >= Useful;
                least = distance;
                best = j * Width + i + 1;
            }
        return best;
    }

    /// <summary>The cells where a wagon can charge.</summary>
    internal bool[] Covered()
    {
        var rows = new bool[Cells.Length];
        var result = new bool[Cells.Length];
        for (int z = 0, i = 0; z < Height; z++)
            for (int x = 0; x < Width; x++, i++)
                if (Cells[i] >= Useful)
                    for (int near = Math.Max(0, x - Reach); near <= Math.Min(Width - 1, x + Reach); near++) rows[z * Width + near] = true;
        for (int z = 0, i = 0; z < Height; z++)
            for (int x = 0; x < Width; x++, i++)
                if (rows[i])
                    for (int near = Math.Max(0, z - Reach); near <= Math.Min(Height - 1, z + Reach); near++) result[near * Width + x] = true;
        return result;
    }
}
