using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class PauseCacheTests
{
    private static void DrainFrame(PauseCacheQueue queue) =>
        queue.Run(TimeSpan.FromSeconds(10), exception => throw exception);

    [Fact]
    public void OneFrameHasAFixedSharedLimitAndRotatesOutstandingWork()
    {
        var queue = new PauseCacheQueue();
        var calls = new List<int>();
        bool A(int limit) { calls.Add(limit); return true; }
        bool B(int limit) { calls.Add(-limit); return true; }
        queue.Enqueue(A);
        queue.Enqueue(A);
        queue.Enqueue(B);
        queue.Run(TimeSpan.Zero, exception => throw exception);
        Assert.Empty(calls);
        DrainFrame(queue);
        Assert.Equal(Enumerable.Range(0, PauseCacheQueue.MaxSlices)
            .Select(i => (i % 2 == 0 ? 1 : -1) * PauseCacheQueue.SliceSize), calls);
        queue.Cancel(A);
        queue.Cancel(B);
        DrainFrame(queue);
        Assert.Equal(PauseCacheQueue.MaxSlices, calls.Count);
    }

    [Fact]
    public void FaultAndSelfCancellationDoNotBlockOtherOwners()
    {
        var queue = new PauseCacheQueue();
        int cancelled = 0, completed = 0;
        var errors = new List<Exception>();
        bool Stop(int _) { cancelled++; queue.Cancel(Stop); return true; }
        queue.Enqueue(_ => throw new InvalidOperationException());
        queue.Enqueue(Stop);
        queue.Enqueue(_ => { completed++; return false; });
        queue.Run(TimeSpan.FromSeconds(10), errors.Add);
        Assert.IsType<InvalidOperationException>(Assert.Single(errors));
        Assert.Equal(1, cancelled);
        Assert.Equal(1, completed);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void SharedGridRestartsAfterMidPassEditsAndReleasesTheLastSubscriber()
    {
        const int frame = PauseCacheQueue.MaxSlices * PauseCacheQueue.SliceSize;
        var queue = new PauseCacheQueue();
        int reads = 0;
        var cells = new int[frame + 1];
        var grid = new PauseGrid<int>(i => { reads++; return cells[i]; });
        grid.Subscribe(queue, cells.Length);
        grid.Subscribe(queue, cells.Length);
        DrainFrame(queue);
        Assert.Equal(frame, reads);
        Assert.Null(grid.Ready);
        cells[0] = 42;
        grid.Invalidate();
        grid.Invalidate();
        grid.Unsubscribe();
        DrainFrame(queue);
        Assert.Null(grid.Ready);
        DrainFrame(queue);
        Assert.Equal(cells, grid.Ready);
        DrainFrame(queue);
        Assert.Equal(frame + cells.Length, reads);
        grid.Invalidate();
        Assert.Null(grid.Ready);
        grid.Unsubscribe();
        Assert.Equal(0, queue.Count);
        grid.Subscribe(queue, cells.Length);
        DrainFrame(queue);
        grid.Dispose();
        DrainFrame(queue);
        Assert.Equal(0, queue.Count);
        Assert.Null(grid.Ready);
    }

    [Fact]
    public void AnEditDuringTheReaderCannotPublishMixedRevisions()
    {
        var queue = new PauseCacheQueue();
        PauseGrid<int> grid = null;
        int revision = 0;
        grid = new PauseGrid<int>(i =>
        {
            if (i == 10 && revision == 0) { revision++; grid.Invalidate(); }
            return revision;
        });
        grid.Subscribe(queue, 20);
        DrainFrame(queue);
        Assert.All(grid.Ready, cell => Assert.Equal(1, cell));
    }

    [Fact]
    public void ShortAndLongPausesPreserveSliceBoundariesAndCandidateOrder()
    {
        var cold = new DroneFieldPass(new DroneFieldMasks());
        var warm = new DroneFieldPass(new DroneFieldMasks());
        int fast = 0;
        for (int tick = 0; tick < 250; tick++)
        {
            bool Available(int x, int z) => (x + z * 50) % 97 == 0;
            (int X, int Z) Position(int i) => (i % 50, i / 50);
            bool Skip(int i) => i < 777 || i % 5 == 1;
            bool Empty(int i) { fast++; return i % 97 != 0; }
            Assert.Equal(cold.Request(tick), warm.Request(tick));
            if (cold.NeedsWork)
                Assert.Equal(cold.Advance(tick, 3057, 16, Position, Available, Skip),
                    warm.Advance(tick, 3057, 16, Position, Available, Skip, tick % 8 < 3 ? null : Empty));
            Assert.Equal(cold.TrySelect(10, 10, out var target), warm.TrySelect(10, 10, out var candidate));
            Assert.Equal(target, candidate);
            if (cold.HasTargets)
            {
                cold.Remove(target.X, target.Z, tick);
                warm.Remove(candidate.X, candidate.Z, tick);
            }
        }
        Assert.True(fast > 0);
    }

    [Fact]
    public void DenseCropsLeaveTheFastPathAfterTheFirstFullInspection()
    {
        int probes = 0, inspected = 0;
        var pass = new DroneFieldPass(new DroneFieldMasks());
        bool Empty(int i) { probes++; return i < 3; }
        bool Inspect(int x, int z) { inspected++; return x > 3; }
        Assert.True(pass.Advance(1, 32, 16, i => (i, 0), Inspect, empty: Empty));
        Assert.Equal(4, probes);
        Assert.Equal(13, inspected);
        Assert.False(pass.Advance(2, 32, 16, i => (i, 0), Inspect, empty: Empty));
        Assert.Equal(4, probes);
        Assert.Equal(29, inspected);
        Assert.True(pass.TrySelect(0, 0, out var cell));
        Assert.Equal((4, 0), cell);
    }

    [Fact]
    public void EarlierEditCannotLeaveAStaleTargetWhenTheNormalSweepCatchesUp()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        pass.Changed(3, 0);
        Assert.True(pass.Advance(0, 4, 2, i => (i, 0), (x, _) => x == 3));
        Assert.True(pass.HasTargets);
        Assert.False(pass.Advance(1, 4, 3, i => (i, 0), (_, _) => false, empty: _ => true));
        Assert.False(pass.HasTargets);
    }
}
