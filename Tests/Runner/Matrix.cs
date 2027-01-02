using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using static RimFactory.MachineTests.Packages;

namespace RimFactory.MachineTests;

internal sealed record Row(string Name, string Action, params string[] Extra)
{
    public bool Simulation => Name.StartsWith("fixture-");
    public string[] Required => Extra.Where(id => id != Lite || !Simulation).ToArray();
    public string[] Order(bool old = false)
    {
        var dlc = Extra.Where(id => id.StartsWith(Core + ".")).ToArray();
        var other = Extra.Except(dlc).ToArray();
        string[] mods = old ? [Revived, .. other.Except([Revived])] :
            Name is "revived-first" or "lite-first" or "fixture-lite-first" ? [.. other, Evolved] : [Evolved, .. other];
        return ["brrainz.harmony", Core, .. dlc, .. mods];
    }
}

internal static class Matrix
{
    public static readonly Row[] Rows =
    [
        new("menu", "menu"), new("revived-first", "inspect", Revived),
        new("revived-last", "inspect", Revived), new("switch", "switch", Revived),
        new("switch-dlc", "switch", Royalty, Biotech, Odyssey, Revived),
        new("cancel", "cancel", Revived), new("short-write", "short-write", Revived),
        new("cli", "cli", Revived), new("autoload", "auto", Revived),
        new("guard-addon", "blocked", Revived, Drones),
        new("lite-first", "deny", Lite), new("lite-last", "deny", Lite), new("triple", "deny", Revived, Lite),
        new("fixture-lite-first", "deny", Lite), new("fixture-lite-last", "deny", Lite),
        new("fixture-triple", "deny", Revived, Lite), new("fixture-xml", "sort", Xml),
        new("core", "logistics"), new("royalty", "map", Royalty), new("ideology", "map", Ideology),
        new("biotech", "map", Biotech), new("odyssey", "map", Odyssey), new("anomaly", "map", Anomaly),
        new("rbo", "map", Royalty, Biotech, Odyssey), new("four-dlc", "map", Royalty, Ideology, Biotech, Odyssey),
        new("five-dlc", "map", Royalty, Ideology, Biotech, Anomaly, Odyssey),
        new("drones", "addon", Drones), new("materials", "addon", Materials), new("insanity", "addon", Insanity),
        new("addons", "addon", Drones, Materials, Insanity),
        new("localization-addons", "menu", Biotech, Odyssey, Drones, Insanity),
        new("rimfridge", "logistics", Fridge), new("pickup", "logistics", Pickup),
        new("fridge-pickup", "logistics", Fridge, Pickup),
        new("rimatomics", "map", Atomic), new("rtfuse", "map", Fuse),
        new("nutrient-paste", "map", ExpandedFramework, Paste), new("bill-tab", "map", NiceBills),
        new("combat-extended", "map", Combat),
        new("neceros-vaults", "map", Vaults), new("item-totals", "map", Totals), new("retextured", "map", Retexture),
        new("mint-menus", "map", Mint), new("lights-out", "map", Lights), new("adaptive-storage", "map", Adaptive),
        new("quality-builder", "map", Quality), new("social-interactions", "map", Social),
        new("isorim", "map", Iso), new("buy-anything", "map", Adaptive, Trade),
        new("research-powl", "map", Powl), new("research-tree", "map", Tree), new("jewelry", "map", Jewelry),
        new("fishing", "map", ExpandedFramework, Fishing),
        new("fishing-odyssey", "map", Odyssey, ExpandedFramework, Fishing),
        new("alpha-biomes", "map", ExpandedFramework, AlphaBiomes),
        new("cooking", "map", ExpandedFramework, Cooking), new("sushi", "map", ExpandedFramework, Cooking, Fishing, Sushi),
        new("recycling", "map", Biotech, ExpandedFramework, Recycling), new("brewing", "map", ExpandedFramework, Brewing),
        new("fish-industry", "map", FishIndustry), new("fish-industry-odyssey", "map", Odyssey, FishIndustry),
        new("steelmaking", "map", Coal, Steelmaking), new("medieval", "map", ExpandedFramework, Medieval),
        new("compact", "map", Compact), new("save-our-ship", "map", Ideology, Vehicles, Ship),
        new("haul-guard", "logistics", "local.rimworld.haulloopguard"),
        new("construction", "logistics", "dhultgren.smarterconstruction"),
        new("construction-fridge", "logistics", "dhultgren.smarterconstruction", Fridge),
        new("work-fridge", "logistics", "local.rimworld.haulloopguard", Fridge),
        new("recipes", "logistics", Materials), new("recipes-fridge", "logistics", Materials, Fridge),
        new("migrate-drones", "migration", Revived, Drones),
        new("migrate-materials", "migration", Revived, Materials),
        new("migrate-insanity", "migration", Revived, Insanity)
    ];
    internal static IEnumerable<string> Names => Rows.Select(r => r.Name);

