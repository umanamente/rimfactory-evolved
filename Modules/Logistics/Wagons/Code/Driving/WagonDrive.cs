using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;

namespace ProjectRimFactory.Wagons;

// Cardinal headings retain the original save representation. The four additional
// headings exist only in transit; parking always uses the original grid footprint.
internal static class DriveGeometry
{
    internal static readonly Point2[] Axes = [new(1, 0), new(0, 1), new(-1, 0), new(0, -1), new(1, 1), new(-1, 1), new(-1, -1), new(1, -1)];
    internal static double Angle(int d) => (d < 4 ? d : d - 3.5) * Math.PI / 2;
    internal static int Turn(int d, int eighths)
    {
        int octant = d < 4 ? d * 2 : (d - 4) * 2 + 1;
        octant = (octant + eighths + 8) & 7;
        return (octant & 1) == 0 ? octant / 2 : 4 + octant / 2;
    }
    internal static Point2 Part(Pose p, int i) => i == 0 ? p.Head : i == 1 ? p.Head - Axes[p.D] : p.Head - Axes[p.D] - Axes[p.B];
    internal static Point2 Centre(Pose p, Chassis c) => c.Wide ? p.Head + new Point2(.5, .5) : (p.Head + Part(p, c.Length - 1)) * .5;
    internal static double Delta(double a, double b) => Math.Atan2(Math.Sin(b - a), Math.Cos(b - a));
    internal static double Dot(Point2 a, Point2 b) => a.X * b.X + a.Z * b.Z;
    internal static double Cross(Point2 a, Point2 b) => a.X * b.Z - a.Z * b.X;
    internal static int Encode(Pose p, int width) => ((p.X + p.Z * width) << 6) | (p.D << 3) | p.B;
    internal static Pose Decode(int n, int width) => new((n >> 6) % width, (n >> 6) / width, (n >> 3) & 7, n & 7);
    internal static bool CanPark(RouteGrid g, Chassis c, Pose p) => p.D < 4 && p.B == p.D && g.CanPark(c, p);

    internal static void Footprint(HashSet<StepCell> cells, Point2 centre, double angle, double halfLength, double halfWidth, bool rounded)
    {
        double c = Math.Cos(angle), s = Math.Sin(angle), cx = Math.Abs(c), sy = Math.Abs(s);
        double extent = rounded ? halfWidth : halfLength + halfWidth;
        for (int x = (int)Math.Floor(centre.X - extent - .5); x <= Math.Ceiling(centre.X + extent + .5); x++)
            for (int z = (int)Math.Floor(centre.Z - extent - .5); z <= Math.Ceiling(centre.Z + extent + .5); z++)
            {
                double a = x - centre.X, b = z - centre.Z;
                if (rounded)
                {
                    double dx = Math.Max(0, Math.Abs(a) - .5), dz = Math.Max(0, Math.Abs(b) - .5);
                    if (dx * dx + dz * dz < halfWidth * halfWidth) cells.Add(new(x, z));
                }
                else
                {
                    double r = (cx + sy) * .5;
                    if (Math.Abs(a) < .5 + cx * halfLength + sy * halfWidth && Math.Abs(b) < .5 + sy * halfLength + cx * halfWidth &&
                       Math.Abs(a * c + b * s) < halfLength + r && Math.Abs(-a * s + b * c) < halfWidth + r) cells.Add(new(x, z));
                }
            }
    }
}

// A cached, geometrically checked manoeuvre. Distance, steering, wheel travel
// and the swept footprint all come from the same sampled chassis poses.
internal sealed class DriveMotion
{
    internal int Id { get; set; }
    internal readonly Pose End;
    internal readonly StepCell[] Mask;
    internal readonly int MinX, MaxX, MinZ, MaxZ;
    internal readonly double[] Station;
    internal readonly double[] Limits;
    internal readonly int[] Direction;
    internal readonly bool DoorSafe;
    internal readonly bool Spin;
    internal readonly bool Reverse;
    internal readonly bool Shunt;
    internal readonly bool Folding;
    internal bool IsFree => Id == -1;
    internal double Length => Station[^1];
    private readonly Body[][] samples;

