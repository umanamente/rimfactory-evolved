using System;
using System.Collections.Generic;
using System.Linq;
using static RimFactoryEvolved.CoreProvider;

namespace RimFactoryEvolved.Conflict;

internal record Requirement(string Primary, List<string> Alternatives = null);

internal record Package(string Id, string BaseId, string Name, Requirement[] Dependencies,
    string[] Before, string[] After, List<string> Incompatible);

internal static class SwitchPlan
{
    internal static bool UsesCommandLine(IEnumerable<string> args) =>
        args.Any(arg => arg.Equals("-mod", StringComparison.OrdinalIgnoreCase) ||
                        arg.StartsWith("-mod=", StringComparison.OrdinalIgnoreCase));

    internal static bool MatchesProfile(Package[] mods, IEnumerable<string> loaded, IEnumerable<string> saved)
    {
        if (mods.Any(m => m == null || string.IsNullOrWhiteSpace(m.Id) || string.IsNullOrWhiteSpace(m.BaseId)))
            return false;

        var ids = mods.Select(m => m.Id).ToArray();
        var active = mods.Select(m => m.BaseId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return active.Count == ids.Length && active.Contains(Revived) && active.Contains(Evolved) &&
               !active.Contains(Lite) && ids.SequenceEqual(loaded) && ids.SequenceEqual(saved);
    }

    // Only a declared, active alternative is sufficient for a one-click migration.
    // A dependency supplied by Evolved at runtime says nothing about the player's save.
    internal static (string[] Order, string[] Unverified) Blockers(Package[] mods)
    {
        int core = Array.FindIndex(mods, m => Matches(m.BaseId, Evolved));
        var evolved = mods[core];
        var remaining = mods.Select(m => m.BaseId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        remaining.Remove(Revived);
        var order = new List<string>();
        var unverified = new List<string>();

        for (int i = 0; i < mods.Length; i++)
        {
            var mod = mods[i];
            if (Matches(mod.BaseId, Revived) || i == core)
                continue;

            bool needsCore = false;
            bool legacy = false;
            foreach (var dep in mod.Dependencies)
            {
                bool usesEvolved = Matches(dep.Primary, Evolved) && Contains(dep.Alternatives, Revived);
                if (!usesEvolved && !CanSupply(dep.Primary, dep.Alternatives, remaining.Contains))
                    continue;

                needsCore = true;
                if (!usesEvolved && !Contains(dep.Alternatives, Evolved))
                    legacy = true;
            }

            if (legacy || Contains(mod.Incompatible, Evolved) || Contains(evolved.Incompatible, mod.BaseId))
                unverified.Add(mod.Name);

            bool before = Contains(mod.Before, Evolved) || Contains(evolved.After, mod.BaseId) ||
                          needsCore && Contains(mod.Before, Revived);
            bool after = Contains(mod.After, Evolved) || Contains(evolved.Before, mod.BaseId) ||
                         needsCore && (Contains(mod.After, Revived) || !before);
            if (before && i > core || after && i < core)
                order.Add(mod.Name);
        }

        return (order.ToArray(), unverified.ToArray());
    }
}