    // Every supplied mod also gets the factory trial next to Evolved under its own name: a new map, a save and a reload.
    // The mods that it requires go before it when their folders are supplied too.
    internal static Row[] Supplied(IEnumerable<string> folders)
    {
        var found = folders.Select(f => XDocument.Load(Path.Combine(f, "About/About.xml")).Root)
            .ToDictionary(m => m.Element("packageId").Value.ToLowerInvariant());
        foreach (string id in new[] { Revived, Lite, Evolved, "brrainz.harmony" }) found.Remove(id);
        IEnumerable<string> Needs(string id) => new[] { found[id].Element("modDependencies"),
                found[id].Element("modDependenciesByVersion")?.Element("v1.7") }
            .SelectMany(list => list?.Elements("li") ?? []).Select(d => d.Element("packageId")?.Value.ToLowerInvariant())
            .Where(d => d != null && found.ContainsKey(d));
        string[] With(string id, HashSet<string> seen) => seen.Add(id) ? [.. Needs(id).SelectMany(d => With(d, seen)), id] : [];
        return found.Keys.Select(id => new Row("mod-" + id, "map", With(id, []))).ToArray();
    }

    internal static bool Applies(XElement rule, string[] order)
    {
        IEnumerable<string> Ids(string attr) => ((string)rule.Attribute(attr) ?? "")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        bool Enabled(string id) => order.Contains(id, StringComparer.OrdinalIgnoreCase);
        return (!Ids("IfModActive").Any() || Ids("IfModActive").Any(Enabled)) &&
            Ids("IfModActiveAll").All(Enabled) && !Ids("IfModNotActive").Any(Enabled);
    }

    internal static string[] Folders(XElement rules, string[] order) =>
        rules.Elements("li").Where(r => Applies(r, order)).Select(r => r.Value == "/" ? "." : r.Value).ToArray();

    internal static void VerifyRuntime(RuntimeState state, string[] active, XElement rules)
    {
        if (!state.Mods.Select(m => m.Id).SequenceEqual(active, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException("Wrong active order: " + string.Join(", ", state.Mods.Select(m => m.Id)));
        bool conflict = active.Contains(Evolved) && (active.Contains(Revived) || active.Contains(Lite));
        var provider = state.Mods.Single(m => m.Id == (active.Contains(Evolved) ? Evolved : Revived));
        var dll = conflict ? "RimFactoryEvolved.Conflict.dll" : "ProjectRimFactory.dll";
        if (provider.Modules.Length != 1 || Path.GetFileName(provider.Modules.Single().Path) != dll ||
            (conflict ? provider.Things != 0 : provider.Things <= 0))
            throw new InvalidDataException("Wrong DLL or gameplay definitions for " + provider.Id);
        if (provider.Id == Evolved && (!provider.Folders.Order().SequenceEqual(Folders(rules, active).Order()) ||
            conflict && !provider.Folders.SequenceEqual(["Conflict"]) || !conflict && !provider.Folders.Contains(".")))
            throw new InvalidDataException("Wrong Evolved content folders: " + string.Join(", ", provider.Folders));
        if (active.Contains(Revived) ? state.PortOwner != Revived :
            conflict ? state.PortOwner == Evolved : state.PortOwner != Evolved)
            throw new InvalidDataException("Unexpected port provider: " + state.PortOwner);
        if (!conflict && state.Mods.Any(m => m.Missing.Length != 0))
            throw new InvalidDataException("Unsatisfied dependencies: " + string.Join(", ", state.Mods.SelectMany(m => m.Missing)));
    }

    internal static void VerifySwitch(string original, string current, string[] backups, bool switched, bool failedWrite)
    {
        var before = XDocument.Load(original).Root;
        var after = XDocument.Load(current).Root;
        static IEnumerable<string> List(XElement root, string name) =>
            root.Element(name).Elements("li").Select(e => e.Value);
        var order = List(before, "activeMods");
        if (switched && !order.Contains(Revived) ||
            !List(after, "activeMods").SequenceEqual(switched ? order.Where(id => id != Revived) : order) ||
            !List(before, "knownExpansions").SequenceEqual(List(after, "knownExpansions")) ||
            !switched && RunRequest.Hash(original) != RunRequest.Hash(current) ||
            backups.Length != (switched || failedWrite ? 1 : 0) ||
            backups.Any(path => RunRequest.Hash(path) != RunRequest.Hash(original)))
            throw new InvalidDataException("Unexpected profile or backup change.");
    }

    internal static void VerifySave(FactoryState saved, FactoryState entry, string message = "Map state diverged on load.")
    {
        if (saved.Tick != entry.Tick || !saved.Ids.SequenceEqual(entry.Ids) || !saved.Research.SequenceEqual(entry.Research)
            || !saved.Bills.SequenceEqual(entry.Bills) || !saved.Counts.SequenceEqual(entry.Counts))
            throw new InvalidDataException(message + " Compare factory.json snapshots.");
    }
}
