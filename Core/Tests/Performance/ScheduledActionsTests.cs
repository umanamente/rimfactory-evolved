using System;
using System.Collections.Generic;
using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class ScheduledActionsTests
{
    private sealed class Receiver
    {
        public void Start() { }
        public void Check() { }
    }

    [Fact]
    public void ReboundCallbackCancelsOnlyMatchingMethodAndReceiver()
    {
        var queue = new ScheduledActions<Action>();
        var first = new Receiver();
        var second = new Receiver();
        queue.Add(1, first.Check);
        queue.Add(1, first.Check);
        queue.Add(1, first.Start);
        queue.Add(1, second.Check);
        queue.Add(3, first.Check);
        Assert.Equal(3, queue.AtTick(1).Count);
        queue.Cancel(first.Check);
        Assert.Null(queue.AtTick(3));
        Assert.Contains((Action)first.Start, queue.AtTick(1));
        Assert.Contains((Action)second.Check, queue.AtTick(1));
        Assert.Equal(2, queue.AtTick(1).Count);
    }

    [Fact]
    public void ReusedDeadlinesMatchIndependentScheduleAcrossTimeSkips()
    {
        var queue = new ScheduledActions<int>();
        var expected = new HashSet<(int Tick, int Handler)>();
        var random = new Random(4871);
        int offset = 0;
        for (int i = 0; i < 2000; i++)
        {
            int handler = random.Next(8);
            int tick = random.Next(10);
            switch (random.Next(12))
            {
                case 0:
                    int delta = random.Next(-10, 11);
                    queue.Shift(delta);
                    offset += delta;
                    break;
                case 1:
                case 2:
                    queue.Complete(tick + offset);
                    expected.RemoveWhere(pair => pair.Tick == tick);
                    break;
                case 3:
                case 4:
                    queue.Cancel(handler);
                    expected.RemoveWhere(pair => pair.Handler == handler);
                    break;
                default:
                    queue.Add(tick + offset, handler);
                    expected.Add((tick, handler));
                    break;
            }
            for (int date = 0; date < 10; date++)
            {
                var actual = queue.AtTick(date + offset);
                for (int id = 0; id < 8; id++)
                    Assert.Equal(expected.Contains((date, id)), actual?.Contains(id) == true);
            }
        }
    }

    [Fact]
    public void CancellationRemovesEveryOccurrenceAndKeepsOtherActions()
    {
        var queue = new ScheduledActions<string>();
        queue.Add(5, "a");
        queue.Add(5, "a");
        queue.Add(5, "b");
        queue.Add(9, "a");
        queue.Add(11, "b");
        Assert.Equal(2, queue.AtTick(5).Count);
        queue.Cancel("a");
        Assert.Equal("b", Assert.Single(queue.AtTick(5)));
        Assert.Null(queue.AtTick(9));
        Assert.Equal("b", Assert.Single(queue.AtTick(11)));
    }

    [Fact]
    public void CompletionAndTimeShiftPreserveNewlyScheduledWork()
    {
        var queue = new ScheduledActions<string>();
        queue.Add(5, "a");
        queue.Add(6, "a");
        queue.Complete(5);
        queue.Shift(40);
        Assert.Null(queue.AtTick(5));
        Assert.Null(queue.AtTick(6));
        Assert.Equal("a", Assert.Single(queue.AtTick(46)));
        queue.Cancel("a");
        Assert.Null(queue.AtTick(46));
    }

    [Fact]
    public void SnapshotSurvivesCancellationAndReuseDuringDispatch()
    {
        var queue = new ScheduledActions<string>();
        var due = new List<string>();
        queue.Add(2, "pickup");
        queue.Add(2, "release");
        queue.Snapshot(2, due);
        queue.Cancel("pickup");
        queue.Cancel("release");
        queue.Add(3, "retry");
        queue.Complete(2);
        Assert.Equal(new[] { "pickup", "release" }, due);
        queue.Snapshot(3, due);
        Assert.Equal("retry", Assert.Single(due));
        queue.Snapshot(4, due);
        Assert.Empty(due);
    }

    [Fact]
    public void RepeatedTransferAndCancellationNeedNoNewBucketsAfterWarmup()
    {
        var queue = new ScheduledActions<int>();
        var due = new List<int>();
        void Step(int tick)
        {
            for (int i = 0; i < 100; i++)
            {
                queue.Add(tick, i);
                queue.Add(tick + 1, i);
            }
            queue.Snapshot(tick, due);
            foreach (var action in due)
                if (action % 2 == 0) queue.Cancel(action);
            queue.Complete(tick);
        }
        for (int tick = 0; tick < 32; tick++) Step(tick);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int tick = 32; tick < 512; tick++) Step(tick);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(0, bytes);
        Assert.Equal(50, queue.AtTick(512).Count);
    }
}
