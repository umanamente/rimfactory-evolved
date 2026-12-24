using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml.Linq;

namespace RimFactory.MachineTests;

/// <summary>Values that the documentation takes from the checkout's Defs, before mod settings apply.</summary>
internal sealed record Device(string DefName, string Type, string Label, string Description, string Module,
    string Menu, string Group, string[] Requires, string[] Research, string Size,
    SortedDictionary<string, int> Cost, int? StuffCount, string[] StuffCategories, int? WorkToBuild,
    int? ConstructionSkill, int? PowerUse, int? EnergyCapacity, bool Minifiable, string Texture, string Icon, string Source);

/// <summary>
/// Reads the objects in the construction menus from Defs and from Defs added by patches.
/// Parents from the base game are not available here, so inherited vanilla values stay empty.
/// </summary>
internal static class DeviceCatalog
{
    private static readonly HashSet<string> Kinds = ["ThingDef", "TerrainDef"];
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, NewLine = "\n", PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    internal static string Serialize(IReadOnlyList<Device> devices) => JsonSerializer.Serialize(devices, Json) + "\n";

    internal static IReadOnlyList<Device> Read(string root)
    {
        var defs = Defs(root);
        var byName = ByName(defs);
        var devices = new SortedDictionary<string, Device>(StringComparer.Ordinal);
        foreach (var (def, source, requires) in defs)
        {
            if (Text(def, "designationCategory") == null && Text(def, "designatorDropdown") == null) continue;
            var device = Convert(def, source, requires);
            device = device with { Description = new XmlDescriptionFields(def, byName).Fill(device.Description) };
            // Two integrations may offer the same device. Either one is sufficient.
            if (devices.TryGetValue(device.DefName, out var first))
            {
                if (first.Requires.Length == 0 || device.Requires.Length == 0)
                    throw new InvalidDataException($"{device.DefName} is defined in {first.Source} and {source}.");
                device = first with { Requires = [.. first.Requires.Union(device.Requires)] };
            }
            devices[device.DefName] = device;
        }
        return [.. devices.Values];
    }

    internal static Dictionary<string, XElement> ByName(IEnumerable<(XElement Def, string Source, string[] Requires)> defs) =>
        defs.Where(d => Text(d.Def, "defName") != null).GroupBy(d => Text(d.Def, "defName")!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Def, StringComparer.Ordinal);

    /// <summary>Every ThingDef and TerrainDef of the checkout with the values of its parents.</summary>
    internal static IReadOnlyList<(XElement Def, string Source, string[] Requires)> Defs(string root)
    {
        var parents = new Dictionary<string, XElement>(StringComparer.Ordinal);
        List<(XElement Def, string Source, string[] Requires)> found = [];
        foreach (var file in DataFiles(root, "Defs"))
        {
            var source = Relative(root, file);
            foreach (var def in XDocument.Load(file).Root!.Elements().Where(e => Kinds.Contains(e.Name.LocalName)))
            {
                if (def.Attribute("Name") is { } name) parents[def.Name + "/" + name.Value] = def;
                if (def.Attribute("Abstract")?.Value.ToLowerInvariant() != "true") found.Add((def, source, []));
            }
        }
        foreach (var file in DataFiles(root, "Patches"))
        {
            var source = Relative(root, file);
            foreach (var def in XDocument.Load(file).Descendants().Where(e =>
                         Kinds.Contains(e.Name.LocalName) && e.Parent?.Name == "value" && e.Element("defName") != null))
            {
                var mods = def.Ancestors().Select(a => a.Element("mods")).FirstOrDefault(m => m != null);
                found.Add((def, source, mods?.Elements("li").Select(m => m.Value.Trim()).ToArray() ?? []));
            }
        }

        return [.. found.Select(d => (Resolve(d.Def, parents, []), d.Source, d.Requires))];
    }

    private static IEnumerable<string> DataFiles(string root, string kind) =>
        new[] { "Core", "Modules", "Compatibility" }.Select(p => Path.Combine(root, p)).Where(Directory.Exists)
            .SelectMany(p => Directory.EnumerateFiles(p, "*.xml", SearchOption.AllDirectories))
            .Where(p => Relative(root, p).Split('/') is var parts &&
                        Array.IndexOf(parts, "Data") is > 0 and var i && parts.ElementAtOrDefault(i + 1) == kind)
            .Order(StringComparer.Ordinal);

    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    private static XElement Resolve(XElement def, Dictionary<string, XElement> parents, HashSet<string> visited)
    {
        if (def.Attribute("ParentName") is not { } parent ||
            !parents.TryGetValue(def.Name + "/" + parent.Value, out var source)) return def;
        if (!visited.Add(parent.Value)) throw new InvalidDataException($"Cyclic parent {parent.Value}.");
        return Merge(Resolve(source, parents, visited), def);
    }

    // The same rules as the game's XML inheritance. List entries accumulate,
    // named fields override, and Inherit="false" discards the parent's value.
    private static XElement Merge(XElement parent, XElement child)
    {
        if (child.Attribute("Inherit")?.Value.ToLowerInvariant() == "false") return new XElement(child);
        if (!child.HasElements) return child.Value.Trim().Length > 0 || !parent.HasElements ? new XElement(child) : new XElement(parent);
        var result = new XElement(child.Name, child.Attributes(), parent.Elements());
        foreach (var element in child.Elements())
        {
            var current = element.Name == "li" ? null : result.Element(element.Name);
            if (current == null) result.Add(element);
            else current.ReplaceWith(Merge(current, element));
        }
        return result;
    }

    private static Device Convert(XElement def, string source, string[] requires)
    {
        var comps = def.Element("comps")?.Elements("li").ToArray() ?? [];
        var power = Number(comps.Select(c => c.Element("basePowerConsumption")).LastOrDefault(e => e != null));
        return new Device(Text(def, "defName")!, def.Name.LocalName, Text(def, "label") ?? "",
            (Text(def, "description") ?? "").Replace("\\n", "\n").Replace("\r", ""), source[..source.IndexOf("/Data/", StringComparison.Ordinal)],
            Text(def, "designationCategory"), Text(def, "designatorDropdown"), requires, List(def, "researchPrerequisites"),
            Text(def, "size")?.Trim('(', ')').Replace(" ", "").Replace(",", "×") ?? (def.Name == "TerrainDef" ? null : "1×1"),
            new(def.Element("costList")?.Elements().ToDictionary(e => e.Name.LocalName, e => Number(e) ?? 0) ?? [], StringComparer.Ordinal),
            Number(def.Element("costStuffCount")), List(def, "stuffCategories"),
            Number(def.Element("statBases")?.Element("WorkToBuild")), Number(def.Element("constructionSkillPrerequisite")),
            power is > 0 ? power : null, Number(comps.Select(c => c.Element("storedEnergyMax")).LastOrDefault(e => e != null)),
            Text(def, "minifiedDef") != null, def.Element("graphicData")?.Element("texPath")?.Value.Trim() ?? Text(def, "texturePath"),
            Text(def, "uiIconPath"), source);
    }

    private static string Text(XElement def, string name) =>
        def.Element(name)?.Value.Trim() is { Length: > 0 } value ? value : null;

    private static string[] List(XElement def, string name) =>
        def.Element(name)?.Elements("li").Select(e => e.Value.Trim()).Distinct().ToArray() ?? [];

    private static int? Number(XElement value) =>
        double.TryParse(value?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? (int)Math.Round(number) : null;
}
