using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Common;

public class DefChangeTracker
{
    // Settings and Lite mode share the loaded definitions. Callers own any mutable snapshots.
    private static readonly Dictionary<string, Dictionary<string, object>> ByProperty = new(StringComparer.Ordinal);

    public void AddDefaultValue(string defName, string keylet, object defaultValue)
    {
        keylet ??= string.Empty;
        if (!ByProperty.TryGetValue(keylet, out var definitions))
        {
            definitions = new Dictionary<string, object>(StringComparer.Ordinal);
            ByProperty.Add(keylet, definitions);
        }

        definitions[defName ?? string.Empty] = defaultValue;
    }

    public T GetDefaultValue<T>(string defName, string keylet) where T : class =>
        GetDefaultValue<T>(defName, keylet, null);

    public T GetDefaultValue<T>(string defName, string keylet, T defaultValue) =>
        ByProperty.TryGetValue(keylet ?? string.Empty, out var definitions) &&
        definitions.TryGetValue(defName ?? string.Empty, out var value)
            ? (T)value
            : defaultValue;

    public IEnumerable<T> GetAllWithKeylet<T>(string keylet)
    {
        if (keylet == null || !ByProperty.TryGetValue(keylet, out var definitions))
            yield break;

        foreach (var value in definitions.Values)
            yield return (T)value;
    }
}
