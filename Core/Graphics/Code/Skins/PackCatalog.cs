using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ProjectRimFactory.Skins;

// The list of published packs in the repository of the mod. It is read only after the player opens its window.
internal static class PackCatalog
{
    private const int Format = 1;
    internal const string Page = "https://github.com/umanamente/rimfactory-evolved/tree/main/RetexturePacks";
    internal static string Address = "https://raw.githubusercontent.com/umanamente/rimfactory-evolved/main/RetexturePacks/";

    internal sealed record Entry(string Name, string Author, string Description, int Machines, string PackageId,
        ulong Steam, string Page, string Picture);

    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 4 << 20 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("RimFactoryEvolved");
        return client;
    }

    internal static async Task<List<Entry>> Load() =>
        Parse(await Client.GetStringAsync(Address + "catalog.json").ConfigureAwait(false));

    internal static Task<byte[]> Picture(Entry entry) => Client.GetByteArrayAsync(Address + entry.Picture);

    // An entry with a mistake is left out, so that it cannot hide the others.
    internal static List<Entry> Parse(string json)
    {
        using var file = JsonDocument.Parse(json);
        if (file.RootElement.GetProperty("format").GetInt32() != Format)
            throw new NotSupportedException("The catalog needs a newer version of the mod.");
        return file.RootElement.GetProperty("packs").EnumerateArray().Select(Read).Where(e => e != null).ToList();
    }

    private static Entry Read(JsonElement pack)
    {
        try
        {
            string page = Text(pack, "page", 300), picture = Text(pack, "picture", 100);
            ulong steam = pack.TryGetProperty("steam", out var id) ? ulong.Parse(id.GetString()) : 0;
            if (steam == 0 && page == "") return null;
            if (page != "" && !(Uri.TryCreate(page, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)) return null;
            if (!Regex.IsMatch(picture, @"^[\w-]+\.(png|jpg)$")) return null;
            string name = Text(pack, "name", 60);
            return name == "" ? null : new Entry(name, Text(pack, "author", 60), Text(pack, "description", 160),
                pack.GetProperty("machines").GetInt32(), Text(pack, "packageId", 60), steam, page, picture);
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
