using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using static RimFactoryEvolved.CoreProvider;

namespace ProjectRimFactory.Common;

internal static class RevivedCompatibility
{
    // Never enable a second branch in a mod that selects its own Evolved definitions.
    // Check all files belonging to this package before editing any of them.
    internal static void AdaptRequirements(IEnumerable<XmlDocument> documents)
    {
        var pending = new List<(XmlAttribute Attribute, string Value)>();
        foreach (var document in documents)
        {
            var root = document?.DocumentElement;
            if (root?.Name != "Defs")
                continue;

            foreach (XmlAttribute attribute in root.SelectNodes(".//@MayRequire | .//@MayRequireAnyOf"))
            {
                var ids = attribute.Value.Split(',');
                if (Contains(ids, Evolved))
                    return;
                if (attribute.OwnerElement?.ParentNode != root || !Contains(ids, Revived))
                    continue;

                var updated = ids.Select(id => Matches(id, Revived) ? Evolved : id);
                pending.Add((attribute, string.Join(",", updated)));
            }
        }

        foreach (var edit in pending)
            edit.Attribute.Value = edit.Value;
    }
}

// Edges point from an earlier mod to a later one. Only active packages participate.
internal sealed class AddonLoadOrder
{
    private readonly Dictionary<string, HashSet<string>> successors = new(StringComparer.OrdinalIgnoreCase);

    internal AddonLoadOrder(IEnumerable<string> active)
    {
        foreach (var id in active)
            successors.TryAdd(id, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    }

    internal void Add(string earlier, string later)
    {
        if (successors.TryGetValue(earlier, out var next) && successors.ContainsKey(later))
            next.Add(later);
    }

    internal bool TryOrder(string addon, bool beforeCore, out bool needsRule)
    {
        var earlier = beforeCore ? addon : Evolved;
        var later = beforeCore ? Evolved : addon;
        needsRule = false;
        if (HasPath(later, earlier))
            return false;
        needsRule = successors[earlier].Add(later);
        return true;
    }

    private bool HasPath(string from, string to)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>();
        pending.Push(from);
        while (pending.TryPop(out var id))
        {
            if (Matches(id, to))
                return true;
            if (visited.Add(id))
                foreach (var next in successors[id])
                    pending.Push(next);
        }
        return false;
    }
}
