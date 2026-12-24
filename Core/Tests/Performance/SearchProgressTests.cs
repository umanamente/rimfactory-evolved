using System.Collections.Generic;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class SearchProgressTests
{
    [Fact]
    public void GridResumesPastARejectedCandidate()
    {
        var cursor = new GridSearchCursor<int>();
        var inspected = new List<int>();
        (bool, bool, int) Inspect(int cell, int index)
        {
            if (index == 6) return default;
            inspected.Add(index);
            return (true, index == 4, index);
        }

        Assert.Equal(SearchProgress.Pending, cursor.Advance(1, 3, Inspect, out _));
        Assert.Equal(SearchProgress.Found, cursor.Advance(1, 3, Inspect, out int found));
        Assert.Equal(4, found);
        Assert.Equal(SearchProgress.Exhausted, cursor.Advance(1, 3, Inspect, out _));
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, inspected);
    }

    [Fact]
    public void SparseFieldBoundsBothSkippedAndInspectedCellsAndRetriesAfterRejection()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        var inspected = new List<int>();
        bool Inspect(int x, int z)
        {
            inspected.Add(x);
            return x == 39;
        }
        bool Advance(int tick) => pass.Advance(tick, 40, 2, i => (i, 0), Inspect, i => i < 36 || i == 38);

        Assert.True(Advance(1));
        Assert.Empty(inspected);
        Assert.True(Advance(2));
        Assert.Equal(new[] { 36, 37 }, inspected);
        Assert.False(Advance(3));
        Assert.True(pass.TrySelect(0, 0, out var cell));
        Assert.Equal((39, 0), cell);
        pass.Remove(39, 0, 3);
        Assert.Equal(SearchProgress.Exhausted, pass.Request(122));
        Assert.Equal(SearchProgress.Pending, pass.Request(123));
    }

    [Fact]
    public void ClearingTheFieldDropsStaleTargetsAndRestartsTheSweep()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        pass.Advance(1, 4, 3, i => (i, 0), (x, _) => x == 2);
        Assert.Equal(SearchProgress.Found, pass.Request(1));
        pass.Clear();
        Assert.False(pass.TrySelect(0, 0, out _));
        Assert.Equal(SearchProgress.Pending, pass.Request(1));
        pass.Advance(2, 4, 1, i => (i, 0), (_, _) => true);
        Assert.True(pass.TrySelect(0, 0, out var cell));
        Assert.Equal((0, 0), cell);
    }
}
