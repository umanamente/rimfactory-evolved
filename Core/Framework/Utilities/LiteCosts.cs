using System.Collections.Generic;

namespace ProjectRimFactory.Common;

internal static class LiteCosts
{
    internal static List<(T part, int count)> ExpandCosts<T>(List<(T part, int count)> costs,
        Dictionary<T, List<(T part, int count)>> parts) where T : notnull
    {
        // Build a new bill of materials. Reject a cyclic or overflowing recipe as a whole.
        var totals = new Dictionary<T, int>();
        var path = new HashSet<T>();
        var result = new List<(T part, int count)>();
        bool Add((T part, int count) item, int multiple)
        {
            var quantity = (long)multiple * item.count;
            if (quantity is < 0 or > int.MaxValue) return false;
            var def = item.part;
            if (parts.TryGetValue(def, out var inputs))
            {
                if (!path.Add(def)) return false;
                foreach (var input in inputs)
                    if (!Add(input, (int)quantity)) return false;
                path.Remove(def);
            }
            else if (totals.TryGetValue(def, out var index))
            {
                var existing = result[index];
                if (existing.count + quantity > int.MaxValue) return false;
                result[index] = (def, existing.count + (int)quantity);
            }
            else
            {
                totals.Add(def, result.Count);
                result.Add((def, (int)quantity));
            }
            return true;
        }

        foreach (var item in costs)
            if (!Add(item, 1)) return null;
        return result;
    }
}
