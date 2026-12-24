using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed class ScheduledActions<T>
{
    // Most actions have just one deadline. Promote only overlapping registrations.
    private struct Deadlines
    {
        internal int Single;
        internal HashSet<int> Multiple;
    }

    private Dictionary<int, HashSet<T>> byTick = new();
    private readonly Dictionary<T, Deadlines> byAction = new();
    private readonly Stack<HashSet<T>> freeBatches = new();
    private readonly Stack<HashSet<int>> freeDates = new();

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal void Add(int tick, T action)
    {
        if (!byTick.TryGetValue(tick, out var atTick))
        {
            if (!freeBatches.TryPop(out atTick)) atTick = new();
            byTick.Add(tick, atTick);
        }
        if (!atTick.Add(action)) return;
        ref var dates = ref CollectionsMarshal.GetValueRefOrAddDefault(byAction, action, out bool found);
        if (!found)
        {
            dates.Single = tick;
            return;
        }
        if (dates.Multiple == null)
        {
            if (!freeDates.TryPop(out dates.Multiple)) dates.Multiple = new();
            dates.Multiple.Add(dates.Single);
        }
        dates.Multiple.Add(tick);
    }

    internal HashSet<T> AtTick(int tick) => byTick.GetValueOrDefault(tick);

    // Take a snapshot before calling any handler. A handler may cancel its
    // own last occurrence and immediately reuse that bucket for a later tick.
    internal void Snapshot(int tick, List<T> destination)
    {
        destination.Clear();
        if (byTick.TryGetValue(tick, out var actions)) destination.AddRange(actions);
    }

    private void ReturnBatch(HashSet<T> actions)
    {
        if (freeBatches.Count >= 64 || actions.Capacity > 8192) return;
        actions.Clear();
        freeBatches.Push(actions);
    }

    private void ReturnDates(HashSet<int> ticks)
    {
        if (freeDates.Count >= 2048 || ticks.Capacity > 32) return;
        ticks.Clear();
        freeDates.Push(ticks);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal void Complete(int tick)
    {
        if (!byTick.Remove(tick, out var actions)) return;
        foreach (var action in actions)
        {
            byAction.Remove(action, out var dates);
            if (dates.Multiple == null) continue;
            dates.Multiple.Remove(tick);
            if (dates.Multiple.Count == 0) ReturnDates(dates.Multiple);
            else byAction.Add(action, dates);
        }
        ReturnBatch(actions);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    internal void Cancel(T action)
    {
        if (!byAction.Remove(action, out var dates)) return;
        if (dates.Multiple == null)
        {
            Remove(dates.Single, action);
            return;
        }
        foreach (int tick in dates.Multiple) Remove(tick, action);
        ReturnDates(dates.Multiple);
    }

    private void Remove(int tick, T action)
    {
        var actions = byTick[tick];
        actions.Remove(action);
        if (actions.Count != 0) return;
        byTick.Remove(tick);
        ReturnBatch(actions);
    }

    internal void Shift(int offset)
    {
        if (offset == 0) return;
        var previous = byTick;
        byTick = new Dictionary<int, HashSet<T>>(previous.Count);
        foreach (var dates in byAction.Values)
            if (dates.Multiple != null) ReturnDates(dates.Multiple);
        byAction.Clear();
        foreach (var (tick, actions) in previous)
        {
            foreach (var action in actions) Add(tick + offset, action);
            ReturnBatch(actions);
        }
    }
}
