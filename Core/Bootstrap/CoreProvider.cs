using System;
using System.Collections.Generic;
using System.Linq;

namespace RimFactoryEvolved;

internal static class CoreProvider
{
    internal const string Revived = "spdskatr.projectrimfactory";
    internal const string Evolved = "umanamente.rimfactoryevolved";
    internal const string Lite = "zymex.prf.lite";

    internal static bool Matches(string id, string expected) =>
        string.Equals(id?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    internal static bool Contains(IEnumerable<string> ids, string expected) =>
        ids?.Any(id => Matches(id, expected)) == true;

    internal static bool CanSupply(string primary, List<string> alternatives, Func<string, bool> active)
    {
        if (!Matches(primary, Revived) && !Contains(alternatives, Revived))
            return false;

        // Respect another active provider, including a primary other than Revived.
        return !active(primary) && alternatives?.Any(id => !Matches(id, Evolved) && active(id)) != true;
    }
}