    internal DriveMotion(Chassis car, Pose end, Func<double, int, Body> sample, int count, bool doorSafe,
        bool reverse = false, bool spin = false, bool shunt = false, bool folding = false)
    {
        End = end;
        DoorSafe = doorSafe; Reverse = reverse; Spin = spin; Shunt = shunt; Folding = folding;
        int sections = car.Flex ? car.Length : 1;
        var frames = new List<Body[]>();
        var stations = new List<double>();
        var limits = new List<double>();
        var signs = new List<int>();
        var footprint = new HashSet<StepCell>();
        var roll = new double[sections];
        double distance = 0;
        Body[] previous = null;
        for (int k = 0; k <= count; k++)
        {
            double u = (double)k / count;
            var frame = new Body[sections];
            for (int i = 0; i < sections; i++) frame[i] = sample(u, i);
            double step = 0, curvature = 0;
            int direction = reverse ? -1 : 1;
            if (previous != null)
            {
                var a = car.Flex ? (previous[0].Centre + previous[^1].Centre) * .5 : previous[0].Centre;
                var b = car.Flex ? (frame[0].Centre + frame[^1].Centre) * .5 : frame[0].Centre;
                step = (b - a).Length;
                if (folding)
                    for (int i = 0; i < sections; i++) step = Math.Max(step, (frame[i].Centre - previous[i].Centre).Length);
                for (int i = 0; i < sections; i++)
                {
                    var old = previous[i]; var now = frame[i];
                    double yaw = DriveGeometry.Delta(old.Angle, now.Angle);
                    double travel = DriveGeometry.Dot(now.Centre - old.Centre, Point2.Axis(old.Angle + yaw * .5));
                    roll[i] += travel;
                    frame[i] = now with { Angle = old.Angle + yaw, Roll = roll[i] };
                    if (i == 0 && Math.Abs(travel) > .0001) direction = travel < 0 ? -1 : 1;
                    double radius = car.Flex ? .45 : Math.Max(car.HalfWidth, car.HalfLength);
                    if (spin || folding) step = Math.Max(step, Math.Abs(yaw) * radius);
                    if (step > 1e-8) curvature = Math.Max(curvature, Math.Abs(yaw) / step);
                }
                if (step < 1e-7 && k < count) continue; // discard stationary steering phases
                step = Math.Max(step, 1e-7);
                distance += step;
            }
            frames.Add(frame); stations.Add(distance);
            limits.Add(spin ? .72 : curvature < .001 ? double.PositiveInfinity : Math.Sqrt(2.3 / curvature));
            signs.Add(direction);
            previous = frame;
            foreach (var body in frame)
                DriveGeometry.Footprint(footprint, body.Centre, body.Angle, car.HalfLength + .008, car.Flex ? .485 : car.HalfWidth + .008, car.Flex);
            // The telescopic drawbar occupies space too. Follow the same
            // corner geometry as the rendered hinge in a folding manoeuvre.
            if (car.Flex)
                for (int i = 1; i < frame.Length; i++)
                {
                    var a = frame[i - 1].Centre;
                    var b = frame[i].Centre;
                    var joint = (a + b) * .5;
                    if (folding && Math.Abs(a.X - b.X) > .001 && Math.Abs(a.Z - b.Z) > .001)
                    {
                        var corner = reverse ? frames[0][i].Centre : frames[0][i - 1].Centre;
                        double span = Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z);
                        var v = (a - corner).Length > span * .5 ? a : b;
                        var delta = corner - v;
                        joint = delta.Length < 1e-7 ? corner : v + delta * Math.Min(1, span * .5 / delta.Length);
                    }
                    CoverLink(a, joint);
                    CoverLink(b, joint);
                }

            void CoverLink(Point2 from, Point2 to)
            {
                int intervals = Math.Max(1, (int)Math.Ceiling((to - from).Length / .12));
                for (int k = 0; k <= intervals; k++)
                    DriveGeometry.Footprint(footprint, from + (to - from) * ((double)k / intervals), 0, .12, .14, true);
            }
        }
        samples = frames.ToArray(); Station = stations.ToArray(); Limits = limits.ToArray(); Direction = signs.ToArray(); Mask = footprint.ToArray();
        MinX = Mask.Min(c => c.X); MaxX = Mask.Max(c => c.X); MinZ = Mask.Min(c => c.Z); MaxZ = Mask.Max(c => c.Z);
    }

    internal Body Sample(double at, int section = 0)
    {
        at = Math.Clamp(at, 0, Length);
        int i = Array.BinarySearch(Station, at);
        if (i >= 0) return samples[i][section];
        i = ~i; int prev = i - 1;
        var a = samples[prev][section]; var b = samples[i][section];
        double t = (at - Station[prev]) / (Station[i] - Station[prev]);
        return new(a.Centre + (b.Centre - a.Centre) * t, a.Angle + (b.Angle - a.Angle) * t,
            a.Steering + (b.Steering - a.Steering) * t, a.Roll + (b.Roll - a.Roll) * t);
    }
    internal Pose To(Pose p) => End.Shift(p.Head);

    internal static DriveMotion Free(Chassis car, Pose end, Body[][] frames, bool reverse, bool spin)
        => new(car, end, (t, i) => frames[Math.Clamp((int)Math.Round(t * (frames.Length - 1)), 0, frames.Length - 1)][i],
            frames.Length - 1, !car.Wide, reverse, spin) { Id = -1 };

    internal Body[][] Frames() => samples;

    // The exact generated geometry is stored for free segments. Legacy
    // primitives keep their stable IDs so existing travelling saves still load.
    internal string SaveFree()
    {
        var values = new List<string> { Reverse ? "1" : "0", Spin ? "1" : "0" };
        foreach (var frame in samples)
            foreach (var body in frame)
            {
                values.Add(body.Centre.X.ToString("R", CultureInfo.InvariantCulture));
                values.Add(body.Centre.Z.ToString("R", CultureInfo.InvariantCulture));
                values.Add(body.Angle.ToString("R", CultureInfo.InvariantCulture));
                values.Add(body.Steering.ToString("R", CultureInfo.InvariantCulture));
            }
        return string.Join(" ", values);
    }

    internal static DriveMotion RestoreFree(Chassis car, Pose end, string data)
    {
        var values = data.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int sections = car.Flex ? car.Length : 1, stride = sections * 4;
        if (values.Length < 2 + 2 * stride || (values.Length - 2) % stride != 0)
            throw new FormatException("Invalid saved wagon manoeuvre");
        var frames = new Body[(values.Length - 2) / stride][];
        int offset = 2;
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = new Body[sections];
            for (int j = 0; j < sections; j++)
            {
                double x = Next(), z = Next(), angle = Next(), steer = Next();
                frames[i][j] = new(new(x, z), angle, steer, 0);
            }
        }
        return Free(car, end, frames, values[0] == "1", values[1] == "1");
        double Next() => double.Parse(values[offset++], CultureInfo.InvariantCulture);
    }

    internal static DriveMotion Legacy(Chassis car, Pose p, Motion m)
    {
        var end = m.To(p);
        return new DriveMotion(car, end, (t, i) => m.Sample(t, i), m.Turning ? 128 : 16,
            !car.Wide && (!m.Turning || m.Folding), m.Backing, m.Kind is Move.SpinLeft or Move.SpinRight,
            m.Kind is Move.ShuntLeft or Move.ShuntRight, m.Folding && m.Turning)
        { Id = (int)m.Kind };
    }

    internal static DriveMotion Straight(Chassis car, Pose p, bool reverse)
    {
        var end = p.Shift(DriveGeometry.Axes[p.D] * (reverse ? -1 : 1));
        double angle = DriveGeometry.Angle(p.D);
        return new DriveMotion(car, end, (t, i) =>
        {
            var a = car.Flex ? DriveGeometry.Part(p, i) : DriveGeometry.Centre(p, car);
            var b = car.Flex ? DriveGeometry.Part(end, i) : DriveGeometry.Centre(end, car);
            return new Body(a + (b - a) * t, angle, 0, 0);
        }, 8, !car.Wide && p.D < 4, reverse);
    }

    // Several short alternating forward/reverse arcs permit a low-speed
    // multi-point turn in a narrow aisle without adding a pivot upgrade.
    internal static DriveMotion MultiPoint(Chassis car, Pose p, Pose end, double radius, int firstSign, int pieces)
    {
        double initial = DriveGeometry.Angle(p.D);
        double turn = DriveGeometry.Delta(initial, DriveGeometry.Angle(end.D));
        double signTurn = Math.Sign(turn);
        var f = Point2.Axis(initial);
        var g = Point2.Axis(initial + turn);
        Point2 Arc(double a, double b, int sign)
        {
            return new Point2(Math.Sin(b) - Math.Sin(a), Math.Cos(a) - Math.Cos(b)) * (radius * sign * signTurn);
        }
        Point2 middle = default;
        for (int i = 0; i < pieces; i++) middle += Arc(initial + turn * i / pieces, initial + turn * (i + 1) / pieces, firstSign * (i % 2 == 0 ? 1 : -1));
        var centre = DriveGeometry.Centre(p, car);
        var offset = DriveGeometry.Centre(end, car) - centre - middle;
        double den = DriveGeometry.Cross(f, g);
        double before = DriveGeometry.Cross(offset, g) / den, after = DriveGeometry.Cross(f, offset) / den;
        if (Math.Abs(before) > 1.65 || Math.Abs(after) > 1.65) return null;
        return new DriveMotion(car, end, (u, section) =>
        {
            double t = u * (pieces + 2);
            Point2 pos = centre + f * (before * Math.Min(1, t));
            double angle = initial, steer = 0;
            for (int i = 0; i < pieces; i++)
            {
                double place = Math.Clamp(t - i - 1, 0, 1);
                if (place <= 0) break;
                double next = initial + turn * (i + place) / pieces;
                int sign = firstSign * (i % 2 == 0 ? 1 : -1);
                pos += Arc(angle, next, sign); angle = next;
                double axle = car.Wide ? .57 : car.Model == 3 ? .94 : .53;
                steer = signTurn * sign * Math.Atan((car.Steering >= 2 ? axle : axle * 2) / radius);
            }
            pos += g * (after * Math.Clamp(t - pieces - 1, 0, 1));
            if (t >= pieces + 1) steer = 0;
            if (car.Flex)
            {
                double spacing = DriveGeometry.Axes[p.D].Length + (DriveGeometry.Axes[end.D].Length - DriveGeometry.Axes[p.D].Length) * u;
                pos += Point2.Axis(angle) * ((car.Length - 1) * .5 - section) * spacing;
            }
            return new Body(pos, angle, steer, 0);
        }, (pieces + 2) * 24, false, firstSign < 0, false, true);
    }
    internal static DriveMotion Curve(Chassis car, Pose p, Pose end, bool reverse, double h1, double h2, double maxCurvature)
    {
        double a = DriveGeometry.Angle(p.D), b = DriveGeometry.Angle(end.D);
        var f = Point2.Axis(a) * (reverse ? -1 : 1); var g = Point2.Axis(b) * (reverse ? -1 : 1);
        var p0 = DriveGeometry.Centre(p, car); var p3 = DriveGeometry.Centre(end, car);
        var p1 = p0 + f * h1; var p2 = p3 - g * h2;
        Point2 Velocity(double t)
        {
            double r = 1 - t;
            return (p1 - p0) * (3 * r * r) + (p2 - p1) * (6 * r * t) + (p3 - p2) * (3 * t * t);
        }
        double Curvature(double t)
        {
            var v = Velocity(t);
            var acceleration = (p2 - p1 * 2 + p0) * (6 * (1 - t)) + (p3 - p2 * 2 + p1) * (6 * t);
            double speed = v.Length;
            return speed < 1e-6 ? double.PositiveInfinity : DriveGeometry.Cross(v, acceleration) / (speed * speed * speed);
        }
        for (int i = 0; i <= 32; i++)
            if (Math.Abs(Curvature(i / 32.0)) > maxCurvature) return null;
        return new DriveMotion(car, end, (t, i) =>
        {
            double r = 1 - t;
            var centre = p0 * (r * r * r) + p1 * (3 * r * r * t) + p2 * (3 * r * t * t) + p3 * (t * t * t);
            var v = Velocity(t) * (reverse ? -1 : 1);
            double heading = Math.Atan2(v.Z, v.X);
            double axle = car.Wide ? .57 : car.Model == 3 ? .94 : .53;
            double steer = Math.Atan((car.Steering >= 2 ? axle : axle * 2) * Curvature(t) * (reverse ? -1 : 1));
            if (car.Flex)
            {
                double spacing = DriveGeometry.Axes[p.D].Length + (DriveGeometry.Axes[end.D].Length - DriveGeometry.Axes[p.D].Length) * t;
                centre += Point2.Axis(heading) * ((car.Length - 1) * .5 - i) * spacing;
            }
            return new Body(centre, heading, steer, 0);
        }, 80, false, reverse);
    }
}

