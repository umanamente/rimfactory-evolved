using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Storage;

// Absorbing the last unit removes a stack from the live storage list. Work on
// a snapshot of partial stacks, keeping the first available stack as receiver.
internal sealed class StorageStackMerger<TStack, TKey> where TStack : class
{
    private readonly Dictionary<TKey, List<TStack>> groups = new();

    internal void Add(TKey key, TStack stack)
    {
        if (!groups.TryGetValue(key, out var group)) groups.Add(key, group = []);
        group.Add(stack);
    }

    internal void Merge(Func<TStack, bool> available, Action<TStack, TStack> absorb)
    {
        try
        {
            foreach (var group in groups.Values)
            {
                if (group.Count > 1) MergeGroup(group, available, absorb);
            }
        }
        finally
        {
            // A modded stack can throw during absorption. Never replay stale references.
            foreach (var group in groups.Values) group.Clear();
        }
    }

    private static void MergeGroup(List<TStack> group, Func<TStack, bool> available, Action<TStack, TStack> absorb)
    {
        // Reuse the processed prefix for incomplete receivers. Incompatible
        // variants of one definition can each have their own receiver.
        int receivers = 0;
        for (int i = 0; i < group.Count; i++)
        {
            var source = group[i];
            if (!available(source)) continue;
            int j = 0;
            while (j < receivers)
            {
                var target = group[j];
                if (target != source && available(target)) absorb(target, source);
                if (available(target)) j++;
                else group[j] = group[--receivers];
                if (!available(source)) break;
            }
            if (available(source)) group[receivers++] = source;
        }
    }
}
