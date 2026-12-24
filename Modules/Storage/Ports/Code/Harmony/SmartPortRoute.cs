using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;
using Verse.AI;
using Port = ProjectRimFactory.Storage.Building_AdvancedStorageUnitIOPort;

namespace ProjectRimFactory.Common.HarmonyPatches;

// Only scratch space survives a job. All distances refer to a single pawn
// and a single leg, and no pawn or job is retained in the map's buffers.
internal struct SmartPortRoute(Pawn pawn, LocalTargetInfo target, bool bill, bool unloading = false)
{
    private readonly record struct Visit(Region Region, IntVec3 Entry, int Cost);
    private sealed class Buffers
    {
        internal bool Busy;
        internal readonly PriorityQueue<Visit, int> Open = new();
        internal readonly Dictionary<int, int> Costs = new();
    }

    private static readonly ConditionalWeakTable<Map, Buffers> ByMap = new();
    private Buffers buffers;
    // Limit queue removals across both legs, all ports and the entire bill.
    private const int MaxVisits = 768;
    private int remaining;
    private TraverseParms traversal;
    private IntVec3 goal;
    private List<Port> used;

    internal bool Used(Port port) => used?.Contains(port) == true;
    internal void Remember(Port port) => (used ??= []).Add(port);

    private readonly record struct Candidate(Port Port, int Minimum);
    private List<Candidate> candidates;
    private int cardinal, diagonal;

    internal void ClearCandidates() => candidates?.Clear();

    internal void Add(Port port)
    {
        if (candidates == null)
        {
            if (!Prepare()) return;
            candidates = [];
        }
        candidates.Add(new Candidate(port, Minimum(port.Position)));
    }

    internal Port Choose(IntVec3 source)
    {
        if (candidates == null || candidates.Count == 0) return null;
        if (buffers.Busy) return null;
        buffers.Busy = true;
        try
        {
            return ChooseStop(source);
        }
        finally
        {
            buffers.Open.Clear();
            buffers.Busy = false;
        }
    }

    private Port ChooseStop(IntVec3 source)
    {
        var mode = GenPath.ResolveClosestTouchPathMode(pawn, pawn.Map, source);
        if (!pawn.Map.reachability.CanReach(pawn.Position, source, mode, traversal)) return null;

        // A distant warehouse or unused port can expand most of the map.
        // Visit the most promising pickup first and stop at its score.
        candidates.Sort(static (a, b) => a.Minimum.CompareTo(b.Minimum));
        int directMinimum = Minimum(source);
        bool directFirst = directMinimum <= candidates[0].Minimum;
        int direct = int.MaxValue;
        if (directFirst && !TryCost(source, out direct)) return null;
        var choice = new PortChoice(direct);
        Port best = null;
        foreach (var candidate in candidates)
        {
            if (candidate.Minimum > choice.Cost) break;
            var port = candidate.Port;
            if (TryCost(port.Position, out int cost) && choice.Consider(cost, port.thingIDNumber))
                best = port;
            // A later search running out of budget must not discard a
            // finished route that already beats the direct lower bound.
            if (remaining <= 0) break;
        }
        if (best == null || directFirst || directMinimum > choice.Cost) return best;
        return TryCost(source, out direct) && choice.Cost < direct ? best : null;
    }

    // The two independent nearest cells give a lower bound even when the
    // pawn has to enter and leave via the very same pickup cell.
    private int Minimum(IntVec3 position)
    {
        int radius = GenPath.ResolveClosestTouchPathMode(pawn, pawn.Map, position) == PathEndMode.OnCell ? 0 : 1;
        return Distance(pawn.Position, position, radius) + (unloading ? 0 : Distance(goal, position, radius));
    }

    private int Distance(IntVec3 a, IntVec3 b, int radius) =>
        GenMath.OctileDistance(Math.Max(0, Math.Abs(a.x - b.x) - radius),
            Math.Max(0, Math.Abs(a.z - b.z) - radius), cardinal, diagonal);

    private bool TryCost(IntVec3 position, out int cost)
    {
        cost = 0;

        var map = pawn.Map;
        var mode = GenPath.ResolveClosestTouchPathMode(pawn, map, position);
        var pathGrid = map.pathing.For(pawn).pathGrid;
        int minEntryCost = int.MaxValue;
        var entry = IntVec3.Invalid;
        int first = int.MaxValue;
        // The pawn can often pick up from a neighbouring cell. Use that same
        // cell for the delivery leg, including when the port itself is solid.
        foreach (var c in CellRect.CenteredOn(position, mode == PathEndMode.OnCell ? 0 : 1))
        {
            if (!Walkable(c) || !ReachabilityImmediate.CanReachImmediate(c, position, map, mode, pawn) ||
                !map.reachability.CanReach(pawn.Position, c, PathEndMode.OnCell, traversal)) continue;

            // Charge only the unavoidable entry cost, even if a cheaper pickup
            // cell is farther away. The pawn pays nothing to stay in place.
            if (minEntryCost > 0)
                minEntryCost = c == pawn.Position ? 0 : Math.Min(minEntryCost, pathGrid.Cost(c));

            int next = Distance(pawn.Position, c, 0);
            if (next >= first) continue;
            first = next;
            entry = c;
        }
        if (!entry.IsValid || (!unloading && !map.reachability.CanReach(entry, goal, PathEndMode.OnCell, traversal))) return false;
        first = Estimate(pawn.Position, entry);
        if (first == int.MaxValue) return false;
        int last = unloading ? 0 : Estimate(entry, goal);
        if (last == int.MaxValue) return false;
        cost = first + minEntryCost + last;
        return true;
    }

