using System;
using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class TransitPoolTests
{
    [Fact]
    public void MatchingCargoResumesImmediatelyButOtherSectionsWaitForTheRing()
    {
        var pool = new TransitPool<int, object>(100, 16);
        var cargo = new object();
        pool.Return(1, cargo, 80, 1);
        Assert.Null(pool.Rent(2, 2));
        Assert.Same(cargo, pool.Rent(1, 2));
        Assert.Equal(0, pool.Bytes);
        pool.Return(1, cargo, 80, 20);
        Assert.Null(pool.Rent(2, 35));
        Assert.Same(cargo, pool.Rent(2, 36));
        Assert.Null(pool.Rent(1, 36));
    }

    [Fact]
    public void IdleBudgetEvictsOldestAndIgnoresOversizeBuffers()
    {
        var pool = new TransitPool<int, object>(100, 16);
        var last = new object();
        pool.Return(1, new(), 40, 0);
        pool.Return(2, new(), 60, 1);
        pool.Return(3, last, 70, 2);
        pool.Return(4, new(), 101, 3);
        Assert.Equal(70, pool.Bytes);
        Assert.Null(pool.Rent(1, 4));
        Assert.Null(pool.Rent(2, 4));
        Assert.Same(last, pool.Rent(3, 4));
        Assert.Equal(0, pool.Bytes);
    }

    [Fact]
    public void MovingCargoBetweenKeysReusesTheCacheNodes()
    {
        var pool = new TransitPool<int, object>(100, 16);
        var value = new object();
        pool.Return(0, value, 60, 0);
        pool.Rent(0, 1);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 1; i < 1000; i++)
        {
            pool.Return(i, value, 60, 20 * i);
            pool.Rent(i + 1, 20 * i + 16);
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(0, bytes);
        Assert.Equal(0, pool.Bytes);
    }

    [Fact]
    public void AdaptiveReserveDoesNotTruncateLargeGroups()
    {
        Assert.Equal(8, TransitCapacity.ForCount(1));
        Assert.Equal(64, TransitCapacity.ForCount(44));
        for (int i = 1; i <= 289; i++)
            Assert.InRange(TransitCapacity.ForCount(i), i, Math.Max(64, i));
    }
}