internal static class DriveMoves
{
    private static readonly ConcurrentDictionary<(Chassis, int, int), DriveMotion[]> options = new();
    internal static DriveMotion[] For(Chassis c, Pose p) => options.GetOrAdd((c, p.D, p.B), key => Build(key.Item1, key.Item2, key.Item3));

    private static DriveMotion[] Build(Chassis car, int d, int b)
    {
        var p = new Pose(0, 0, d, b);
        var result = new List<DriveMotion>();
        if (d < 4 && b < 4)
            foreach (var motion in RouteSearch.Moves(car, p))
            {
                // Retain tight articulated motion, pivots and shunts. The regular
                // turning primitives below join at a common tangent.
                if (motion.Folding || motion.Kind >= Move.ShuntLeft || motion.Turning)
                    result.Add(DriveMotion.Legacy(car, p, motion));
            }
        if (d != b) return result.ToArray();
        for (int back = 0; back < 2; back++)
        {
            var straight = DriveMotion.Straight(car, p, back != 0);
            straight.Id = 100 + back;
            result.Add(straight);
            // Lane changes join the same heading after an S-shaped movement.
            // These templates also let the map-wide reachability flood account
            // for the most common continuous lateral manoeuvres cheaply.
            double laneAxle = car.Wide ? .57 : car.Model == 3 ? .94 : .53;
            double laneRadius = (car.Steering >= 2 ? 1 : 2) * laneAxle /
                Math.Tan((car.Steering >= 2 ? 42 : car.Steering == 1 ? 45 : 27) * Math.PI / 180);
            var axis = DriveGeometry.Axes[d] * (back == 0 ? 1 : -1);
            var side = new Point2(-axis.Z, axis.X);
            foreach (int sign in new[] { -1, 1 })
                for (int stride = 2; stride <= 7; stride++)
                {
                    var end = p.Shift(axis * stride + side * sign);
                    var lane = DriveMotion.Curve(car, p, end, back != 0, axis.Length * stride * .38,
                        axis.Length * stride * .38, 1 / (laneRadius * .88));
                    if (lane == null) continue;
                    lane.Id = 40000 + back * 100 + (sign == 1 ? 10 : 0) + stride;
                    result.Add(lane);
                    break;
                }
            // Generate 45 and 90 degree curves with lattice endpoints and
            // check both endpoint tangents and the steering radius.
            foreach (int turn in new[] { -2, -1, 1, 2 })
            {
                int nd = DriveGeometry.Turn(d, turn);
                var f = Point2.Axis(DriveGeometry.Angle(d)) * (back == 0 ? 1 : -1);
                var g = Point2.Axis(DriveGeometry.Angle(nd)) * (back == 0 ? 1 : -1);
                double axle = car.Wide ? .57 : car.Model == 3 ? .94 : .53;
                double radius = (car.Steering >= 2 ? 1 : 2) * axle / Math.Tan((car.Steering >= 2 ? 42 : car.Steering == 1 ? 45 : 27) * Math.PI / 180);
                var startCentre = DriveGeometry.Centre(p, car);
                var candidates = new List<DriveMotion>();
                int span = (int)Math.Ceiling(radius * 1.8) + 2;
                for (int x = -span; x <= span; x++)
                    for (int z = -span; z <= span; z++)
                    {
                        var end = new Pose(x, z, nd, nd);
                        var v = DriveGeometry.Centre(end, car) - startCentre;
                        double den = DriveGeometry.Cross(f, g);
                        double a = DriveGeometry.Cross(v, g) / den, beta = DriveGeometry.Cross(f, v) / den;
                        if (a < .25 || beta < .25 || Math.Max(a, beta) > Math.Min(a, beta) * 1.8) continue;
                        double angle = Math.Abs(turn) * Math.PI / 4;
                        double k = 4.0 / 3 * Math.Tan(angle / 4) / Math.Tan(angle / 2);
                        double min = radius * Math.Tan(angle / 2);
                        if (Math.Min(a, beta) < min * .8 || Math.Max(a, beta) > min + 2.5) continue;
                        // A slightly softer radius at manoeuvring speed preserves
                        // short multi-point turns without permitting an in-place spin.
                        var m = DriveMotion.Curve(car, p, end, back != 0, a * k, beta * k, 1 / (radius * .85));
                        if (m == null) continue;
                        m.Id = 1000 + back * 10000 + (turn + 2) * 2000 + (x + 20) * 40 + z + 20;
                        candidates.Add(m);
                    }
                result.AddRange(candidates.OrderBy(m => m.Length).ThenBy(m => m.Id).Take(3));
            }
        }
        // Extra manoeuvres deliberately cost more than a continuous arc.
        // Retain both approach directions so a wall on one side does not trap a wagon.
        if (car.Steering < 3)
        {
            double axle = car.Wide ? .57 : car.Model == 3 ? .94 : .53;
            double radius = (car.Steering >= 2 ? 1 : 2) * axle / Math.Tan((car.Steering >= 2 ? 42 : car.Steering == 1 ? 45 : 27) * Math.PI / 180);
            foreach (int turn in new[] { -2, -1, 1, 2 })
                foreach (int sign in new[] { -1, 1 })
                    for (int x = -1; x <= 1; x++)
                        for (int z = -1; z <= 1; z++)
                        {
                            int nd = DriveGeometry.Turn(d, turn);
                            var end = new Pose(x, z, nd, nd);
                            var m = DriveMotion.MultiPoint(car, p, end, radius, sign, 3);
                            if (m == null) continue;
                            m.Id = 30000 + (turn + 2) * 100 + (sign == 1 ? 50 : 0) + (x + 1) * 3 + z + 1;
                            result.Add(m);
                        }
        }
        return result.ToArray();
    }
}

