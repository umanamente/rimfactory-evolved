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

internal enum BeltSpace { Free, OccupiedBelt, Blocked }

// Keep the stroke independent of the frame rate. Only enter cells crossed by
// the pointer, including fast movements between two input events.
internal sealed class BeltStroke
{
    private readonly Func<BeltCell, int, BeltSpace> inspect;
    private readonly BeltCell? origin;
    private readonly int initialDirection;
    private readonly List<BeltCell> cells;
    private readonly HashSet<BeltCell> visited;
    private double x, z;

    internal BeltCell? Blocked { get; private set; }
    internal BeltCell? End { get; private set; }
    internal int Count => cells.Count;
    internal BeltCell this[int i] => cells[i];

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
    }

    internal int Direction(int index)
    {
        if (index + 1 < Count) return cells[index].DirectionTo(cells[index + 1]);
        if (End is { } end) return cells[index].DirectionTo(end);
        return index > 0 ? cells[index - 1].DirectionTo(cells[index]) : initialDirection;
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
            Blocked = End = null;
            return;
        }
        // The user must return to the tip after hitting an obstacle.
        if (Blocked.HasValue) return;
        if (End.HasValue || cell == origin)
        {
            Blocked = cell;
            return;
        }
        if (Count > 1 && cell == cells[^2])
        {
            visited.Remove(last);
            cells.RemoveAt(Count - 1);
            return;
        }
        if (visited.Contains(cell))
        {
            Blocked = cell;
            return;
        }
        switch (inspect(cell, last.DirectionTo(cell)))
        {
            case BeltSpace.Free:
                cells.Add(cell);
                visited.Add(cell);
                break;
            case BeltSpace.OccupiedBelt:
                End = cell;
                break;
            default:
                Blocked = cell;
                break;
        }
    }
}
