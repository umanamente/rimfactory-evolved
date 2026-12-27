using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Wagons;

// No Verse or Unity objects. Coordinates are relative to cell centres, +Z north.
internal readonly record struct Point2(double X, double Z)
{
    internal double Length => Math.Sqrt(X * X + Z * Z);
    public static Point2 operator +(Point2 a, Point2 b) => new(a.X + b.X, a.Z + b.Z);
    public static Point2 operator -(Point2 a, Point2 b) => new(a.X - b.X, a.Z - b.Z);
    public static Point2 operator *(Point2 a, double n) => new(a.X * n, a.Z * n);
    internal static Point2 Axis(double angle) => new(Math.Cos(angle), Math.Sin(angle));
}

internal readonly record struct Chassis(int Model, int Steering, int Wheels)
{
    internal int Length => Model == 3 ? 3 : 2;
    internal bool Wide => Model == 1;
    internal bool Flex => !Wide && Steering >= 4;
    internal double HalfWidth => Wide ? .96 : Model == 2 ? .45 : .46;
    internal double HalfLength => Wide ? .95 : Model == 2 ? .92 : 1.4;
}

internal readonly record struct Pose(int X, int Z, int D, int B)
{
    internal static readonly Point2[] Axes = [new(1, 0), new(0, 1), new(-1, 0), new(0, -1)];
    internal Point2 Head => new(X, Z);
    internal Point2 Forward => Axes[D];
    internal Point2 Part(int i) => i == 0 ? Head : i == 1 ? Head - Forward : Head - Forward - Axes[B];
    internal Point2 Centre(Chassis car) => car.Wide ? Head + new Point2(.5, .5)
        : (Head + Part(car.Length - 1)) * .5;
    internal Pose Shift(Point2 delta) => this with { X = X + (int)Math.Round(delta.X), Z = Z + (int)Math.Round(delta.Z) };
    internal int Index(int width) => ((X + Z * width) << 4) | D << 2 | B;
    internal static Pose Decode(int id, int width) => new((id >> 4) % width, (id >> 4) / width, id >> 2 & 3, id & 3);
    internal Pose Reverse(Chassis car)
    {
        int d = (B + 2) & 3;
        return new Pose(X, Z, d, (D + 2) & 3).Shift(Part(car.Length - 1) - Head);
    }
}

internal enum Move : byte { Forward, Reverse, ArcLeft, ArcRight, ShuntLeft, ShuntRight, SpinLeft, SpinRight, BendLeft, BendRight, BackLeft, BackRight }
internal readonly record struct Body(Point2 Centre, double Angle, double Steering, double Roll);
internal readonly record struct StepCell(int X, int Z);

internal sealed class Motion
{
    internal readonly Move Kind;
    internal readonly Pose End;
    internal readonly StepCell[] Mask;
    internal readonly float Cost;
    internal readonly bool Turning, Folding, Backing;
    private readonly Chassis car;
    private readonly Pose start;
    private readonly double turn, angle, radius, offset, padIn, padOut;
    private const double Quarter = Math.PI / 2;
    internal const double Extension = .45;

    internal Motion(Chassis car, int d, int b, Move move)
    {
        this.car = car;
        Kind = move;
        Backing = move is Move.Reverse or Move.BackLeft or Move.BackRight;
        Folding = car.Flex && (move >= Move.BendLeft || move <= Move.Reverse);
        start = new Pose(0, 0, d, b);
        turn = move <= Move.Reverse ? 0 : (int)move % 2 == 0 ? 1 : -1;
        Turning = turn != 0 || d != b;
        angle = d * Quarter;
        int nd = (d + (int)turn + 4) & 3;
        Point2 f = start.Forward, g = Pose.Axes[nd];
        if (Folding)
        {
            Pose p = Backing ? start.Reverse(car) : start;
            int next = (p.D + (int)turn + 4) & 3;
            Pose e = p.Shift(Pose.Axes[next]) with { D = next, B = car.Length == 2 ? next : p.D };
            End = Backing ? e.Reverse(car) : e;
            Cost = Turning ? 3.1f : 1f;
            var cells = new HashSet<StepCell>();
            for (int i = 0; i < car.Length; i++)
            {
                cells.Add(Cell(start.Part(i)));
                cells.Add(Cell(End.Part(i)));
            }
            Mask = [.. cells];
            return;
        }
        if (!Turning)
        {
            End = start.Shift(f * (Backing ? -1 : 1));
            Cost = Backing ? 1.35f : 1;
        }
        else if (move is Move.SpinLeft or Move.SpinRight)
        {
            End = (start with { D = nd, B = nd }).Shift(car.Wide ? default : car.Length == 2 ? g : g - f);
            Cost = 2.4f;
        }
        else
        {
            bool dual = car.Steering >= 2;
            double axle = car.Model == 3 ? .94 : car.Wide ? .57 : .53;
            offset = dual ? 0 : axle;
            radius = (dual ? 1 : 2) * axle / Math.Tan((dual ? 42 : car.Steering == 1 ? 45 : 27) * Math.PI / 180);
            double reach = radius * (Shunt ? 2 - Math.Sqrt(3) : 1);
            double half = car.Wide ? 0 : (car.Length - 1) * .5;
            int dx = (int)Math.Ceiling(reach - offset - half);
            int dz = (int)Math.Ceiling(reach + offset + half);
            padIn = dx + half - reach + offset;
            padOut = dz - half - reach - offset;
            End = (start with { D = nd, B = nd }).Shift(f * dx + g * dz);
            Cost = (float)(padIn + padOut + radius * Quarter + (Shunt ? 3 : .3));
        }
        Mask = Swept();
    }

