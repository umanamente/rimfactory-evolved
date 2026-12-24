using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace ProjectRimFactory.Wagons;

// Real coordinates are retained throughout a manoeuvre. The quantized key is
// used only to prune equivalent search states, never to position the chassis.
internal readonly record struct FreePose(Point2 Centre, double Heading)
{
    internal static FreePose At(Pose p, Chassis car) => new(DriveGeometry.Centre(p, car), DriveGeometry.Angle(p.D));
}

internal static class WagonFreeDrive
{
    private const double Clearance = .008;
    private const int LocalBudget = 14000;
    private static readonly double[] Steers = [0, -.5, .5, -1, 1];

    internal static Body[] At(Pose pose, Chassis car)
    {
        if (!car.Flex) return [new(DriveGeometry.Centre(pose, car), DriveGeometry.Angle(pose.D), 0, 0)];
        return Enumerable.Range(0, car.Length).Select(i => new Body(DriveGeometry.Part(pose, i),
            DriveGeometry.Angle(i == car.Length - 1 ? pose.B : pose.D), 0, 0)).ToArray();
    }

    internal static Body[] At(DriveLeg leg, Chassis car, double distance)
    {
        int count = car.Flex ? car.Length : 1;
        return Enumerable.Range(0, count).Select(i =>
        {
            var body = leg.Step.Sample(distance, i);
            return body with { Centre = leg.From.Head + body.Centre };
        }).ToArray();
    }

    internal static bool TryLattice(Body[] bodies, Chassis car, out Pose pose)
    {
        var centre = Centre(bodies);
        int d = Enumerable.Range(0, 8).MinBy(i => Math.Abs(DriveGeometry.Delta(bodies[0].Angle, DriveGeometry.Angle(i))));
        var reference = DriveGeometry.Centre(new Pose(0, 0, d, d), car);
        var root = centre - reference;
        pose = new((int)Math.Round(root.X), (int)Math.Round(root.Z), d, d);
        var expected = At(pose, car);
        for (int i = 0; i < bodies.Length; i++)
            if ((bodies[i].Centre - expected[i].Centre).Length > .0001 ||
                Math.Abs(DriveGeometry.Delta(bodies[i].Angle, expected[i].Angle)) > .0001) return false;
        return true;
    }

    private static Point2 Centre(Body[] bodies) => (bodies[0].Centre + bodies[^1].Centre) * .5;
    private static FreePose State(Body[] bodies) => new(Centre(bodies), bodies[0].Angle);
    private static Body[] Bodies(FreePose p, Chassis car, double steering = 0)
    {
        if (!car.Flex) return [new(p.Centre, p.Heading, steering, 0)];
        return Enumerable.Range(0, car.Length).Select(i => new Body(
            p.Centre + Point2.Axis(p.Heading) * ((car.Length - 1) * .5 - i), p.Heading, steering, 0)).ToArray();
    }
    private static bool Aligned(Body[] bodies, Chassis car)
    {
        var expected = Bodies(State(bodies), car);
        for (int i = 0; i < bodies.Length; i++)
            if ((bodies[i].Centre - expected[i].Centre).Length > .001 ||
                Math.Abs(DriveGeometry.Delta(bodies[i].Angle, expected[i].Angle)) > .001) return false;
        return true;
    }
    private static double Radius(Chassis car)
    {
        double axle = car.Wide ? .57 : car.Model == 3 ? .94 : .53;
        return (car.Steering >= 2 ? 1 : 2) * axle /
            Math.Tan((car.Steering >= 2 ? 42 : car.Steering == 1 ? 45 : 27) * Math.PI / 180);
    }

