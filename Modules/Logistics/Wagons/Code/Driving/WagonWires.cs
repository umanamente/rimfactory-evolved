using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Wagons;

// Where the power conduits were when the route was requested. Read on the route thread.
internal sealed record WagonWires(int Width, int Height, bool[] Cells)
{
    // The same square in which the game connects a parked device.
    internal const int Reach = 6;

    internal static int Cell(int wire) => wire - 1;

    // Finds the nearest wire once for every leg, so that nothing is searched during the trip.
    internal void Connect(List<DriveLeg> route)
    {
        for (int i = 0; i < route.Count; i++)
        {
            var leg = route[i];
            var from = leg.From.Head;
            var to = leg.Step.To(leg.From).Head;
            route[i] = leg with { Wire = Nearest((from.X + to.X) * .5, (from.Z + to.Z) * .5) };
        }
    }

    // One more than the cell index, or zero. A saved leg without the number has no wire.
    internal int Nearest(double x, double z)
    {
        int cx = (int)Math.Round(x), cz = (int)Math.Round(z), best = 0;
        double least = double.MaxValue;
        for (int j = Math.Max(0, cz - Reach); j <= Math.Min(Height - 1, cz + Reach); j++)
            for (int i = Math.Max(0, cx - Reach); i <= Math.Min(Width - 1, cx + Reach); i++)
            {
                if (!Cells[j * Width + i]) continue;
                double distance = (i - x) * (i - x) + (j - z) * (j - z);
                if (distance >= least) continue;
                least = distance;
                best = j * Width + i + 1;
            }
        return best;
    }
}
