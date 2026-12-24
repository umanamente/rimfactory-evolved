using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RimFactory.MachineTests;

/// <summary>One measured run of a belt field. Times are in microseconds, one entry per frame.</summary>
/// <param name="Cells">Cells that all stacks together moved during the measured ticks.</param>
internal record BeltSample(int Belts,string State,int Pass,int Visible,int Stacks,int Cells,long Bytes,double[] Tick,double[] Frame);

internal sealed class BeltResult
{
    internal const int Frames = 600, Passes = 3, Spacing = 3, TicksPerCell = 35;
    internal static readonly int[] Sizes = [0,100,1000,5000];
    internal static readonly string[] States = ["moving","blocked","unpowered"];

    public LoadedBuild Build { get; set; }
    public string Error { get; set; }
    public Dictionary<string,string> Conditions { get; init; } = [];
    public List<BeltSample> Samples { get; init; } = [];

    /// <summary>Every sample must be complete and must have done the work that its name promises.</summary>
    internal void Verify()
    {
        if (Error != null) throw new InvalidDataException(Error);
        foreach (int size in Sizes)
            foreach (string state in size == 0 ? ["empty"] : States)
            {
                var runs = Samples.Where(s => s.Belts == size && s.State == state).ToList();
                if (runs.Count != Passes) throw new InvalidDataException($"{runs.Count} passes for {size} {state}.");
                foreach (var run in runs)
                {
                    int moved = state == "moving" ? run.Stacks * Frames / TicksPerCell : 0;
                    if (run.Tick.Length != Frames || run.Frame.Length != Frames || run.Visible != size - (state == "blocked" ? size / 100 : 0) || run.Stacks != size / 100 * (100 / Spacing) ||
                        Math.Abs(run.Cells - moved) > run.Stacks)
                        throw new InvalidDataException($"Unequal work in {size} {state}, pass {run.Pass}: {run.Stacks} stacks moved {run.Cells} cells, {run.Visible} belts visible.");
                }
            }
    }

    internal static double Percentile(IEnumerable<double> values,double share)
    {
        var sorted = values.Order().ToArray();
        return sorted.Length == 0 ? double.NaN : sorted[Math.Min(sorted.Length - 1,(int)Math.Ceiling(share * sorted.Length) - 1)];
    }
}
