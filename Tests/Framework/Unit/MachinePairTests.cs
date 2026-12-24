using System;
using System.IO;
using System.Linq;
using RimFactory.MachineTests;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class MachinePairTests
{
    private static PairResult Trace(string name, bool loss = false)
    {
        var roles = Enumerable.Range(0, 4).Select(i => new StoneRole($"table{i}", $"machine{i}", $"bill{i}",
            "Make_StoneBlocks" + (i % 2 == 0 ? "Any" : i == 1 ? "Granite" : "Marble"), $"chunk{i}",
            i < 2 ? "ChunkGranite" : "ChunkMarble")).ToArray();

        PairFrame Sample(int tick)
        {
            var lanes = Enumerable.Range(0, 4).Select(i =>
            {
                int finish = i == 1 ? 1100 : 1200 + i;
                bool held = tick >= 25 && tick < finish;
                bool done = tick >= finish;
                bool made = done && !(loss && i is 0 or 2);
                bool buffered = made && tick == finish;
                return new LaneState(tick < 25, held, done, done ? 0 : 1,
                    held ? "Working" : buffered ? "Placing" : "Ready", held ? 25 : null, true, true, true, false,
                    buffered ? 20 : 0, made && !buffered ? 20 : 0, 0);
            }).ToArray();
            return new PairFrame(tick, lanes, lanes.Sum(l => l.Blocks));
        }

        int[] ticks = name == "baseline" ? [0] : [0, 1, 25, 500, 1100, 1101, 1200, 1201, 1202, 1203, 1204, 3000, 5000];
        return new PairResult(null, name, 42, 4, "save", roles, [20, 20, 20, 20], ticks.Select(Sample).ToList(), ticks[^1]);
    }

    [Fact]
    public void FindsTheFirstMissingBufferBeforeMapCountsDiverge()
    {
        var snapshot = Trace("baseline");
        var old = Trace("before", true);
        var fixedVersion = Trace("after");
        PairVerdict.ValidateTrace(snapshot, null);
        PairVerdict.ValidateTrace(old, snapshot);
        PairVerdict.ValidateTrace(fixedVersion, snapshot);
        var verdict = PairVerdict.Compare(old, fixedVersion);
        Assert.True(verdict.Confirmed);
        Assert.Equal(1200, verdict.First.Offset);
        Assert.Equal(1242, verdict.First.Tick);
        Assert.Equal("chunk0", verdict.First.Role.Chunk);
        Assert.Equal(0, verdict.First.Before.Buffered);
        Assert.Equal(20, verdict.First.After.Buffered);
        Assert.Equal(verdict.First.BeforeTotal, verdict.First.AfterTotal);
    }

    [Fact]
    public void UsesTheUnionOfChangesAndExposesEarlierUnrelatedDifferences()
    {
        var old = Trace("before", true);
        var current = Trace("after");
        var extra = current.Frames[1] with { Offset = 2, TotalBlocks = 1 };
        current.Frames.Insert(2, extra);
        var verdict = PairVerdict.Compare(old, current);
        Assert.Equal(2, verdict.First.Offset);
        Assert.Equal(0, verdict.First.Lane);
        Assert.False(verdict.Confirmed);
    }

    [Fact]
    public void SeriesKeepsFailuresAndDetectsChangesAfterTheFirstDifference()
    {
        var old = Trace("before", true);
        var current = Trace("after");
        var pass = PairVerdict.Compare(old, current);
        var fail = PairVerdict.Compare(current, current);
        Assert.Equal("PASS", PairVerdict.Status([pass, pass], 2));
        Assert.Equal("FAIL", PairVerdict.Status([fail], 1));
        Assert.Equal("FLAKY", PairVerdict.Status([fail, pass], 2));
        Assert.Throws<InvalidDataException>(() => PairVerdict.Status([pass], 2));
        var changed = Trace("after");
        changed.Frames.Last().Lanes[3] = changed.Frames.Last().Lanes[3] with { State = "Placing" };
        var drift = PairVerdict.FirstDifference(current, changed);
        Assert.Equal(5000, drift.Offset);
        Assert.Equal("FLAKY", PairVerdict.Status([pass, pass with { AfterDrift = drift }], 2));
    }

    [Fact]
    public void DetectsAChangePresentOnOnlyOneSideOfTheCompressedTrace()
    {
        var old = Trace("before", true);
        var replay = Trace("after");
        var early = old.Frames.Single(f => f.Offset == 500);
        var lanes = early.Lanes.ToArray();
        lanes[2] = lanes[2] with { Reserved = false };
        old.Frames.Insert(4, new PairFrame(601, lanes, 0));
        var first = PairVerdict.FirstDifference(old, replay);
        Assert.Equal(601, first.Offset);
        Assert.Equal(3, first.Lane);
        Assert.True(first.Previous.Reserved);
        Assert.False(first.Before.Reserved);
        Assert.True(first.After.Reserved);
        Assert.False(PairVerdict.Compare(old, replay).Confirmed);
    }

    [Fact]
    public void RejectsAnUnrelatedPendingOrderAndTheWrongDirection()
    {
        var old = Trace("before", true);
        var current = Trace("after");
        Assert.False(PairVerdict.Compare(current, old).Confirmed);
        Assert.False(PairVerdict.Compare(current, current).Confirmed);
        Assert.False(PairVerdict.Compare(old, old).Confirmed);
        var deadline = old.Frames.Single(f => f.Offset == 3000);
        deadline.Lanes[0] = deadline.Lanes[0] with { Remaining = 1, Consumed = false, Held = true };
        var verdict = PairVerdict.Compare(old, current);
        Assert.Equal(PairVerdict.Pending, verdict.Before);
        Assert.False(verdict.Confirmed);
    }

    [Fact]
    public void RejectsOtherLossesDuplicatesAndTheWrongMaterial()
    {
        var old = Trace("before", true);
        var frame = old.Frames.Last();
        frame.Lanes[1] = frame.Lanes[1] with { Blocks = 0 };
        Assert.Equal(PairVerdict.Other, PairVerdict.Classify(old));
        var current = Trace("after");
        frame = current.Frames.Last();
        frame.Lanes[0] = frame.Lanes[0] with { Wrong = 20 };
        Assert.Equal(PairVerdict.Other, PairVerdict.Classify(current));
        frame.Lanes[0] = frame.Lanes[0] with { Wrong = 0, Buffered = 20 };
        Assert.Equal(PairVerdict.Other, PairVerdict.Classify(current));
    }

    [Theory]
    [InlineData("hash")]
    [InlineData("tick")]
    [InlineData("map")]
    [InlineData("chunk")]
    [InlineData("order")]
    [InlineData("state")]
    [InlineData("deadline")]
    [InlineData("core")]
    [InlineData("truncated")]
    [InlineData("duplicate")]
    public void RequiresTheSameInputsAndCompleteObservations(string problem)
    {
        var baseline = Trace("baseline");
        var replay = Trace("before", true);
        switch (problem)
        {
            case "hash": replay = replay with { SaveSha256 = "changed" }; break;
            case "tick": replay = replay with { StartTick = 43 }; break;
            case "map": replay = replay with { MapId = 5 }; break;
            case "chunk": replay.Roles[0] = replay.Roles[0] with { Chunk = "new" }; break;
            case "order": replay.Roles[0] = replay.Roles[0] with { Bill = "new" }; break;
            case "state": replay.Frames[0].Lanes[0] = replay.Frames[0].Lanes[0] with { Held = true }; break;
            case "deadline": replay.Frames.RemoveAll(f => f.Offset == 3000); break;
            case "core": replay.Core[0] = 0; break;
            case "truncated": replay = replay with { ObservedTicks = 3000 }; break;
            case "duplicate": replay.Frames.Add(replay.Frames.Last()); break;
        }
        Assert.Throws<InvalidDataException>(() => PairVerdict.ValidateTrace(replay, baseline));
    }
}
