using System;
using System.Collections.Generic;
using ProjectRimFactory.Common;

namespace ProjectRimFactory.Drones;

// One progressive sweep per station and work type. Pending edits cannot
// consume the whole slice or restart the sweep from the beginning.
internal sealed class DroneFieldPass(DroneFieldIndex targets)
{
    private const int RetryTicks = 120;
    private const int MaxRetryTicks = 360;
    private const int MaxTargets = 1024;
    private const int MaxRefills = 32;
    private readonly Queue<(int X, int Z)> changes = new();
    private readonly HashSet<(int X, int Z)> queued = new();
    private int next;
    private int retryAt;
    private int delay;
    private int refills;
    private bool complete;
    private bool rechecking;

    internal bool HasTargets => targets.Count != 0;
    private bool CanRefresh => !HasTargets || refills < MaxRefills;
    internal bool NeedsWork => targets.Count < MaxTargets && (!complete || changes.Count != 0 && CanRefresh);

    internal SearchProgress Request(int tick, bool otherWork = false)
    {
        if (complete && !HasTargets && tick >= retryAt)
        {
            complete = false;
            rechecking = true;
            next = 0;
        }
        // The last full sweep found nothing here. Drones that know of other work
        // do it while the queue looks again, instead of waiting for the answer.
        return HasTargets ? SearchProgress.Found
            : rechecking && otherWork ? SearchProgress.Exhausted
            : NeedsWork ? SearchProgress.Pending : SearchProgress.Exhausted;
    }

    internal bool TrySelect(int x, int z, out (int X, int Z) cell) => targets.TrySelect(x, z, out cell);

    internal void Remove(int x, int z, int tick)
    {
        if (!HasTargets) return;
        targets.Set(x, z, false);
        // A long run of inaccessible targets must still yield to the next giver.
        if (complete && !HasTargets)
        {
            delay = 0;
            retryAt = tick + RetryTicks;
        }
    }

    internal void Changed(int x, int z)
    {
        if (queued.Add((x, z))) changes.Enqueue((x, z));
    }

    internal bool Advance(int tick, int count, int limit, Func<int, (int X, int Z)> position,
        Func<int, int, bool> inspect, Func<int, bool> skip = null, Func<int, bool> empty = null,
        bool wide = false, Func<int, int, int> skipOutside = null)
    {
        // Bound new arrivals while old candidates remain. Even continuously
        // replanted neighbours must eventually yield to a distant target.
        if (!HasTargets) refills = 0;
        int edits = complete ? limit : Math.Min(limit / 2, MaxTargets - targets.Count - 1);
        while (edits-- > 0 && CanRefresh && changes.TryDequeue(out var cell))
        {
            queued.Remove(cell);
            int before = targets.Count;
            targets.Set(cell.X, cell.Z, inspect(cell.X, cell.Z));
            if (targets.Count > before) refills++;
            limit--;
            if (targets.Count >= MaxTargets) return false;
        }
        if (complete) return NeedsWork;
        // A small manual area can sit near the far end of the map. Advance
        // across a bounded run of false grid bits without a delegate per bit.
        // Charge the run against this slice, including partially used blocks.
        if (skipOutside != null && next < count && limit > 0)
        {
            const int block = 64;
            int end = next + Math.Min(count - next, limit * block);
            int start = skipOutside(next, end);
            limit -= (start - next + block - 1) / block;
            next = start;
        }
        // A changed cell may already have populated the index. Keep the
        // full sweep in that case so it can also remove stale bits.
        if (empty != null && HasTargets) empty = null;
        int skips = limit * 16;
        int extra = wide ? limit * 4 : 0;
        while (next < count && limit > 0 && targets.Count < MaxTargets)
        {
            if (skip != null && skip(next))
            {
                if (--skips < 0) return true;
                next++;
                continue;
            }
            // Wide sweeps can spend part of the skip budget on a cheap
            // empty prefix. Dense crops revert to normal inspection at once.
            if (empty != null && empty(next))
            {
                if (extra > 0 && skips > 0)
                {
                    extra--;
                    skips--;
                    next++;
                    continue;
                }
            }
            else
            {
                empty = null;
                var (x, z) = position(next);
                targets.Set(x, z, inspect(x, z));
            }
            next++;
            limit--;
        }
        if (next >= count)
        {
            complete = true;
            rechecking = false;
            // Back off only after consecutive empty sweeps. A changed cell
            // or revision is processed without waiting for this deadline.
            delay = HasTargets ? 0 : Math.Min(MaxRetryTicks, delay + RetryTicks);
            retryAt = tick + delay;
        }
        return NeedsWork;
    }

    internal void Clear()
    {
        targets.Clear();
        changes.Clear();
        queued.Clear();
        next = retryAt = delay = refills = 0;
        complete = rechecking = false;
    }
}
