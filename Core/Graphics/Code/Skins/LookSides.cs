using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ProjectRimFactory.Skins;

// The sides of one picture change only together. Otherwise the machine would change its style when turned.
internal static class LookSides
{
    private static readonly Regex Side = new("_(north|east|south|west)(m?)$", RegexOptions.CultureInvariant);

    internal static IEnumerable<string[]> Sets(IEnumerable<string> textures) =>
        textures.GroupBy(t => Side.Replace(t, "_*$2")).Select(g => g.ToArray());
}
