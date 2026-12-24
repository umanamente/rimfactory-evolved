using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common;

// Index only opted-in devices. Their possible outputs are cardinal neighbours.
// Resolve directions and filters live, including after a settings paste.
internal sealed class OutputCells
{
    private readonly Dictionary<IntVec3, List<PRF_Building>> neighbours = new();

    internal void Register(PRF_Building source, bool enabled)
    {
        foreach (var offset in GenAdj.CardinalDirections)
        {
            var cell = source.Position + offset;
            if (!cell.InBounds(source.Map)) continue;
            if (!neighbours.TryGetValue(cell, out var devices))
            {
                if (!enabled) continue;
                neighbours.Add(cell, devices = []);
            }
            if (enabled)
            {
                if (!devices.Contains(source)) devices.Add(source);
            }
            else if (devices.Remove(source) && devices.Count == 0) neighbours.Remove(cell);
        }
    }

    internal bool Holds(Thing item)
    {
        if (!neighbours.TryGetValue(item.Position, out var devices)) return false;
        foreach (var source in devices)
        {
            if (!source.Spawned || source.Map != item.Map || source.Faction != Faction.OfPlayer) continue;
            if (source is Building_ItemPuller arm && arm.OutputCell() == item.Position &&
                arm.GetStoreSettings().AllowedToAccept(item)) return true;
            // A belt set to retain cargo has no floor output.
            if (source is Building_BeltConveyor belt && belt.HoldsOutput(item) && !belt.IsEndOfLine) return true;
        }
        return false;
    }
}