    internal static void Cover(HashSet<StepCell> mask, Body[] bodies, Chassis car, DriveLeg? context = null)
    {
        foreach (var body in bodies)
            DriveGeometry.Footprint(mask, body.Centre, body.Angle, car.HalfLength + Clearance,
                car.Flex ? .485 : car.HalfWidth + Clearance, car.Flex);
        if (!car.Flex) return;
        for (int i = 1; i < bodies.Length; i++)
        {
            var a = bodies[i - 1].Centre;
            var b = bodies[i].Centre;
            var joint = (a + b) * .5;
            if (context is { } leg && leg.Step.Folding && Math.Abs(a.X - b.X) > .001 && Math.Abs(a.Z - b.Z) > .001)
            {
                var corner = leg.From.Head + leg.Step.Sample(0, leg.Step.Reverse ? i : i - 1).Centre;
                double span = Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z);
                var far = (a - corner).Length > span * .5 ? a : b;
                var delta = corner - far;
                joint = delta.Length < 1e-7 ? corner : far + delta * Math.Min(1, span * .5 / delta.Length);
            }
            CoverLink(a, joint);
            CoverLink(b, joint);
        }
        void CoverLink(Point2 a, Point2 b)
        {
            var delta = b - a;
            int samples = Math.Max(1, (int)Math.Ceiling(delta.Length / .14));
            for (int j = 0; j <= samples; j++)
                DriveGeometry.Footprint(mask, a + delta * (j / (double)samples), 0, .14, .14, true);
        }
    }

    private static float Clear(RouteGrid grid, Chassis car, Body[] bodies, HashSet<StepCell> mask, HashSet<StepCell> cut = null)
    {
        mask.Clear();
        Cover(mask, bodies, car);
        byte slow = 0;
        bool door = false;
        foreach (var c in mask)
        {
            byte tile = grid.At(c.X, c.Z);
            if (tile == RouteGrid.Blocked || (car.Wide && tile == RouteGrid.Door)) return -1;
            if (tile == RouteGrid.Door) door = true;
            else if (tile == RouteGrid.Tree) cut?.Add(c);
            else if (tile < RouteGrid.Tree) slow = Math.Max(slow, tile);
        }
        return 1 + slow / 13f * (1 - car.Wheels * .25f) + (door ? .18f : 0);
    }

    private static Pose Anchor(FreePose p, Chassis car)
    {
        int d = Enumerable.Range(0, 8).MinBy(i => Math.Abs(DriveGeometry.Delta(p.Heading, DriveGeometry.Angle(i))));
        var offset = DriveGeometry.Centre(new Pose(0, 0, d, d), car);
        return new((int)Math.Round(p.Centre.X - offset.X), (int)Math.Round(p.Centre.Z - offset.Z), d, d);
    }

    private static DriveLeg Create(Chassis car, Body[][] frames, Pose end, bool reverse, float terrain, bool spin = false, RouteGrid grid = null)
    {
        var origin = Anchor(State(frames[0]), car);
        var local = frames.Select(frame => frame.Select(body => body with { Centre = body.Centre - origin.Head }).ToArray()).ToArray();
        var motion = DriveMotion.Free(car, end with { X = end.X - origin.X, Z = end.Z - origin.Z }, local, reverse, spin);
        float clearing = grid?.TreeCost(origin, motion) ?? 0;
        return new(origin, motion, (float)(motion.Length * terrain * (reverse ? 1.35 : 1) + (spin ? 1.5 : 0)) + clearing, terrain, clearing);
    }

    // Analytic cubic connection. Both endpoint tangents and curvature are
    // checked; every swept hull sample, including telescopic links, is tested.
    private static DriveLeg? Connect(RouteGrid grid, Chassis car, FreePose start, FreePose finish, Pose end, bool reverse,
        CancellationToken token, Body[] actualStarts = null)
    {
        var delta = finish.Centre - start.Centre;
        double length = delta.Length;
        if (length < .005 || length > 17) return null;
        int direction = reverse ? -1 : 1;
        var f = Point2.Axis(start.Heading) * direction;
        var g = Point2.Axis(finish.Heading) * direction;
        if ((!car.Flex || actualStarts == null) && (DriveGeometry.Dot(f, delta) < -.1 || DriveGeometry.Dot(g, delta) < -.1)) return null;
        double curvatureLimit = 1 / (Radius(car) * .88);
        var mask = new HashSet<StepCell>();
        DriveLeg? best = null;
        var starts = actualStarts ?? Bodies(start, car);
        var finishes = Bodies(finish, car);
        foreach (double ratio in new[] { .34, .45, .60 })
        {
            token.ThrowIfCancellationRequested();
            int count = Math.Max(12, (int)Math.Ceiling(starts.Select((body, section) =>
                (finishes[section].Centre - body.Centre).Length).Max() / .075));
            var frames = new Body[count + 1][];
            float terrain = 1;
            bool valid = true;
            for (int i = 0; i <= count; i++)
            {
                double t = i / (double)count, r = 1 - t;
                frames[i] = new Body[starts.Length];
                for (int section = 0; section < starts.Length; section++)
                {
                    // Each articulated section has its own drive and steering
                    // curve. The drawbar may extend but must remain within
                    // its mechanical range throughout the connection.
                    var a = starts[section].Centre;
                    var d = finishes[section].Centre;
                    double handle = (d - a).Length * ratio;
                    var b = a + Point2.Axis(starts[section].Angle) * (direction * handle);
                    var c = d - g * handle;
                    var v = (b - a) * (3 * r * r) + (c - b) * (6 * r * t) + (d - c) * (3 * t * t);
                    var acceleration = (c - b * 2 + a) * (6 * r) + (d - c * 2 + b) * (6 * t);
                    double speed = v.Length;
                    double curve = speed < .001 ? double.PositiveInfinity : DriveGeometry.Cross(v, acceleration) / (speed * speed * speed);
                    if (Math.Abs(curve) > (car.Flex ? Math.Max(curvatureLimit, 2.1) : curvatureLimit)) { valid = false; break; }
                    var pos = a * (r * r * r) + b * (3 * r * r * t) + c * (3 * r * t * t) + d * (t * t * t);
                    var axis = v * direction;
                    var heading = Math.Atan2(axis.Z, axis.X);
                    double axle = car.Flex ? .38 : car.Wide ? .57 : car.Model == 3 ? .94 : .53;
                    frames[i][section] = new(pos, heading, Math.Atan(curve * axle * (car.Steering >= 2 ? 1 : 2) * direction), 0);
                    if (section > 0)
                    {
                        double span = (pos - frames[i][section - 1].Centre).Length;
                        if (span < .88 || span > 1.45) { valid = false; break; }
                    }
                }
                if (!valid) break;
                float ground = Clear(grid, car, frames[i], mask);
                if (ground < 0) { valid = false; break; }
                terrain = Math.Max(terrain, ground);
            }
            if (!valid) continue;
            var candidate = Create(car, frames, end, reverse, terrain, grid: grid);
            if (best == null || candidate.Cost < best.Value.Cost) best = candidate;
        }
        return best;
    }

    private static DriveLeg? Connect(RouteGrid grid, Chassis car, FreePose start, Pose goal, CancellationToken token, Body[] actualStarts = null)
    {
        var end = FreePose.At(goal, car);
        var forward = Connect(grid, car, start, end, goal, false, token, actualStarts);
        if (forward != null) return forward;
        return Connect(grid, car, start, end, goal, true, token, actualStarts);
    }

    private readonly record struct Key(int X, int Z, int Heading, int Gear);
    private sealed record Node(FreePose Pose, int Gear, float Cost, Node Parent, double Distance, double Curve, bool Spin);
    private static Key Quantize(FreePose pose, int gear)
    {
        int heading = (int)Math.Round(pose.Heading * (16 / Math.PI)) & 31;
        return new((int)Math.Round(pose.Centre.X * 4), (int)Math.Round(pose.Centre.Z * 4), heading, gear);
    }
    private static FreePose Arc(FreePose from, double distance, double curve, double t)
    {
        double travelled = distance * t;
        double angle = from.Heading + travelled * curve;
        var offset = Math.Abs(curve) < 1e-7 ? Point2.Axis(from.Heading) * travelled :
            new Point2(Math.Sin(angle) - Math.Sin(from.Heading), Math.Cos(from.Heading) - Math.Cos(angle)) * (1 / curve);
        return new(from.Centre + offset, angle);
    }

    // Local Hybrid A*: exact fractional poses and sampled steering arcs.
    // Only the dictionary key is quantized. Reverse and pivot are grade-aware.
    internal static List<DriveLeg> Local(RouteGrid grid, Chassis car, Body[] start, IReadOnlyList<Pose> goals,
        CancellationToken token, int budget = LocalBudget)
    {
        if (!Aligned(start, car) || goals.Count == 0) return null;
        var initial = State(start);
        var nearby = goals.OrderBy(g => (FreePose.At(g, car).Centre - initial.Centre).Length).Take(12).ToArray();
        var targets = nearby.Select(g => FreePose.At(g, car)).ToArray();
        double Heuristic(FreePose p) => targets.Min(g => (g.Centre - p.Centre).Length);
        foreach (var goal in nearby)
        {
            if ((FreePose.At(goal, car).Centre - initial.Centre).Length > 12) break;
            if (Connect(grid, car, initial, goal, token) is { } direct) return [direct];
        }

        var open = new PriorityQueue<Node, double>();
        var best = new Dictionary<Key, float>();
        var root = new Node(initial, 0, 0, null, 0, 0, false);
        open.Enqueue(root, Heuristic(initial)); best[Quantize(initial, 0)] = 0;
        double maxCurve = 1 / (Radius(car) * .88);
        var mask = new HashSet<StepCell>();
        int expanded = 0;
        while (open.TryDequeue(out var node, out _) && expanded++ < budget)
        {
            if ((expanded & 63) == 0) token.ThrowIfCancellationRequested();
            if (node.Cost > best[Quantize(node.Pose, node.Gear)]) continue;
            double remaining = Heuristic(node.Pose);
            if (remaining < 5 && (expanded % 3 == 0 || remaining < 1.1))
                foreach (var goal in nearby.OrderBy(g => (FreePose.At(g, car).Centre - node.Pose.Centre).Length).Take(4))
                    if (Connect(grid, car, node.Pose, goal, token) is { } last)
                        return Reconstruct(node, last);

            double step = remaining < 4 ? .5 : 1;
            foreach (int gear in new[] { 1, -1 })
                foreach (double steer in Steers)
                    Expand(gear * step, steer * maxCurve, false, gear);
            if (car.Steering >= 3)
                foreach (int sign in new[] { -1, 1 }) Expand(0, sign * Math.PI / 8, true, 0);

            void Expand(double distance, double curve, bool spin, int gear)
            {
                FreePose Sample(double t) => spin ? node.Pose with { Heading = node.Pose.Heading + curve * t } : Arc(node.Pose, distance, curve, t);
                float terrain = 1;
                var cut = grid.HasTrees ? new HashSet<StepCell>() : null;
                int samples = spin ? 8 : (int)Math.Ceiling(Math.Abs(distance) / .10);
                for (int i = 1; i <= samples; i++)
                {
                    float ground = Clear(grid, car, Bodies(Sample(i / (double)samples), car), mask, cut);
                    if (ground < 0) return;
                    terrain = Math.Max(terrain, ground);
                }
                var end = Sample(1);
                if ((end.Centre - initial.Centre).Length > 32) return;
                var key = Quantize(end, gear);
                float cost = node.Cost + (float)((spin ? Math.Abs(curve) * Math.Max(car.HalfLength, car.HalfWidth) + .8 :
                    Math.Abs(distance) * (gear < 0 ? 1.35 : 1)) * terrain + (node.Gear != 0 && node.Gear != gear ? .45 : 0));
                if (cut != null) foreach (var c in cut) cost += grid.TreeCost(c.X, c.Z);
                if (best.TryGetValue(key, out float previous) && previous <= cost) return;
                best[key] = cost;
                var next = new Node(end, gear, cost, node, distance, curve, spin);
                open.Enqueue(next, cost + Heuristic(end) * 1.25);
            }
        }
        return null;

        List<DriveLeg> Reconstruct(Node node, DriveLeg last)
        {
            var path = new List<DriveLeg> { last };
            while (node.Parent != null)
            {
                var previous = node.Parent.Pose;
                int count = node.Spin ? 8 : Math.Max(5, (int)Math.Ceiling(Math.Abs(node.Distance) / .075));
                var frames = new Body[count + 1][];
                float terrain = 1;
                double axle = car.Wide ? .57 : car.Model == 3 ? .94 : .53;
                for (int i = 0; i <= count; i++)
                {
                    double t = i / (double)count;
                    var p = node.Spin ? previous with { Heading = previous.Heading + node.Curve * t } : Arc(previous, node.Distance, node.Curve, t);
                    frames[i] = Bodies(p, car, node.Spin ? 0 : Math.Atan(node.Curve * axle * (car.Steering >= 2 ? 1 : 2)));
                    terrain = Math.Max(terrain, Clear(grid, car, frames[i], mask));
                }
                path.Add(Create(car, frames, Anchor(node.Pose, car), node.Gear < 0, terrain, node.Spin, grid));
                node = node.Parent;
            }
            path.Reverse();
            return path;
        }
    }

    // Coarse paths are retained wherever they provide a necessary folding or
    // multi-point manoeuvre. Replace longer straight/turn/straight sequences
    // by a continuous, curvature-limited connection wherever possible.
    internal static List<DriveLeg> Refine(RouteGrid grid, Chassis car, List<DriveLeg> route, CancellationToken token)
    {
        if (route == null || route.Count < 3) return route;
        var result = new List<DriveLeg>();
        for (int i = 0; i < route.Count;)
        {
            token.ThrowIfCancellationRequested();
            var start = route[i].From;
            int count = 0;
            DriveLeg? best = null;
            if (start.D == start.B)
                for (int j = Math.Min(route.Count - 1, i + 7); j >= i + 2; j--)
                {
                    var end = route[j].Step.To(route[j].From);
                    var span = route.Skip(i).Take(j - i + 1).ToArray();
                    if (end.D != end.B || span.Any(s => s.Step.Folding) ||
                        span.All(s => (s.Step.Id is 100 or 101) && s.Step.Reverse == span[0].Step.Reverse)) continue;
                    var from = At(start, car);
                    var to = At(end, car);
                    if (!Aligned(from, car) || !Aligned(to, car)) continue;
                    var connection = Connect(grid, car, State(from), end, token);
                    if (connection == null || connection.Value.Cost > span.Sum(s => s.Cost) + .02) continue;
                    best = connection; count = j - i + 1; break;
                }
            if (best.HasValue) { result.Add(best.Value); i += count; }
            else result.Add(route[i++]);
        }
        return result;
    }

    internal static List<DriveLeg> Split(Chassis car, List<DriveLeg> route)
    {
        if (route == null) return null;
        var result = new List<DriveLeg>();
        foreach (var leg in route)
        {
            if (!leg.Step.IsFree || leg.Step.Length < 1.6) { result.Add(leg); continue; }
            var samples = leg.Step.Frames();
            int from = 0;
            while (from < samples.Length - 1)
            {
                int to = from + 1;
                while (to < samples.Length - 1 && leg.Step.Station[to] - leg.Step.Station[from] < 1.25) to++;
                var frames = samples.Skip(from).Take(to - from + 1).Select(frame =>
                    frame.Select(b => b with { Centre = b.Centre + leg.From.Head }).ToArray()).ToArray();
                var end = to == samples.Length - 1 ? leg.Step.To(leg.From) : Anchor(State(frames[^1]), car);
                result.Add(Create(car, frames, end, leg.Step.Reverse, leg.Terrain, leg.Step.Spin));
                from = to;
            }
        }
        return result;
    }

    internal static List<DriveLeg> Plan(RouteGrid grid, Chassis car, Body[] start, Pose[] goals, CancellationToken token)
    {
        var route = PriceClearing(grid, PlanCore(grid, car, start, goals, token));
        if (route == null || !grid.HasTrees || route.All(leg => leg.Clearing == 0)) return route;
        // Compare a route requiring cuts with a tree-free alternative. The
        // latter is bounded by the paid cost of the first candidate.
        var without = grid.WithoutTrees();
        var available = goals.Where(p => DriveGeometry.CanPark(without, car, p)).ToArray();
        var detour = PlanCore(without, car, start, available, token, route.Sum(leg => leg.Cost));
        return detour != null && detour.Sum(leg => leg.Cost) < route.Sum(leg => leg.Cost) ? detour : route;
    }

    private static List<DriveLeg> PriceClearing(RouteGrid grid, List<DriveLeg> route)
    {
        if (route == null || !grid.HasTrees) return route;
        var trees = new HashSet<StepCell>();
        for (int i = 0; i < route.Count; i++)
        {
            var leg = route[i];
            float cost = 0;
            foreach (var offset in leg.Step.Mask)
            {
                var cell = new StepCell(leg.From.X + offset.X, leg.From.Z + offset.Z);
                if (grid.At(cell.X, cell.Z) == RouteGrid.Tree && trees.Add(cell)) cost += grid.TreeCost(cell.X, cell.Z);
            }
            route[i] = leg with { Cost = leg.Cost - leg.Clearing + cost, Clearing = cost };
        }
        return route;
    }

    private static List<DriveLeg> PlanCore(RouteGrid grid, Chassis car, Body[] start, Pose[] goals,
        CancellationToken token, float costLimit = float.PositiveInfinity)
    {
        if (goals.Length == 0) return null;
        var goalSet = goals.ToHashSet();
        if (TryLattice(start, car, out var lattice))
        {
            if (goalSet.Contains(lattice)) return [];
            if (goals.Min(g => (FreePose.At(g, car).Centre - Centre(start)).Length) <= 12 &&
                Local(grid, car, start, goals, token, 0) is { } direct)
                return Split(car, direct);
            var coarse = Coarse(lattice);
            if (coarse != null) return Split(car, Refine(grid, car, coarse, token));
            return Split(car, Local(grid, car, start, goals, token));
        }

        // A moving wagon can join a new path from a fractional pose. Find a
        // legal connection to the global lattice only if a direct local route
        // is not possible. The connection itself is free and collision checked.
        var state = State(start);
        foreach (var goal in goals.OrderBy(g => (FreePose.At(g, car).Centre - state.Centre).Length).Take(8))
            if (Connect(grid, car, state, goal, token, start) is { } direct)
                return Split(car, [direct]);
        if (goals.Min(g => (FreePose.At(g, car).Centre - state.Centre).Length) <= 20 &&
            Local(grid, car, start, goals, token, 2500) is { } nearby)
            return Split(car, nearby);
        var candidates = new List<Pose>();
        var anchor = Anchor(state, car);
        for (int dz = -5; dz <= 5; dz++)
            for (int dx = -5; dx <= 5; dx++)
                for (int d = 0; d < 8; d++)
                {
                    var p = new Pose(anchor.X + dx, anchor.Z + dz, d, d);
                    if (d < 4 && DriveGeometry.CanPark(grid, car, p)) candidates.Add(p);
                }
        double Score(Pose p)
        {
            var next = FreePose.At(p, car);
            return (next.Centre - state.Centre).Length + Math.Abs(DriveGeometry.Delta(next.Heading, state.Heading)) * Radius(car)
                + goals.Min(g => (FreePose.At(g, car).Centre - next.Centre).Length) * .25;
        }
        foreach (var candidate in candidates.OrderBy(Score).Take(35))
        {
            token.ThrowIfCancellationRequested();
            var entry = Connect(grid, car, state, candidate, token, start);
            if (entry == null) continue;
            var suffix = Coarse(candidate);
            if (suffix == null) continue;
            return Split(car, new[] { entry.Value }.Concat(Refine(grid, car, suffix, token)).ToList());
        }
        return Split(car, Local(grid, car, start, goals, token));

        List<DriveLeg> Coarse(Pose from)
        {
            var centres = goals.Select(g => FreePose.At(g, car).Centre).ToArray();
            double minX = centres.Min(c => c.X), maxX = centres.Max(c => c.X);
            double minZ = centres.Min(c => c.Z), maxZ = centres.Max(c => c.Z);
            float Estimate(Pose p)
            {
                var centre = DriveGeometry.Centre(p, car);
                if (centres.Length <= 8) return (float)centres.Min(c => (c - centre).Length);
                double x = Math.Max(0, Math.Max(minX - centre.X, centre.X - maxX));
                double z = Math.Max(0, Math.Max(minZ - centre.Z, centre.Z - maxZ));
                return (float)Math.Sqrt(x * x + z * z);
            }
            var search = new DriveSearch(grid, car, from, goalSet.Contains,
                Estimate, costLimit);
            while (!search.Done)
            {
                token.ThrowIfCancellationRequested();
                search.Advance(512);
            }
            return search.Result;
        }
    }

    // Reverse an already travelled piece of the exact swept trajectory. This
    // provides a recovery option even when a hinged chassis is stopped folded.
    internal static DriveLeg? Retreat(RouteGrid grid, Chassis car, DriveLeg leg, double distance)
    {
        if (distance < .005) return null;
        int count = Math.Max(2, (int)Math.Ceiling(distance / .07));
        var frames = new Body[count + 1][];
        var mask = new HashSet<StepCell>();
        float terrain = 1;
        for (int i = 0; i <= count; i++)
        {
            frames[i] = At(leg, car, distance * (1 - i / (double)count));
            float ground = Clear(grid, car, frames[i], mask);
            if (ground < 0) return null;
            terrain = Math.Max(terrain, ground);
        }
        if (!TryLattice(frames[^1], car, out var end)) end = Anchor(State(frames[^1]), car);
        return Create(car, frames, end, !leg.Step.Reverse, terrain);
    }
}
