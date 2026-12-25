using System;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class BeltStrokeTests
{
    private static BeltStroke Start(Func<BeltCell, int, BeltSpace> inspect = null) =>
        new(.5, .5, 1, new BeltCell(-1, 0), inspect ?? ((_, _) => BeltSpace.Free));

    private static int[] Directions(BeltStroke stroke) =>
        Enumerable.Range(0, stroke.Count).Select(stroke.Direction).ToArray();

    [Fact]
    public void ClickKeepsTheChosenRotationAndACornerTurnsThePreviousTile()
    {
        var path = Start();
        Assert.Equal([1], Directions(path));
        path.Move(.5, 2.5);
        path.Move(3.5, 2.5);
        Assert.Equal([0, 0, 1, 1, 1, 1], Directions(path));
        path.Move(3.5, .5);
        Assert.Equal([0, 0, 1, 1, 1, 2, 2, 2], Directions(path));
        Assert.Null(path.Blocked);
    }

    [Fact]
    public void TracingBackRemovesOnlyTheTraversedCellsAndRestoresTheTip()
    {
        var path = Start();
        path.Move(2.5, .5);
        path.Move(2.5, 2.5);
        path.Move(2.5, .5);
        Assert.Equal([1, 1, 1], Directions(path));
        path.Move(.5, .5);
        Assert.Equal([1], Directions(path));
        path.Move(.5, -1.5);
        Assert.Equal([2, 2, 2], Directions(path));
    }

    [Fact]
    public void DirectStrokeThroughWallDoesNotJumpOrPickADetour()
    {
        var wall = new BeltCell(2, 0);
        var path = Start((cell, _) => cell == wall ? BeltSpace.Blocked : BeltSpace.Free);
        path.Move(6.5, .5);
        Assert.Equal(wall, path.Blocked);
        Assert.Equal(2, path.Count);
        path.Move(1.5, .5);
        Assert.Null(path.Blocked);
        path.Move(1.5, 1.5);
        path.Move(4.5, 1.5);
        Assert.Equal([1, 0, 1, 1, 1, 1], Directions(path));
    }

    [Fact]
    public void ExistingBeltOnlyAffectsDirectionWhenPointerActuallyEntersIt()
    {
        var belt = new BeltCell(1, 1);
        var path = Start((cell, _) => cell == belt ? BeltSpace.OccupiedBelt : BeltSpace.Free);
        path.Move(1.5, .5);
        Assert.Null(path.End);
        Assert.Equal([1, 1], Directions(path));
        path.Move(1.5, 1.5);
        Assert.Equal(belt, path.End);
        Assert.Equal([1, 0], Directions(path));
        path.Move(1.5, 2.5);
        Assert.NotNull(path.Blocked);
        path.Move(1.5, .5);
        Assert.Null(path.Blocked);
        Assert.Null(path.End);
        Assert.Equal([1, 1], Directions(path));
    }

    [Fact]
    public void SourceAndSelfIntersectionCannotBeBuiltOver()
    {
        var path = Start();
        path.Move(-.5, .5);
        Assert.Equal(new BeltCell(-1, 0), path.Blocked);
        path.Move(.5, .5);
        path.Move(.5, 1.5);
        path.Move(1.5, 1.5);
        path.Move(1.5, .5);
        path.Move(.5, .5);
        Assert.Equal(new BeltCell(0, 0), path.Blocked);
        Assert.Equal(4, path.Count);
    }

    private const BeltSpace Ground = BeltSpace.Free | BeltSpace.Tunnel | BeltSpace.Connector;

    // One letter per cell of the row to the right of the start: ground (.), a wall (w), an obstacle (o),
    // an existing belt (b), ground without room for a connector (n) and an impassable cell (x).
    private static BeltStroke Row(string row) => new(.5, .5, 1, null, (cell, _) => cell.Z != 0 || cell.X >= row.Length ? Ground :
        row[cell.X] switch
        {
            '.' => Ground,
            'w' => BeltSpace.Wall | BeltSpace.Tunnel,
            'o' => BeltSpace.Tunnel,
            'b' => BeltSpace.OccupiedBelt | BeltSpace.Tunnel,
            'n' => BeltSpace.Free | BeltSpace.Tunnel,
            _ => BeltSpace.Blocked
        });

    // S surface, W wall belt, E entrance, T tunnel, X exit.
    private static string Parts(BeltStroke stroke) =>
        string.Concat(Enumerable.Range(0, stroke.Count).Select(i => "SWETX"[(int)stroke.Part(i)]));

    [Theory]
    [InlineData("..w..", "SSWSS")]
    [InlineData("..ww..", "SSWWSS")]
    [InlineData("w...", "WSSS")]
    [InlineData("..o..", "SETXS")]
    [InlineData("..ooo..", "SETTTXS")]
    [InlineData("..b..", "SETXS")]
    // A wall next to another obstacle leaves no room for a connector between them.
    [InlineData("..wo..", "SETTXS")]
    [InlineData("..ow..", "SETTXS")]
    [InlineData("..w.o..", "SSWETXS")]
    [InlineData("..o.w..", "SETXWSS")]
    // One free cell cannot hold an exit and an entrance. Two can.
    [InlineData("..o.o..", "SETTTXS")]
    [InlineData("..o..o..", "SETXETXS")]
    [InlineData("..no..", "SETTXS")]
    [InlineData("..on..", "SETTXS")]
    public void RowUsesWallBeltsAndTunnelsOnlyWhereTheyAreNeeded(string row, string parts)
    {
        // One step and many steps must agree.
        var fast = Row(row);
        fast.Move(row.Length - .5, .5);
        var slow = Row(row);
        for (double x = .5; x <= row.Length - .5; x += .25) slow.Move(x, .5);
        foreach (var path in new[] { fast, slow })
        {
            Assert.Equal(parts, Parts(path));
            Assert.False(path.Unfinished);
            Assert.Null(path.Blocked);
            Assert.All(Directions(path), d => Assert.Equal(1, d));
        }
    }

    [Theory]
    [InlineData("...oo", "SSS")]
    [InlineData("..wwo", "SSWW")]
    [InlineData("..o..oo", "SETXS")]
    [InlineData("..o.o", "SETX")]
    public void StoppingUnderAnObstacleKeepsTheLineUpToIt(string row, string parts)
    {
        var path = Row(row);
        path.Move(row.Length - .5, .5);
        Assert.Equal(parts, Parts(path));
        Assert.True(path.Unfinished);
        Assert.Equal(1, path.Direction(path.Count - 1));
        // One more cell completes the tunnel, going back removes it again.
        path.Move(row.Length + .5, .5);
        Assert.False(path.Unfinished);
        Assert.Equal(row.Length + 1, path.Count);
        path.Move(row.Length - .5, .5);
        Assert.Equal(parts, Parts(path));
    }

    [Fact]
    public void ObstacleReachedAfterACornerDoesNotTurnTheLastSection()
    {
        var rock = new BeltCell(2, 1);
        var path = new BeltStroke(.5, .5, 1, null, (cell, _) => cell == rock ? BeltSpace.Tunnel : Ground);
        path.Move(2.5, .5);
        path.Move(2.5, 1.5);
        Assert.Equal([1, 1, 1], Directions(path));
        path.Move(2.5, 2.5);
        Assert.Equal("SSETX", Parts(path));
        Assert.Equal([1, 1, 0, 0, 0], Directions(path));
    }

    [Fact]
    public void StoppingOnABeltJoinsItAndPassingItGoesUnder()
    {
        var path = Row("..b..");
        path.Move(2.5, .5);
        Assert.Equal(new BeltCell(2, 0), path.End);
        Assert.Equal("SS", Parts(path));
        Assert.False(path.Unfinished);
        path.Move(3.5, .5);
        Assert.Null(path.End);
        Assert.Equal("SETX", Parts(path));
        path.Move(2.5, .5);
        Assert.Equal(new BeltCell(2, 0), path.End);
        Assert.Equal("SS", Parts(path));
    }

    [Fact]
    public void ImpassableCellStopsTheStrokeInsideATunnel()
    {
        var path = Row("..ox..");
        path.Move(5.5, .5);
        Assert.Equal(new BeltCell(3, 0), path.Blocked);
        Assert.True(path.Unfinished);
        Assert.Equal("SS", Parts(path));
    }

    [Fact]
    public void ObstacleBehindAWallAtTheStartHasNoRoomForAnEntrance()
    {
        var path = Row("wo..");
        path.Move(3.5, .5);
        Assert.Equal(new BeltCell(1, 0), path.Blocked);
        Assert.False(path.Unfinished);
        Assert.Equal("W", Parts(path));
    }

    [Theory]
    [InlineData(7, 3)]
    [InlineData(8, -3)]
    [InlineData(-3, 7)]
    [InlineData(-8, -8)]
    public void FastMovementProducesOneEdgePerCellAndNoDiagonalGaps(int x, int z)
    {
        var path = new BeltStroke(.5, .5, 1, null, (_, _) => BeltSpace.Free);
        path.Move(x + .5, z + .5);
        Assert.Null(path.Blocked);
        Assert.Equal(Math.Abs(x) + Math.Abs(z) + 1, path.Count);
        Assert.Equal(new BeltCell(x, z), path[path.Count - 1]);
        for (int i = 0; i + 1 < path.Count; i++)
            Assert.Equal(path[i].DirectionTo(path[i + 1]), path.Direction(i));
        path.Move(.5, .5);
        Assert.Null(path.Blocked);
        Assert.Equal(1, path.Count);
    }
}
