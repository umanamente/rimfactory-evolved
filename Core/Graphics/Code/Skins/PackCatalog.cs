using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ProjectRimFactory.Skins;

// The list of published packs. It comes with the mod, so a new pack appears in it with an update of the mod.
internal static class PackCatalog
{
    internal const string Page = "https://github.com/umanamente/rimfactory-evolved/tree/main/RetexturePacks";

    internal sealed record Entry(string Name, string Author, string Description, int Machines, string PackageId,
        ulong Steam, string Picture);

    internal static List<Entry> Load(string mod) => Parse(File.ReadAllText(Path.Combine(mod, "RetexturePacks", "catalog.json")));

    internal static byte[] Picture(string mod, Entry entry) => File.ReadAllBytes(Path.Combine(mod, "RetexturePacks", entry.Picture));

    // An entry with a mistake is left out, so that it cannot hide the others.
    internal static List<Entry> Parse(string json)
    {
        using var file = JsonDocument.Parse(json);
        return file.RootElement.GetProperty("packs").EnumerateArray().Select(Read).Where(e => e != null).ToList();
    }

    private static Entry Read(JsonElement pack)
    {
        try
        {
            string picture = Text(pack, "picture", 100);
            if (!Regex.IsMatch(picture, @"^[\w-]+\.(png|jpg)$")) return null;
            string name = Text(pack, "name", 60);
            return name == "" ? null : new Entry(name, Text(pack, "author", 60), Text(pack, "description", 160),
                pack.GetProperty("machines").GetInt32(), Text(pack, "packageId", 60), ulong.Parse(pack.GetProperty("steam").GetString()), picture);
        }
        catch (Exception e) when (e is FormatException or OverflowException or InvalidOperationException or KeyNotFoundException
            or ArgumentNullException)
        {
            return null;
        }
    }

    // The game would read tags in a text as formatting.
    private static string Text(JsonElement pack, string key, int length)
    {
        string text = pack.TryGetProperty(key, out var value) ? value.GetString() ?? "" : "";
        text = text.Replace("<", "").Replace(">", "").Trim();
        return text.Length > length ? text[..length] : text;
    }
}
