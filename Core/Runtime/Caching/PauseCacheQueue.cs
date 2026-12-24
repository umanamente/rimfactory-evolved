using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace ProjectRimFactory.Common;

// The frame budget is shared by all maps and cache owners. A callback returns
// true for another turn. Never advance simulation timers or issue work here.
internal sealed class PauseCacheQueue
{
    internal const int SliceSize = 128;
    internal const int MaxSlices = 16;
    internal static readonly TimeSpan FrameBudget = TimeSpan.FromMicroseconds(250);

    private readonly LinkedList<Func<int, bool>> pending = new();
    private readonly Dictionary<Func<int, bool>, LinkedListNode<Func<int, bool>>> nodes = new();
    internal int Count => pending.Count;

    internal void Enqueue(Func<int, bool> refresh)
    {
        if (!nodes.ContainsKey(refresh)) nodes.Add(refresh, pending.AddLast(refresh));
    }

    internal void Cancel(Func<int, bool> refresh)
    {
        if (nodes.Remove(refresh, out var node)) pending.Remove(node);
    }

    internal void Run(TimeSpan budget, Action<Exception> report)
    {
        if (Count == 0 || budget <= TimeSpan.Zero) return;
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < MaxSlices && Count != 0; i++)
        {
            RunSlice(report);
            if (Stopwatch.GetElapsedTime(start) >= budget) break;
        }
    }

    private void RunSlice(Action<Exception> report)
    {
        var node = pending.First;
        var refresh = node.Value;
        try
        {
            bool more = refresh(SliceSize);
            // A callback may have cancelled or replaced itself.
            if (node.List == null) return;
            if (!more) Cancel(refresh);
            else if (Count > 1)
            {
                pending.RemoveFirst();
                pending.AddLast(node);
            }
        }
        catch (Exception exception)
        {
            Cancel(refresh);
            report(exception);
        }
    }
}