internal readonly record struct DriveLeg(Pose From, DriveMotion Step, float Cost, float Terrain, float Clearing = 0, int Wire = 0, float Watts = 0);

internal sealed class DriveSearch
{
    private readonly RouteGrid grid;
    private readonly Chassis car;
    private readonly Pose start;
    private readonly Func<Pose, bool> goal;
    private readonly Func<Pose, float> heuristic;
    private readonly float costLimit;
    private readonly Dictionary<Pose, (float cost, DriveLeg leg)> visited = [];
    private readonly PriorityQueue<(Pose pose, float g), float> open = new();
    internal List<DriveLeg> Result { get; private set; }
    internal bool Done { get; private set; }
    internal DriveSearch(RouteGrid grid, Chassis car, Pose start, Func<Pose, bool> goal, Func<Pose, float> heuristic, float costLimit = float.PositiveInfinity)
    {
        this.grid = grid; this.car = car; this.start = start; this.goal = goal; this.heuristic = heuristic;
        this.costLimit = costLimit;
        visited[start] = (0, default); open.Enqueue((start, 0), 0);
    }
    internal static float Terrain(RouteGrid grid, Chassis car, Pose p, DriveMotion m)
    {
        byte slow = 0; bool door = false;
        foreach (var cell in m.Mask)
        {
            byte b = grid.At(p.X + cell.X, p.Z + cell.Z);
            if (b == RouteGrid.Blocked || (b == RouteGrid.Door && !m.DoorSafe)) return -1;
            if (b == RouteGrid.Door) door = true;
            else if (b < RouteGrid.Tree && b > slow) slow = b;
        }
        return 1 + slow / 13f * (1 - car.Wheels * .25f) + (door ? .18f : 0);
    }
    internal void Advance(int budget)
    {
        while (!Done && budget-- > 0)
        {
            if (!open.TryDequeue(out var n, out _)) { Done = true; return; }
            var p = n.pose; if (n.g > visited[p].cost) continue;
            if (DriveGeometry.CanPark(grid, car, p) && goal(p))
            {
                Done = true; Result = [];
                while (p != start) { var link = visited[p].leg; Result.Add(link); p = link.From; }
                Result.Reverse(); return;
            }
            foreach (var m in DriveMoves.For(car, p))
            {
                float ground = Terrain(grid, car, p, m);
                if (ground < 0) continue;
                Pose next = m.To(p);
                if ((uint)next.X >= (uint)grid.Width || (uint)next.Z >= (uint)grid.Height) continue;
                float cut = grid.TreeCost(p, m);
                float cost = (float)m.Length * ground * (m.Reverse ? 1.35f : 1f) + (m.Shunt ? 2.0f : m.Spin ? 1.5f : 0) + cut;
                float g = n.g + cost * grid.Toll(next.X, next.Z);
                if (g + heuristic(next) > costLimit) continue;
                if (visited.TryGetValue(next, out var old) && old.cost <= g) continue;
                visited[next] = (g, new(p, m, cost, ground, cut)); open.Enqueue((next, g), g + heuristic(next));
            }
        }
    }
}

