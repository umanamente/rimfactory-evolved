using System.Collections.Generic;
using System.Linq;

namespace ProjectRimFactory.Common;

// The catalogue controls the display order. The ledger controls the order of discovery.
internal sealed class MemorialProgress
{
    internal const string Original = "Thornsworth";
    internal readonly string CollectionId;
    internal readonly List<string> Catalog;
    internal readonly List<string> Created;
    internal int Count => Created.Count;
    internal int Total => Catalog.Count;
    internal int Remaining => Total - Count;
    internal bool Complete => Total > 0 && Remaining == 0;
    internal string Latest => Created.LastOrDefault();

    internal MemorialProgress(IEnumerable<string> designs, IEnumerable<string> editions, string collectionId = Original)
    {
        CollectionId = collectionId;
        Catalog = designs.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        Created = editions.Intersect(Catalog).ToList();
    }

    // Group only active designs. Each work keeps its global ID even if it changes collection.
    internal static List<MemorialProgress> Group(IEnumerable<(string Id, string Collection)> designs,
        IEnumerable<string> editions)
    {
        var owners = designs.Where(d => !string.IsNullOrWhiteSpace(d.Id)).DistinctBy(d => d.Id)
            .ToDictionary(d => d.Id, d => string.IsNullOrWhiteSpace(d.Collection) ? Original : d.Collection);
        var printed = editions.Where(id => id != null && owners.ContainsKey(id)).ToLookup(id => owners[id]);
        return owners.GroupBy(pair => pair.Value, pair => pair.Key)
            .Select(group => new MemorialProgress(group, printed[group.Key], group.Key)).ToList();
    }
}

internal static class MemorialPages
{
    internal const int Size = 3;
    internal static int Count(int total) => (total + Size - 1) / Size;
    internal static int First(int index) => index / Size * Size;

    // Keep the column where possible. A short final page always has a valid selection.
    internal static int Move(int index, int total, int direction)
    {
        if (total <= Size) return index;
        int page = (index / Size + direction + Count(total)) % Count(total);
        return System.Math.Min(page * Size + index % Size, total - 1);
    }
}
