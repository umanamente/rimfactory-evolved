using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RimFactory.MachineTests;

internal static class TestedMods
{
    internal const string Data = "Docs/Gamers/Compatibility/mods.json";
    internal const string Guide = "Docs/Gamers/Compatibility.md";
    internal const string Start = "<!-- tested-mods:start -->";
    internal const string End = "<!-- tested-mods:end -->";

    // Keep hand-written guidance on both sides of the generated table.
    internal static string Render(string root)
    {
        var guide = File.ReadAllText(Path.Combine(root, Guide)).ReplaceLineEndings("\n");
        var begin = guide.IndexOf(Start, StringComparison.Ordinal);
        var end = guide.IndexOf(End, StringComparison.Ordinal);
        if (begin < 0 || end < begin || begin != guide.LastIndexOf(Start, StringComparison.Ordinal)
            || end != guide.LastIndexOf(End, StringComparison.Ordinal))
            throw new InvalidDataException($"{Guide} needs one tested-mods block.");

        using var data = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, Data)));
        if (data.RootElement.GetProperty("schemaVersion").GetInt32() != 1)
            throw new InvalidDataException($"{Data} has an unsupported schema version.");
        var ids = new HashSet<string>();
        var table = new StringBuilder(guide[..(begin + Start.Length)]).Append("\n\n")
            .Append("| Mod on Steam | Result | Checked by | Mod version | Evolved | RimWorld | Tested (UTC) |\n")
            .Append("|---|---|---|---|---|---|---|\n");
        foreach (var mod in data.RootElement.GetProperty("mods").EnumerateArray())
        {
            var id = Text(mod, "workshopId");
            var url = Text(mod, "steamUrl");
            if (!Regex.IsMatch(id, "^[1-9][0-9]*$") || !ids.Add(id)
                || url != "https://steamcommunity.com/sharedfiles/filedetails/?id=" + id)
                throw new InvalidDataException($"{Data} needs a unique Workshop ID and matching Steam URL for {id}.");
            Text(mod, "packageId");
            var name = Text(mod, "name").Replace("[", "\\[").Replace("]", "\\]");
            table.Append($"| [{name}]({url}) | ");
            var tests = mod.GetProperty("tests");
            if (tests.GetArrayLength() == 0)
            {
                table.Append("Not tested | — | — | — | — | — |\n");
                continue;
            }
            var previous = DateOnly.MinValue;
            foreach (var run in tests.EnumerateArray())
            {
                if (!DateOnly.TryParseExact(Text(run, "testedAt"), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date) || date < previous)
                    throw new InvalidDataException($"{Data} needs valid test dates in ascending order for {id}.");
                previous = date;
                if (!Regex.IsMatch(Text(run, "workshopManifestId"), "^[1-9][0-9]*$"))
                    throw new InvalidDataException($"{Data} needs a Workshop manifest ID for {id}.");
                if (run.GetProperty("testedFeatures").GetArrayLength() == 0)
                    throw new InvalidDataException($"{Data} needs test coverage for {id}.");
                Check(run, id);
            }

            var last = tests[tests.GetArrayLength() - 1];
            var status = Text(last, "status") switch
            {
                "compatible" => "Compatible",
                "limited" => "Partially compatible",
                "patch_required" => "Patch required",
                "incompatible" => "Incompatible",
                _ => throw new InvalidDataException($"{Data} has an unknown test result for {id}.")
            };
            if (last.TryGetProperty("featureIncluded", out var included) && included.GetBoolean())
                status += " (feature included)";
            var version = last.GetProperty("modVersion").ValueKind == JsonValueKind.Null ? "Unlisted" : Text(last, "modVersion");
            table.Append($"{status} | {Check(last, id)} | {version} | {Text(last, "rfeVersion")} | {Text(last, "rimWorldVersion")} | {Text(last, "testedAt")} |\n");
        }
        return table.Append('\n').Append(guide[end..]).ToString();
    }

    // A scenario exercises the features of the mod. The general check only starts, saves and loads a colony with it.
    private static string Check(JsonElement run, string id) =>
        (run.TryGetProperty("coverage", out var kind) ? kind.GetString() : "feature") switch
        {
            "feature" => "Scenario",
            "smoke" => "Load and save",
            _ => throw new InvalidDataException($"{Data} has an unknown kind of check for {id}.")
        };

    private static string Text(JsonElement entry, string key)
    {
        var value = entry.GetProperty(key).GetString();
        if (string.IsNullOrWhiteSpace(value) || value.Contains('\n') || value.Contains('\r'))
            throw new InvalidDataException($"{Data} needs a single line for {key}.");
        return value.Replace("|", "\\|");
    }
}