    private bool Shunt => Kind is Move.ShuntLeft or Move.ShuntRight;
    private static StepCell Cell(Point2 p) => new((int)p.X, (int)p.Z);
    internal Pose To(Pose origin) => End.Shift(origin.Head);
    private static double Ease(double u) => u * u * (3 - 2 * u);
    internal Body Sample(double u, int section = 0)
    {
        u = Math.Clamp(u, 0, 1);
        Point2 pos = start.Centre(car);
        if (Folding)
        {
            Point2 a = start.Part(section), b = End.Part(section), delta = b - a;
            int i = Backing ? car.Length - 1 - section : section;
            double lag = Turning ? Extension : 0;
            double t = Math.Clamp((u - .2) / .6, 0, 1) * (1 + lag * (car.Length - 1)) - lag * i;
            double dist = Turning ? Math.Clamp(t, 0, 1) : u;
            Point2 facing = delta * (Backing ? -1 : 1);
            double from = section == car.Length - 1 ? start.B * Quarter : angle;
            double da = Math.Atan2(facing.Z, facing.X) - from;
            da = Math.Atan2(Math.Sin(da), Math.Cos(da));
            double to = (section == car.Length - 1 ? End.B : End.D) * Quarter;
            double exit = to - from - da;
            exit = Math.Atan2(Math.Sin(exit), Math.Cos(exit));
            double heading = from + da * Ease(Math.Min(1, u / .2)) + exit * Ease(Math.Max(0, (u - .8) / .2));
            return new Body(a + delta * dist, heading, 0, Backing ? -dist : dist);
        }
        if (!Turning) return new Body(pos + start.Forward * (Backing ? -u : u), angle, 0, Backing ? -u : u);
        if (radius == 0)
        {
            double v = Ease(u);
            double heading = angle + turn * Quarter * v;
            Point2 centre = pos + (End.Centre(car) - pos) * v;
            if (car.Flex && section >= 0) centre += Point2.Axis(heading) * ((car.Length - 1) * .5 - section);
            return new Body(centre, heading, 0, 0);
        }
        Point2 f = start.Forward, g = Pose.Axes[End.D];
        double a0 = 0, travel = padIn * Math.Min(1, u / .18);
        pos += f * travel;
        double steering = 0;
        int n = Shunt ? 3 : 1;
        for (int i = 0; i < n; i++)
        {
            int sign = i % 2 == 0 ? 1 : -1;
            double t = (u - .18) / .64 * n - i;
            if (t <= 0) break;
            double da = Quarter / n * Ease(Math.Clamp((t - .14) / .86, 0, 1));
            double a1 = a0 + da;
            pos += f * (sign * radius * (Math.Sin(a1) - Math.Sin(a0))) + g * (sign * radius * (Math.Cos(a0) - Math.Cos(a1)));
            travel += sign * radius * da;
            double blend = Ease(Math.Min(1, t / .14));
            steering = turn * sign * (car.Steering >= 2 ? 42 : car.Steering == 1 ? 45 : 27) * Math.PI / 180 * (i == 0 ? blend : 2 * blend - 1);
            a0 = a1;
        }
        double after = Math.Clamp((u - .82) / .18, 0, 1);
        pos += (f * (Math.Cos(a0) - 1) + g * Math.Sin(a0)) * offset + g * (after * padOut);
        return new Body(pos, angle + turn * a0, steering * (1 - after), travel + after * padOut);
    }

    // Stencils are cached by chassis and heading, never sampled during A* expansion.
    private StepCell[] Swept()
    {
        HashSet<StepCell> hits = [];
        int samples = Turning ? 160 : 2;
        for (int i = 0; i <= samples; i++)
        {
            Body q = Sample((double)i / samples, -1);
            double c = Math.Cos(q.Angle), s = Math.Sin(q.Angle), cx = Math.Abs(c), sy = Math.Abs(s);
            double l = car.HalfLength + .004, w = car.HalfWidth + .004, r = (cx + sy) * .5;
            for (int x = (int)Math.Floor(q.Centre.X) - 2; x <= q.Centre.X + 2.1; x++)
                for (int z = (int)Math.Floor(q.Centre.Z) - 2; z <= q.Centre.Z + 2.1; z++)
                {
                    double a = x - q.Centre.X, b = z - q.Centre.Z;
                    if (Math.Abs(a) < .5 + cx * l + sy * w && Math.Abs(b) < .5 + sy * l + cx * w &&
                        Math.Abs(a * c + b * s) < l + r && Math.Abs(-a * s + b * c) < w + r) hits.Add(new StepCell(x, z));
                }
        }
        return [.. hits];
    }
}

