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