// Velocity is solved for the entire trip. The time profile is deterministic,
// allowing saves to store only the travelled time and the original route.
internal sealed class DriveSchedule
{
    private readonly double[][] times;
    private readonly double[][] speeds;
    private readonly double[] ends;
    private readonly DriveLeg[] route;
    private readonly double[,] rollBefore;
    private readonly double[,] angleBefore;
    internal bool Valid { get; private set; } = true;
    internal double Duration => ends[^1];
    internal int LegAt(double clock) { int i = Array.BinarySearch(ends, clock); return Math.Min(ends.Length - 1, i >= 0 ? i : ~i); }
    internal double End(int leg) => ends[leg];
    internal double Start(int leg) => leg == 0 ? 0 : ends[leg - 1];

    internal DriveSchedule(DriveLeg[] route, Chassis car, double speed, DriveSchedule previous = null, int freezeLeg = 0, double freezeClock = 0, List<double> savedTimes = null, List<double> savedSpeeds = null)
    {
        this.route = route;
        int n = route.Length, sections = car.Flex ? car.Length : 1;
        ends = new double[n]; times = new double[n][]; speeds = new double[n][];
        rollBefore = new double[n, sections]; angleBefore = new double[n, sections];
        var limits = new List<double> { 0 }; var steps = new List<double>(); var knots = new int[n + 1];
        for (int i = 0; i < n; i++)
        {
            var m = route[i].Step;
            double max = speed / route[i].Terrain * (m.Reverse ? .74 : 1);
            double first = Math.Min(max, m.Limits[0]);
            limits[^1] = Math.Min(limits[^1], first);
            if (i > 0)
            {
                var prev = route[i - 1].Step;
                if (prev.Direction[^1] != m.Direction[1] || prev.Spin || m.Spin) limits[^1] = 0;
                for (int j = 0; j < sections; j++)
                {
                    var a = prev.Sample(0, j); var b = prev.Sample(prev.Length, j);
                    rollBefore[i, j] = rollBefore[i - 1, j] + b.Roll;
                    angleBefore[i, j] = angleBefore[i - 1, j] + b.Angle - a.Angle;
                }
            }
            for (int j = 1; j < m.Station.Length; j++)
            {
                steps.Add(m.Station[j] - m.Station[j - 1]);
                limits.Add(Math.Min(max, m.Limits[j]));
                if (j > 1 && m.Direction[j] != m.Direction[j - 1]) limits[^2] = 0;
            }
            knots[i + 1] = limits.Count - 1;
        }
        limits[^1] = 0;
        const double acceleration = 1.8;
        var globalTimes = new double[limits.Count];
        int frozen = 0;
        if (savedTimes is { Count: > 0 } && savedSpeeds is { Count: > 0 })
        {
            // A live splice preserves part of the old velocity profile. Store
            // those exact knots so reloading cannot move the wagon on a new clock.
            if (savedTimes.Count != limits.Count || savedSpeeds.Count != limits.Count)
                throw new ArgumentException("Wagon velocity profile does not match its saved route");
            for (int k = 0; k < limits.Count; k++)
            {
                globalTimes[k] = savedTimes[k];
                limits[k] = savedSpeeds[k];
            }
        }
        else
        {
            // A changed destination may only change behaviour after the next
            // sample on the current manoeuvre. All motion before it is locked.
            if (previous != null)
            {
                int local = Array.BinarySearch(previous.times[freezeLeg], freezeClock);
                local = local < 0 ? ~local : local;
                local = Math.Clamp(local, 0, previous.times[freezeLeg].Length - 1);
                frozen = knots[freezeLeg] + local;
            }
            for (int k = limits.Count - 2; k >= frozen; k--)
                limits[k] = Math.Min(limits[k], Math.Sqrt(limits[k + 1] * limits[k + 1] + 2 * acceleration * steps[k]));
            if (previous != null)
            {
                var priorTimes = previous.ExportTimes();
                var priorSpeeds = previous.ExportSpeeds();
                if (frozen >= priorSpeeds.Count || priorSpeeds[frozen] > limits[frozen] + 1e-7)
                {
                    // Not enough stopping distance for this junction. The
                    // caller will try a later pose while the vehicle keeps moving.
                    Valid = false;
                    return;
                }
                for (int k = 0; k <= frozen; k++)
                {
                    limits[k] = priorSpeeds[k];
                    globalTimes[k] = priorTimes[k];
                }
            }
            for (int k = frozen + 1; k < limits.Count; k++)
            {
                limits[k] = Math.Min(limits[k], Math.Sqrt(limits[k - 1] * limits[k - 1] + 2 * acceleration * steps[k - 1]));
                double sum = limits[k - 1] + limits[k];
                globalTimes[k] = globalTimes[k - 1] + (sum > 1e-8 ? 2 * steps[k - 1] / sum : 2 * Math.Sqrt(steps[k - 1] / acceleration));
            }
        }
        for (int i = 0; i < n; i++)
        {
            int count = knots[i + 1] - knots[i] + 1;
            times[i] = new double[count];
            speeds[i] = new double[count];
            for (int j = 0; j < count; j++)
            {
                times[i][j] = globalTimes[knots[i] + j];
                speeds[i][j] = limits[knots[i] + j];
            }
            ends[i] = times[i][^1];
        }
    }