    private bool Prepare()
    {
        var map = pawn.Map;
        // Leave custom avoidance to the normal pathfinder.
        if (!target.Cell.InBounds(map) || pawn.Position.GetRegion(map) == null ||
            pawn.TryGetAvoidGrid(out var grid) && grid != null) return false;

        traversal = TraverseParms.For(pawn, pawn.NormalMaxDanger());
        if (!unloading)
        {
            goal = WorkCell();
            if (!goal.IsValid) return false;
        }
        cardinal = (int)Math.Round(pawn.TicksPerMoveCardinal);
        diagonal = (int)Math.Round(pawn.TicksPerMoveDiagonal);
        buffers = ByMap.GetValue(map, static _ => new Buffers());
        remaining = MaxVisits;
        return true;
    }

    // Search region links towards the target, not every cell or every region
    // in a growing radius. Keep one estimated entry per region. This is a
    // ranking heuristic; the normal pathfinder still performs all movement.
    private int Estimate(IntVec3 start, IntVec3 end)
    {
        var map = pawn.Map;
        var from = start.GetRegion(map);
        var to = end.GetRegion(map);
        if (from == to) return Distance(start, end, 0);
        var open = buffers.Open;
        var costs = buffers.Costs;
        open.Clear();
        costs.Clear();
        costs[from.id] = 0;
        open.Enqueue(new Visit(from, start, 0), 0);
        while (remaining > 0 && open.TryDequeue(out var visit, out _))
        {
            remaining--;
            if (costs[visit.Region.id] != visit.Cost) continue;
            if (visit.Region == to) return visit.Cost + Distance(visit.Entry, end, 0);
            // Close this region. Reopening it through a different link can
            // otherwise spend the entire job budget on the same corridor.
            costs[visit.Region.id] = -1;

            foreach (var link in visit.Region.links)
            {
                var next = link.GetOtherRegion(visit.Region);
                if (next == null || !next.valid || !next.Allows(traversal, next == to)) continue;
                int previous = costs.GetValueOrDefault(next.id, int.MaxValue);
                if (previous <= visit.Cost) continue;

                var crossing = Crossing(link.span, visit.Entry, end);
                int cost = visit.Cost + Math.Max(1, Distance(visit.Entry, crossing, 0));
                if (next.door != null)
                {
                    ushort doorCost = PathUtility.GetBuildingCost(next.door, traversal, pawn, null);
                    if (doorCost == ushort.MaxValue) continue;
                    cost += doorCost;
                }
                if (cost >= previous) continue;
                costs[next.id] = cost;
                // A weighted heuristic steers the search through long corridors.
                // The weight affects exploration order only, never the final score.
                int heuristic = Distance(crossing, end, 0);
                open.Enqueue(new Visit(next, crossing, cost), cost + heuristic + heuristic / 2);
            }
        }
        return int.MaxValue;
    }

    // Project the line of travel onto the walkable span of the shared edge.
    private static IntVec3 Crossing(EdgeSpan edge, IntVec3 start, IntVec3 end)
    {
        var cell = edge.root;
        if (edge.length == 1) return cell;
        bool vertical = edge.dir == SpanDirection.North;
        int offset = vertical ? cell.x - start.x : cell.z - start.z;
        int span = vertical ? end.x - start.x : end.z - start.z;
        float fraction = span == 0 ? 0 : Math.Clamp((float)offset / span, 0, 1);
        if (vertical)
            cell.z = Math.Clamp(start.z + (int)Math.Round((end.z - start.z) * fraction), cell.z, cell.z + edge.length - 1);
        else
            cell.x = Math.Clamp(start.x + (int)Math.Round((end.x - start.x) * fraction), cell.x, cell.x + edge.length - 1);
        return cell;
    }

    private bool Walkable(IntVec3 c) => c.InBounds(pawn.Map) && c.WalkableBy(pawn.Map, pawn) &&
        !c.IsForbidden(pawn) && c.GetRegion(pawn.Map) != null &&
        c.GetDangerFor(pawn, pawn.Map) <= traversal.maxDanger;

    private bool CanStandAt(IntVec3 c) => Walkable(c) && c.Standable(pawn.Map) &&
        pawn.Map.reachability.CanReach(pawn.Position, c, PathEndMode.OnCell, traversal);

    private IntVec3 WorkCell()
    {
        if (!target.HasThing) return CanStandAt(target.Cell) ? target.Cell : IntVec3.Invalid;
        if (bill && target.Thing.def.hasInteractionCell)
        {
            var interaction = target.Thing.InteractionCell;
            return CanStandAt(interaction) ? interaction : IntVec3.Invalid;
        }
        int best = int.MaxValue;
        var nearest = IntVec3.Invalid;
        foreach (var cell in GenAdj.CellsAdjacent8Way(target.Thing))
        {
            int distance = pawn.Position.DistanceToSquared(cell);
            if (distance >= best || !CanStandAt(cell) ||
                !ReachabilityImmediate.CanReachImmediate(cell, target, pawn.Map, PathEndMode.Touch, pawn)) continue;
            best = distance;
            nearest = cell;
        }
        return nearest;
    }
}
