using System.Collections.Generic;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

// Turntables and wall belts exist in one tier only. They run as fast as the
// fastest ordinary belt that touches them. A chain of them shares one speed.
// Recalculated once per tick at most, and only after construction, rotation
// or routing has changed.
internal sealed class BeltSpeeds
{
    private readonly HashSet<Building_BeltConveyor> followers = [];
    private readonly HashSet<Building_BeltConveyor> visited = [];
    private readonly List<Building_BeltConveyor> chain = [];
    private bool dirty;

    internal static bool Follows(ThingDef def) => typeof(Building_BeltSplitter).IsAssignableFrom(def.thingClass) ||
        def.GetModExtension<ModExtension_Conveyor>()?.matchesNeighborSpeed == true;

    internal void Add(Building_BeltConveyor belt)
    {
        if (belt.FollowsNeighbors) followers.Add(belt);
    }

    internal void Remove(Building_BeltConveyor belt) => followers.Remove(belt);

    internal void Invalidate() => dirty = true;

    internal void Refresh()
    {
        if (!dirty) return;
        dirty = false;
        visited.Clear();
        foreach (var start in followers)
        {
            if (!visited.Add(start)) continue;
            chain.Clear();
            chain.Add(start);
            float fastest = 0, own = 0;
            // The list grows while the walk reaches further members of the chain.
            for (int i = 0; i < chain.Count; i++)
            {
                var belt = chain[i];
                if (belt.OwnSpeed > own) own = belt.OwnSpeed;
                for (int side = 0; side < 4; side++)
                {
                    var cell = belt.Position + new Rot4(side).FacingCell;
                    if (!cell.InBounds(belt.Map)) continue;
                    foreach (var thing in cell.GetThingList(belt.Map))
                    {
                        if (thing is not Building_BeltConveyor { Spawned: true } other ||
                            !Feeds(belt, other) && !Feeds(other, belt)) continue;
                        if (!other.FollowsNeighbors)
                        {
                            if (other.OwnSpeed > fastest) fastest = other.OwnSpeed;
                        }
                        else if (visited.Add(other)) chain.Add(other);
                    }
                }
            }
            // A chain without any ordinary belt keeps the speed from its definition.
            foreach (var belt in chain) belt.MatchSpeed(fastest > 0 ? fastest : own);
        }
        chain.Clear();
        visited.Clear();
    }

    private static bool Feeds(Building_BeltConveyor from, Building_BeltConveyor to)
    {
        if (!from.CanLinkTo(to) || !to.CanLinkFrom(from)) return false;
        if (from is not Building_BeltSplitter table) return true;
        foreach (var output in table.OutputLinks.Values)
            if (output.Active && output.link == to) return true;
        return false;
    }
}