    internal List<double> ExportTimes() => times.SelectMany((points, i) => i == 0 ? points : points.Skip(1)).ToList();
    internal List<double> ExportSpeeds() => speeds.SelectMany((points, i) => i == 0 ? points : points.Skip(1)).ToList();
    internal double Distance(int leg, double clock)
    {
        var t = times[leg]; var m = route[leg].Step;
        if (clock <= t[0]) return 0; if (clock >= t[^1]) return m.Length;
        int i = Array.BinarySearch(t, clock);
        if (i >= 0) return m.Station[i];
        i = ~i; int prev = i - 1;
        double dt = clock - t[prev], duration = t[i] - t[prev];
        double v0 = speeds[leg][prev], v1 = speeds[leg][i];
        double frac = v0 + v1 > 1e-8 ? (v0 * dt + .5 * (v1 - v0) * dt * dt / duration) / (m.Station[i] - m.Station[prev]) : dt / duration;
        return m.Station[prev] + Math.Clamp(frac, 0, 1) * (m.Station[i] - m.Station[prev]);
    }
    internal double SpeedAt(int leg, double clock)
    {
        var t = times[leg];
        if (clock <= t[0]) return speeds[leg][0];
        if (clock >= t[^1]) return speeds[leg][^1];
        int i = Array.BinarySearch(t, clock);
        if (i >= 0) return speeds[leg][i];
        i = ~i;
        double fraction = (clock - t[i - 1]) / (t[i] - t[i - 1]);
        return speeds[leg][i - 1] + (speeds[leg][i] - speeds[leg][i - 1]) * fraction;
    }
    internal Body Sample(int leg, double clock, int section, out double yaw)
    {
        var m = route[leg].Step;
        double distance = Distance(leg, clock);
        var body = m.Sample(distance, section);
        // Blend steering across connected primitives before the actual bend.
        // Reversals retain their scheduled stop.
        double steering = body.Steering;
        const double blendDistance = .28;
        if (leg > 0 && distance < blendDistance && route[leg - 1].Step.Direction[^1] == m.Direction[1])
        {
            var previous = route[leg - 1].Step;
            double boundary = (previous.Sample(previous.Length, section).Steering + m.Sample(0, section).Steering) * .5;
            double u = Math.Clamp(distance / blendDistance, 0, 1);
            steering = boundary + (steering - boundary) * u;
        }
        if (leg + 1 < route.Length && m.Length - distance < blendDistance && m.Direction[^1] == route[leg + 1].Step.Direction[1])
        {
            var next = route[leg + 1].Step;
            double boundary = (m.Sample(m.Length, section).Steering + next.Sample(0, section).Steering) * .5;
            double u = Math.Clamp((m.Length - distance) / blendDistance, 0, 1);
            steering = boundary + (steering - boundary) * u;
        }
        body = body with { Steering = steering };
        yaw = angleBefore[leg, section] + body.Angle - m.Sample(0, section).Angle;
        return body with { Centre = body.Centre + route[leg].From.Head, Roll = body.Roll + rollBefore[leg, section] };
    }
}
