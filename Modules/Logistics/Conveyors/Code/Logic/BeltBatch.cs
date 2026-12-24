using System;

namespace ProjectRimFactory.AutoMachineTool;

// Saved by name.
internal enum BatchMode { PassThrough, CollectAmount, FillStack }

/// <summary>How long a belt holds its stack so that later items can join it.</summary>
internal readonly record struct BeltBatch(BatchMode Mode, int Amount, bool Timed, int Seconds)
{
    internal const int Smallest = 2, Largest = 9999, LongestWait = 999;
    internal static readonly BeltBatch Default = new(BatchMode.PassThrough, 20, true, 10);

    internal static BeltBatch Load(BatchMode mode, int amount, bool timed, int seconds) =>
        new(mode, Math.Clamp(amount, Smallest, Largest), timed, Math.Clamp(seconds, 1, LongestWait));

    internal BeltBatch WithAmount(int amount) => this with { Amount = Math.Clamp(amount, Smallest, Largest) };
    internal BeltBatch WithSeconds(int seconds) => this with { Seconds = Math.Clamp(seconds, 1, LongestWait) };

    /// <summary>The count at which the stack leaves. An item with smaller stacks leaves as a full stack.</summary>
    internal int Goal(int stackLimit) => Mode switch
    {
        BatchMode.CollectAmount => Math.Min(Amount, stackLimit),
        BatchMode.FillStack => stackLimit,
        _ => 1
    };

    /// <param name="idle">Ticks since the last item joined the stack.</param>
    internal bool Holds(int count, int stackLimit, int idle) =>
        count < Goal(stackLimit) && (!Timed || idle < Seconds * 60);

    /// <summary>Seconds until the stack leaves without new items, rounded up.</summary>
    internal int SecondsLeft(int idle) => Math.Max(0, Seconds - idle / 60);
}
