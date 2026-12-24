using System;

namespace ProjectRimFactory.Common;

// A map owns one grid shared by all subscribers. Only a complete traversal
// can be observed by simulation code. An edit revokes it immediately.
internal sealed class PauseGrid<T> : IDisposable
{
    private readonly Func<int, T> read;
    private readonly Func<int, bool> refresh;
    private PauseCacheQueue queue;
    private T[] cells;
    private int size, next, subscribers;
    internal int Revision { get; private set; }
    internal T[] Ready { get; private set; }

    internal PauseGrid(Func<int, T> read)
    {
        this.read = read;
        refresh = Refresh;
    }

    internal void Subscribe(PauseCacheQueue owner, int count)
    {
        if (subscribers++ != 0) return;
        queue = owner;
        size = count;
        queue.Enqueue(refresh);
    }

    internal void Unsubscribe()
    {
        if (subscribers > 0 && --subscribers == 0) Dispose();
    }

    internal void Invalidate()
    {
        Revision++;
        Ready = null;
        next = 0;
        queue?.Enqueue(refresh);
    }

    private bool Refresh(int limit)
    {
        cells ??= new T[size];
        int version = Revision;
        int end = Math.Min(size, next + limit);
        while (next < end)
        {
            T value = read(next);
            if (version != Revision) return queue != null;
            cells[next++] = value;
        }
        if (next < size) return true;
        Ready = cells;
        return false;
    }

    public void Dispose()
    {
        queue?.Cancel(refresh);
        queue = null;
        Revision++;
        subscribers = next = 0;
        Ready = cells = null;
    }
}