internal sealed class RouteGrid(int width, int height, byte[] terrain, Dictionary<int, float> clearing = null)
{
    internal const byte Blocked = 255, Door = 254, Transit = 253, Tree = 252;
    internal readonly int Width = width, Height = height;
    internal readonly byte[] Cells = terrain;
    internal bool HasTrees => clearing is { Count: > 0 };
    // Where a wagon with little energy can charge, and how much further all other cells seem to be. Only the search sees it, not the price of a leg.
    private bool[] charged;
    private float toll = 1;
    internal RouteGrid Along(bool[] cells, float factor) => new(Width, Height, Cells, clearing) { charged = cells, toll = factor };
    internal float Toll(int x, int z) => charged == null || charged[z * Width + x] ? 1 : toll;
    internal byte At(int x, int z) => (uint)x < (uint)Width && (uint)z < (uint)Height ? Cells[z * Width + x] : Blocked;
    internal float TreeCost(int x, int z) => clearing?.GetValueOrDefault(z * Width + x) ?? 0;
    internal float TreeCost(Pose p, DriveMotion m)
    {
        if (!HasTrees) return 0;
        float cost = 0;
        foreach (var offset in m.Mask)
            if (At(p.X + offset.X, p.Z + offset.Z) == Tree) cost += TreeCost(p.X + offset.X, p.Z + offset.Z);
        return cost;
    }
    internal RouteGrid WithoutTrees()
    {
        if (!HasTrees) return this;
        var copy = (byte[])Cells.Clone();
        foreach (int index in clearing.Keys) copy[index] = Blocked;
        return new(Width, Height, copy) { charged = charged, toll = toll };
    }
    internal bool CanPark(Chassis car, Pose p)
    {
        if (p.D != p.B) return false;
        for (int i = 0; i < (car.Wide ? 4 : car.Length); i++)
        {
            Point2 v = car.Wide ? p.Head + new Point2(i & 1, i >> 1) : p.Part(i);
            if (At((int)v.X, (int)v.Z) >= Transit) return false;
        }
        return true;
    }
    internal float Cost(Chassis car, Pose p, Motion m)
    {
        byte slow = 0; bool door = false;
        foreach (var a in m.Mask)
        {
            byte b = At(p.X + a.X, p.Z + a.Z);
            if (b == Blocked || b == Tree || b == Door && (car.Wide || m.Turning && !m.Folding)) return -1;
            if (b == Door) door = true;
            else if (b < Transit && b > slow) slow = b;
        }
        return m.Cost * (1 + slow / 13f * (1 - car.Wheels * .25f)) + (door ? .4f : 0);
    }
}

internal sealed class RouteSearch
{
    internal readonly record struct Leg(Pose From, Motion Step, float Cost);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Chassis, int, int), Motion[]> Options = new();
    internal static Motion[] Moves(Chassis car, Pose pos) => Options.GetOrAdd((car, pos.D, pos.B), static key =>
    {
        var (c, d, b) = key;
        var result = new List<Motion>();
        for (Move m = 0; m <= Move.BackRight; m++)
        {
            if (c.Flex && m > Move.Reverse && m < Move.BendLeft && (d != b || m < Move.SpinLeft)) continue;
            if (!c.Flex && m >= Move.BendLeft) continue;
            if (c.Steering < 3 && m is Move.SpinLeft or Move.SpinRight) continue;
            result.Add(new Motion(c, d, b, m));
        }
        return result.ToArray();
    });
    private readonly RouteGrid grid;
    private readonly Chassis car;
    private readonly Pose start;
    private readonly Func<Pose, bool> goal;
    private readonly Func<Pose, float> heuristic;
    private readonly Dictionary<Pose, (float cost, Leg leg)> visited = [];
    private readonly PriorityQueue<(Pose pose, float g), float> open = new();
    internal List<Leg> Result { get; private set; }
    internal bool Done { get; private set; }
    internal RouteSearch(RouteGrid grid, Chassis car, Pose start, Func<Pose, bool> goal, Func<Pose, float> heuristic)
    {
        this.grid = grid; this.car = car; this.start = start; this.goal = goal; this.heuristic = heuristic;
        visited[start] = (0, default); open.Enqueue((start, 0), 0);
    }
    internal void Advance(int budget)
    {
        while (!Done && budget-- > 0)
        {
            if (!open.TryDequeue(out var n, out _)) { Done = true; return; }
            var p = n.pose;
            if (n.g > visited[p].cost) continue;
            if (grid.CanPark(car, p) && goal(p))
            {
                Done = true; Result = [];
                while (p != start) { var link = visited[p].leg; Result.Add(link); p = link.From; }
                Result.Reverse(); return;
            }
            foreach (var m in Moves(car, p))
            {
                float step = grid.Cost(car, p, m);
                if (step < 0) continue;
                Pose next = m.To(p); float g = n.g + step;
                if (visited.TryGetValue(next, out var old) && old.cost <= g) continue;
                visited[next] = (g, new Leg(p, m, step));
                open.Enqueue((next, g), g + heuristic(next));
            }
        }
    }
}
