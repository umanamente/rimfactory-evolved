using ProjectRimFactory.Common.Output;
using Xunit;

namespace ProjectRimFactory.Tests;

public class OutputEdgeTests
{
    [Theory]
    [InlineData(0, 3, 3, 3, 0, 0, 1, -1)]
    [InlineData(1, 3, 3, 3, 0, 0, 1, 0)]
    [InlineData(2, 3, 3, 3, 0, 0, 1, 1)]
    [InlineData(3, 3, 3, 3, 0, 1, 1, 0)]
    [InlineData(0, 1, 1, 1, 0, 0, 1, 0)]
    [InlineData(-1, 0, 1, 1, 1, 0, 1, 0)]
    [InlineData(-1, 0, 3, 2, 1, 0, 1, -1)]
    [InlineData(0, -1, 3, 2, 2, 0, 1, 1)]
    [InlineData(1, 1, 1, 2, 3, 0, 1, -1)]
    public void ConvertsFromScreenToMachine(int x, int y, int w, int h, int turns, int dx, int dy, double offset)
    {
        Assert.Equal(new OutputEdge(dx, dy, offset), OutputEdge.At(x, y, w, h, turns));
    }

    [Fact]
    public void EqualDistancesFavorReceiversThenCurrentButKeepUnresolvedTies()
    {
        var mid = new OutputEdge(0, 1);
        var a = OutputEdge.At(0, 2, 2, 2);
        var b = OutputEdge.At(1, 2, 2, 2);
        int port = OutputEdge.Rank(true, true, false);
        int floor = OutputEdge.Rank(true, false, true);
        int current = OutputEdge.Rank(true, true, true);
        int invalid = OutputEdge.Rank(false, true, true);
        Assert.True(mid.Compare(a, port, b, floor) < 0);
        Assert.True(mid.Compare(a, floor, b, port) > 0);
        Assert.True(mid.Compare(a, port, b, current) > 0);
        Assert.True(mid.Compare(a, floor, b, invalid) < 0);
        Assert.Equal(0, mid.Compare(a, port, b, port));
        Assert.True(a.Compare(a, floor, b, current) < 0);
        Assert.True(a.Compare(a, invalid, b, port) < 0);
    }
}
