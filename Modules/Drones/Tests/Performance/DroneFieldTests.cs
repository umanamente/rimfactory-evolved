using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class DroneFieldTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(31)]
    [InlineData(32)]
    [InlineData(33)]
    [InlineData(64)]
    [InlineData(65)]
    [InlineData(101)]
    [InlineData(257)]
    public void MasksMatchFullSearchAcrossWordBoundaries(int width)
    {
        var random = new Random(width);
        DroneFieldIndex index = new DroneFieldMasks();
        var expected = new HashSet<(int X, int Z)>();
        for (int n = 0; n < 250; n++)
        {
            // Start near a word boundary even for a small station.
            var point = (X: 29 + random.Next(width), Z: 31 + random.Next(width));
            index.Set(point.X, point.Z, true);
            index.Set(point.X, point.Z, true);
            expected.Add(point);
        }
        while (expected.Count > 0)
        {
            int x = random.Next(width + 70), z = random.Next(width + 70);
            var nearest = expected.OrderBy(c => (c.X - x) * (c.X - x) + (c.Z - z) * (c.Z - z))
                .ThenBy(c => c.Z).ThenBy(c => c.X).First();
            Assert.Equal(expected.Count, index.Count);
            Assert.True(index.TrySelect(x, z, out var next));
            Assert.Equal(nearest, next);
            index.Set(next.X, next.Z, false);
            index.Set(next.X, next.Z, false);
            expected.Remove(next);
        }
        Assert.False(index.TrySelect(0, 0, out _));
    }

    [Fact]
    public void OneSweepFeedsFiveConsumersAndExcludesEntireHarvestGroup()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        int calls = 0;
        bool Inspect(int x, int z) { calls++; return true; }
        for (int i = 0; i < 5; i++)
            Assert.Equal(SearchProgress.Pending, pass.Request(0));
        Assert.False(pass.Advance(1, 10, 16, i => (i, 0), Inspect));
        for (int j = 0; j < 5; j++)
        {
            Assert.Equal(SearchProgress.Found, pass.Request(j + 1));
            Assert.True(pass.TrySelect(0, 0, out var cell));
            Assert.Equal((2 * j, 0), cell);
            pass.Remove(cell.X, 0, j + 1);
            pass.Remove(cell.X + 1, 0, j + 1);
        }
        Assert.Equal(10, calls);
        Assert.Equal(SearchProgress.Exhausted, pass.Request(6));
    }

    [Fact]
    public void CompletedPassRechecksOnlyDistinctEditsUntilRefreshIsDue()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        int calls = 0;
        bool Inspect(int x, int z) { calls++; return x == 92 && calls > 100; }
        for (int i = 1; i <= 7; i++) pass.Advance(i, 100, 16, j => (j, 1), Inspect);
        Assert.Equal(SearchProgress.Exhausted, pass.Request(8));
        for (int j = 0; j < 50; j++) pass.Changed(92, 1);
        Assert.Equal(SearchProgress.Pending, pass.Request(9));
        Assert.False(pass.Advance(10, 100, 16, j => (j, 1), Inspect));
        Assert.Equal(101, calls);
        Assert.True(pass.TrySelect(0, 1, out var cell));
        Assert.Equal((92, 1), cell);
        pass.Remove(92, 1, 200);
        Assert.Equal(SearchProgress.Exhausted, pass.Request(319));
        Assert.Equal(SearchProgress.Pending, pass.Request(320));
    }

    [Fact]
    public void EmptySweepsBackOffButEditsAndCoverageChangesCanWakeThePass()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        int tick = 0;
        foreach (int delay in new[] { 120, 240, 360, 360 })
        {
            Assert.Equal(SearchProgress.Pending, pass.Request(tick));
            Assert.False(pass.Advance(tick, 5, 16, i => (i, 4), (_, _) => false));
            Assert.Equal(SearchProgress.Exhausted, pass.Request(tick + delay - 1));
            tick += delay;
        }
        Assert.Equal(SearchProgress.Pending, pass.Request(tick));
        Assert.False(pass.Advance(tick, 5, 16, i => (i, 4), (_, _) => false));
        pass.Changed(4, 4);
        Assert.Equal(SearchProgress.Pending, pass.Request(tick + 1));
        Assert.False(pass.Advance(tick + 1, 5, 16, _ => throw new Exception(), (x, z) => x == z));
        Assert.Equal(SearchProgress.Found, pass.Request(tick + 2));
        pass.Clear();
        Assert.Equal(SearchProgress.Pending, pass.Request(tick + 3));
        Assert.False(pass.TrySelect(4, 4, out _));
    }

    [Fact]
    public void EditsCannotFillTheLastSlotAheadOfTheSweep()
    {
        var index = new DroneFieldMasks();
        var pass = new DroneFieldPass(index);
        int last = -1;
        for (int i = 0; i < 64; i++)
            pass.Advance(i, 1100, 16, j => (last = j, 1), (_, _) => true);
        Assert.Equal(1024, index.Count);
        Assert.False(pass.NeedsWork);
        for (int i = 0; i < 76; i++)
        {
            pass.Remove(i, 1, i + 64);
            pass.Changed(i, 0);
            Assert.True(pass.NeedsWork);
            pass.Advance(i + 64, 1100, 16, j => (last = j, 1), (_, _) => true);
            Assert.Equal(1024, index.Count);
        }
        Assert.Equal(1099, last);
        pass.Remove(76, 1, 140);
        pass.Advance(140, 1100, 16, _ => throw new Exception(), (_, _) => true);
        Assert.True(pass.TrySelect(0, 0, out var first));
        Assert.Equal((0, 0), first);
    }

    [Fact]
    public void ConstantLocalReplantingCannotStarveADistantCandidate()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        pass.Advance(0, 2, 16, i => (i * 500, 3), (_, _) => true);
        for (int i = 1; i < 100; i++)
        {
            Assert.True(pass.TrySelect(0, 3, out var cell));
            pass.Remove(cell.X, cell.Z, i);
            if (cell.X == 500)
            {
                Assert.True(pass.NeedsWork);
                pass.Advance(i, 2, 16, _ => throw new Exception(), (_, _) => true);
                Assert.True(pass.TrySelect(0, 3, out var next));
                Assert.Equal((0, 3), next);
                return;
            }
            pass.Changed(0, 3);
            if (pass.NeedsWork) pass.Advance(i, 2, 16, _ => throw new Exception(), (_, _) => true);
        }
        Assert.Fail("The distant target was never selected.");
    }

    [Fact]
    public void LocalLookupAcrossWordsAgreesWithDistanceAndTieBreaks()
    {
        var index = new DroneFieldMasks();
        for (int i = 0; i < 20; i++) index.Set(48, 40 + i, true);
        (int X, int Z)[] near = [(32, 32), (32, 31), (31, 32), (33, 32), (32, 33),
            (31, 31), (33, 31), (31, 33), (33, 33), (32, 30), (30, 32), (34, 32), (32, 34)];
        foreach (var (x, z) in near.Reverse()) index.Set(x, z, true);
        foreach (var expected in near)
        {
            Assert.True(index.TrySelect(32, 32, out var selected));
            Assert.Equal(expected, selected);
            index.Set(selected.X, selected.Z, false);
        }
        Assert.True(index.TrySelect(32, 32, out var fallback));
        Assert.Equal((48, 40), fallback);
    }

    [Fact]
    public void ConstantEditsCannotBlockProgressOrExceedTheSlice()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        int visits = 0, highest = -1;
        for (int i = 0; i < 125; i++)
        {
            for (int k = 0; k < 16; k++) pass.Changed(k, 0);
            int start = visits;
            pass.Advance(i, 1000, 16, j => (j, 1), (x, z) =>
            {
                visits++;
                if (z == 1) highest = x;
                return x == 999;
            });
            Assert.InRange(visits - start, 1, 16);
        }
        Assert.Equal(999, highest);
        Assert.True(pass.HasTargets);
        pass.Clear();
        Assert.False(pass.HasTargets);
        Assert.False(pass.Advance(130, 0, 16, _ => throw new Exception(), (_, _) => throw new Exception()));
    }

    [Fact]
    public void LargeSparseAndDenseFieldsResumeAndEventuallyFinish()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        int tick = 0, consumed = 0;
        int last = -1;
        while (pass.Request(tick) != SearchProgress.Exhausted && tick < 5000)
        {
            int inspected = 0;
            if (pass.NeedsWork)
                pass.Advance(tick, 100000, 16, i => (i % 400, i / 400),
                    (_, _) => { inspected++; return true; }, i => { last = i; return i < 97000; });
            Assert.InRange(inspected, 0, 16);
            if (pass.TrySelect(100, 100, out var cell))
            {
                pass.Remove(cell.X, cell.Z, tick);
                consumed++;
            }
            tick++;
        }
        Assert.Equal(99999, last);
        Assert.Equal(3000, consumed);
        Assert.True(tick < 5000);
    }

    [Fact]
    public void IdleLaunchRechecksChangedHintsAndAlwaysRetriesUnobservedWork()
    {
        DroneLaunchRetry retry = default;
        Assert.True(retry.Due(0, 123));
        int tick = 0;
        foreach (int delay in new[] { 180, 360, 540, 540 })
        {
            retry.Empty(tick, 123);
            Assert.False(retry.Due(tick + delay - 1, 123));
            Assert.True(retry.Due(tick + 1, 124));
            tick += delay;
            Assert.True(retry.Due(tick, 123));
        }
        retry.Empty(tick, 124);
        Assert.True(retry.Due(tick + 180, 124));
    }
}
