using System;
using System.Collections.Generic;

namespace ProjectRimFactory.AutoMachineTool;

internal readonly record struct BeltCell(int X, int Z)
{
    internal int DirectionTo(BeltCell next) => (next.X - X, next.Z - Z) switch
    {
        (0, 1) => 0,
        (1, 0) => 1,
        (0, -1) => 2,
        (-1, 0) => 3,
        _ => throw new ArgumentException("Belt cells must share an edge.", nameof(next))
    };
}

// Everything that can be built in a cell. None of them means that the stroke stops there.
[Flags]
internal enum BeltSpace
{
    Blocked = 0,
    Free = 1,
    Wall = 2,
    Tunnel = 4,
    // Room for an entrance or an exit of a tunnel. Only counts together with Free.
    Connector = 8,
    OccupiedBelt = 16
}

internal enum BeltPart { Surface, Wall, Entrance, Tunnel, Exit }

// Keep the stroke independent of the frame rate. Only enter cells crossed by
// the pointer, including fast movements between two input events.
//
// Each cell keeps the cheapest way to reach it on the surface and underground.
// A tunnel is therefore used only where the surface is impassable, and it goes
// under a single free cell that has no room for both an exit and an entrance.
internal sealed class BeltStroke
{
    private const int Unreachable = int.MaxValue / 2, ConnectorCost = 1, TunnelCost = 2;

    private readonly record struct Step(BeltSpace Space, int Above, int Below, bool Exit, bool Entrance);

    private readonly Func<BeltCell, int, BeltSpace> inspect;
    private readonly BeltCell? origin;
    private readonly int initialDirection;
    private readonly List<BeltCell> cells;
    private readonly List<Step> steps = [];
    private readonly List<BeltPart> parts = [];
    private readonly HashSet<BeltCell> visited;
    private double x, z;

    internal BeltCell? Blocked { get; private set; }
    // The existing belt that the last section leads into.
    internal BeltCell? End { get; private set; }
    // Sections to build. The cells after them lie under an obstacle whose far side is not reached yet.
    internal int Count => parts.Count;
    internal int Length => cells.Count;
    internal bool Unfinished => Length > Count + (End.HasValue ? 1 : 0);
    internal BeltCell this[int i] => cells[i];
    internal BeltPart Part(int i) => parts[i];

    internal BeltStroke(double x, double z, int direction, BeltCell? origin, Func<BeltCell, int, BeltSpace> inspect)
    {
        this.x = x;
        this.z = z;
        this.origin = origin;
        this.inspect = inspect;
        initialDirection = direction;
        var first = new BeltCell((int)Math.Floor(x), (int)Math.Floor(z));
        cells = [first];
        visited = [first];
        steps.Add(Reach(new Step(default, 0, Unreachable, false, false), inspect(first, direction)));
        Arrange();
    }

    internal int Direction(int index)
    {
        if (index + 1 < Count) return cells[index].DirectionTo(cells[index + 1]);
        if (End is { } end) return cells[index].DirectionTo(end);
        return index > 0 ? cells[index - 1].DirectionTo(cells[index]) : initialDirection;
    }

    private static Step Reach(Step last, BeltSpace space)
    {
        bool connector = (space & (BeltSpace.Free | BeltSpace.Connector)) == (BeltSpace.Free | BeltSpace.Connector);
        int above = (space & (BeltSpace.Free | BeltSpace.Wall)) != 0 ? last.Above : Unreachable;
        int exit = connector ? last.Below + ConnectorCost : Unreachable;
        int below = (space & BeltSpace.Tunnel) != 0 ? last.Below + TunnelCost : Unreachable;
        int entrance = connector ? last.Above + ConnectorCost : Unreachable;
        return new Step(space, Math.Min(Math.Min(above, exit), Unreachable), Math.Min(Math.Min(below, entrance), Unreachable),
            exit < above, entrance < below);
    }

    // Keep the part of the stroke that ends on the surface.
    private void Arrange()
    {
        parts.Clear();
        End = null;
        int count = cells.Count;
        while (count > 0 && steps[count - 1].Above >= Unreachable) count--;
        bool below = false;
        for (int i = count - 1; i >= 0; i--)
        {
            var step = steps[i];
            if (below)
            {
                parts.Add(step.Entrance ? BeltPart.Entrance : BeltPart.Tunnel);
                below = !step.Entrance;
            }
            else
            {
                parts.Add(step.Exit ? BeltPart.Exit : (step.Space & BeltSpace.Free) != 0 ? BeltPart.Surface : BeltPart.Wall);
                below = step.Exit;
            }
        }
        parts.Reverse();
        if (count > 0 && count < cells.Count && (steps[count].Space & BeltSpace.OccupiedBelt) != 0) End = cells[count];
    }

    internal void Move(double toX, double toZ)
    {
        if (x == toX && z == toZ) return;
        int col = (int)Math.Floor(x), row = (int)Math.Floor(z);
        int targetX = (int)Math.Floor(toX), targetZ = (int)Math.Floor(toZ);
        int sx = Math.Sign(toX - x), sz = Math.Sign(toZ - z);
        double dx = Math.Abs(toX - x), dz = Math.Abs(toZ - z);
        while (col != targetX || row != targetZ)
        {
            double ax = sx > 0 ? col + 1 - x : x - col;
            double az = sz > 0 ? row + 1 - z : z - row;
            // At an exact corner use the same intermediate cell on the way back.
            double difference = ax * dz - az * dx;
            if (row == targetZ || col != targetX && (difference < 0 || difference == 0 && sx > 0)) col += sx;
            else row += sz;
            Enter(new BeltCell(col, row));
        }
        x = toX;
        z = toZ;
    }

    private void Enter(BeltCell cell)
    {
        var last = cells[^1];
        if (cell == last)
        {
            Blocked = null;
            return;
        }
        // The user must return to the tip after hitting an obstacle.
        if (Blocked.HasValue) return;
        if (Length > 1 && cell == cells[^2])
        {
            visited.Remove(last);
            cells.RemoveAt(Length - 1);
            steps.RemoveAt(Length);
            Arrange();
            return;
        }
        if (cell == origin || visited.Contains(cell))
        {
            Blocked = cell;
            return;
        }
        var previous = steps[^1];
        var step = Reach(previous, inspect(cell, last.DirectionTo(cell)));
        bool joins = (step.Space & BeltSpace.OccupiedBelt) != 0 && previous.Above < Unreachable;
        if (step.Above >= Unreachable && step.Below >= Unreachable && !joins)
        {
            Blocked = cell;
            return;
        }
        cells.Add(cell);
        steps.Add(step);
        visited.Add(cell);
        Arrange();
    }
}
