using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

// Rebuild only when underground construction, rotation or splitter routing
// changes. Two graph walks handle branches, shared sections and cycles.
internal sealed class TunnelConnections
{
    private readonly HashSet<IBeltConveyorLinkable> connected = [];
    private readonly HashSet<IBeltConveyorLinkable> visited = [];
    private readonly Stack<IBeltConveyorLinkable> pending = new();
    private bool dirty = true;

    internal void Invalidate() => dirty = true;

    internal bool Connected(Building_BeltConveyorUGConnector connector)
    {
        if (dirty)
        {
            connected.Clear();
            Walk(connector.Map, TunnelConstruction.EntranceDef, true);
            Walk(connector.Map, TunnelConstruction.ExitDef, false);
            dirty = false;
        }
        return connected.Contains(connector);
    }

    private void Walk(Map map, string startDef, bool forward)
    {
        visited.Clear();
        pending.Clear();
        foreach (var thing in map.listerThings.ThingsOfDef(DefDatabase<ThingDef>.GetNamed(startDef)))
        {
            if (thing is Building_BeltConveyorUGConnector connector && visited.Add(connector))
                pending.Push(connector);
        }
        while (pending.TryPop(out var belt))
        {
            if (belt is Building_BeltConveyorUGConnector end && end.ToUnderground != forward)
            {
                connected.Add(end);
                continue;
            }
            for (int i = 0; i < 4; i++)
            {
                var cell = belt.Position + new Rot4(i).FacingCell;
                if (!cell.InBounds(map)) continue;
                foreach (var thing in cell.GetThingList(map))
                    if (thing is IBeltConveyorLinkable { Spawned: true } neighbor &&
                        !visited.Contains(neighbor) &&
                        (forward ? CanFlow(belt, neighbor) : CanFlow(neighbor, belt)))
                    {
                        visited.Add(neighbor);
                        pending.Push(neighbor);
                    }
            }
        }
    }

    private static bool CanFlow(IBeltConveyorLinkable from, IBeltConveyorLinkable to)
    {
        if (!from.CanSendToLevel(ConveyorLevel.Underground) || !to.CanReceiveFromLevel(ConveyorLevel.Underground) ||
            !from.CanLinkTo(to) || !to.CanLinkFrom(from)) return false;
        if (from is not Building_BeltSplitter splitter) return true;
        foreach (var output in splitter.OutputLinks.Values)
            if (output.Active && output.link == to) return true;
        return false;
    }
}
