using System.Collections.Generic;
using System.Numerics;

namespace ProjectRimFactory.AutoMachineTool;

// One cache per map. Only empty cargo batches enter it. Reusing the same
// key resumes the existing ring, other keys must wait for outstanding draws.
internal sealed class TransitPool<TKey, T>(int budget, int reuseDelay) where T : class
{
    private readonly record struct Entry(TKey Key, T Value, int Bytes, int Frame);
    private readonly Dictionary<TKey, LinkedListNode<Entry>> idle = new();
    private readonly LinkedList<Entry> age = new();
    private readonly Stack<LinkedListNode<Entry>> free = new();
    internal int Bytes { get; private set; }

    internal void Return(TKey key, T value, int bytes, int frame)
    {
        if (bytes > budget) return;
        while (Bytes > budget - bytes) Remove(age.First);
        if (!free.TryPop(out var node)) node = new(default(Entry));
        node.Value = new(key, value, bytes, frame);
        idle.Add(key, node);
        age.AddLast(node);
        Bytes += bytes;
    }

    internal T Rent(TKey key, int frame)
    {
        if (idle.TryGetValue(key, out var match)) return Remove(match);
        var first = age.First;
        if (first == null || unchecked(frame - first.Value.Frame) < reuseDelay) return null;
        return Remove(first);
    }

    private T Remove(LinkedListNode<Entry> node)
    {
        var entry = node.Value;
        idle.Remove(entry.Key);
        age.Remove(node);
        Bytes -= entry.Bytes;
        node.Value = default;
        free.Push(node);
        return entry.Value;
    }
}

internal static class TransitCapacity
{
    internal const int Minimum = 8;

    // Small streams regularly fluctuate between one and five stacks.
    // Leave a small margin for items crossing a section boundary. Avoid
    // rounding very large groups beyond the size of a whole section.
    internal static int ForCount(int count) => count > 64 ? count :
        (int)BitOperations.RoundUpToPowerOf2((uint)System.Math.Clamp(count + count / 3, Minimum, 64));
}
