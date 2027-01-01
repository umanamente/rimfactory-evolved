using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RimFactory.MachineTests;

/// <summary>Checks links, device articles and generated device data. See Docs/maintainers/Documentation.</summary>
internal static class DocsAudit
{
    internal sealed record Article(string Path, Dictionary<string, string> Fields, string Body);

    internal const string Folder = "Docs/Gamers/Devices";
    internal const string Data = Folder + "/devices.json";
    internal const string Index = Folder + "/README.md";
    private const string Decisions = "Docs/maintainers/ADR";
    private static readonly string[] Fields = ["id", "defName", "category", "family", "related", "requires", "scene", "language"];
    private static readonly string[] Static = ["What it does", "How to build", "Related devices"];
    private static readonly string[] Active = [.. Static, "Operating states", "Common problems", "Technical details"];
    private static readonly Regex Link = new(@"\]\(([^)\s]+)\)");
    private static readonly Regex Summary = new(@"\A# .+\n\n<!-- summary: \S.{18,198}\S -->\n");
    private static readonly Regex Heading = new(@"(?m)^#{1,6} +(.+?)\s*$");
    private static readonly HashSet<string> Skipped = [".git", ".local", ".vs", "artifacts", "obj", "bin", "node_modules"];

    internal static int Run(string root, bool write)
    {
        var devices = DeviceCatalog.Read(root);
        if (write)
        {
            Save(root, TestedMods.Guide, TestedMods.Render(root));
            Save(root, Data, DeviceCatalog.Serialize(devices));
            Save(root, Index, BuildIndex(devices, ReadArticles(root, [])));
        }
        var errors = Check(root, devices);
        foreach (var error in errors) Console.Error.WriteLine(error);
        Console.WriteLine($"Docs {(errors.Count == 0 ? "PASS" : "FAIL")}. {devices.Count} devices, {errors.Count} errors.");
        return errors.Count == 0 ? 0 : 1;
    }

    private static void Save(string root, string path, string text)
    {
        Directory.CreateDirectory(Path.Combine(root, Folder));
        File.WriteAllText(Path.Combine(root, path), text, new UTF8Encoding(false));
    }

    internal static List<string> Check(string root, IReadOnlyList<Device> devices)
    {
        List<string> errors = [];
        CheckLinks(root, errors);
        CheckSummaries(root, errors);
        var articles = ReadArticles(root, errors);
        var known = devices.ToDictionary(d => d.DefName, StringComparer.Ordinal);
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var article in articles)
        {
            string Field(string name) => article.Fields.GetValueOrDefault(name, "");
            foreach (var name in Fields.Where(f => !article.Fields.ContainsKey(f))) errors.Add($"{article.Path}: missing field {name}.");
            foreach (var name in article.Fields.Keys.Except(Fields)) errors.Add($"{article.Path}: unknown field {name}.");
            if (!ids.TryAdd(Field("id"), article.Path)) errors.Add($"{article.Path}: duplicate id {Field("id")}, also in {ids[Field("id")]}.");
            if (!known.TryGetValue(Field("defName"), out var device))
            {
                errors.Add($"{article.Path}: {Field("defName")} is not a buildable device.");
                continue;
            }
            if (Path.GetFileNameWithoutExtension(article.Path) != device.DefName || Field("id") != "device/" + device.DefName)
                errors.Add($"{article.Path}: file name and id must match {device.DefName}.");
            if (!article.Path.StartsWith($"{Folder}/{Field("category")}/", StringComparison.Ordinal))
                errors.Add($"{article.Path}: category {Field("category")} does not match the directory.");
            if (!Items(Field("requires")).Order().SequenceEqual(device.Requires.Order()))
                errors.Add($"{article.Path}: requires must be [{string.Join(", ", device.Requires)}].");
            if (!Field("scene").StartsWith("scene/", StringComparison.Ordinal)) errors.Add($"{article.Path}: invalid scene.");
            if (Field("language") != "en") errors.Add($"{article.Path}: the source language is en.");
            foreach (var related in Items(Field("related")).Where(r => !known.ContainsKey(r) || r == device.DefName))
                errors.Add($"{article.Path}: unknown related device {related}.");
            var headings = Heading.Matches(article.Body).Select(m => m.Groups[1].Value).ToArray();
            if (headings.FirstOrDefault() is not { } title || !title.Equals(device.Label, StringComparison.OrdinalIgnoreCase))
                errors.Add($"{article.Path}: the title must be \"{device.Label}\".");
            foreach (var name in (Field("category") == "Decorations" ? Static : Active).Except(headings))
                errors.Add($"{article.Path}: missing section \"{name}\".");
        }
        var covered = articles.Select(a => a.Fields.GetValueOrDefault("defName")).ToHashSet();
        foreach (var device in devices.Where(d => !covered.Contains(d.DefName))) errors.Add($"{device.DefName}: no device article.");
        CheckGenerated(root, TestedMods.Guide, TestedMods.Render(root), errors);
        CheckGenerated(root, Data, DeviceCatalog.Serialize(devices), errors);
        CheckGenerated(root, Index, BuildIndex(devices, articles), errors);
        return errors;
    }

    private static void CheckSummaries(string root, List<string> errors)
    {
        var folder = Path.Combine(root, Decisions);
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.EnumerateFiles(folder, "*.md").Order(StringComparer.Ordinal))
            if (Path.GetFileName(file) != "README.md" && !Summary.IsMatch(File.ReadAllText(file).ReplaceLineEndings("\n")))
                errors.Add($"{Decisions}/{Path.GetFileName(file)}: put <!-- summary: ... --> below the title, 20 to 200 characters about what the article tells.");
    }

    private static void CheckGenerated(string root, string path, string expected, List<string> errors)
    {
        var file = Path.Combine(root, path);
        if (!File.Exists(file) || File.ReadAllText(file).ReplaceLineEndings("\n") != expected)
            errors.Add($"{path}: out of date. Run --docs --write.");
    }

    private static string[] Items(string list) =>
        list.Trim('[', ']').Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(i => i.Trim('"')).ToArray();

    internal static List<Article> ReadArticles(string root, List<string> errors)
    {
        List<Article> articles = [];
        var folder = Path.Combine(root, Folder);
        if (!Directory.Exists(folder)) return articles;
        foreach (var file in Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var path = Path.GetRelativePath(root, file).Replace('\\', '/');
            // Pages about a shared mechanism live beside the articles as README files.
            if (Path.GetFileName(file) == "README.md") continue;
            var text = File.ReadAllText(file).ReplaceLineEndings("\n");
            var end = text.StartsWith("---\n", StringComparison.Ordinal) ? text.IndexOf("\n---\n", 4, StringComparison.Ordinal) : -1;
            if (end < 0)
            {
                errors.Add($"{path}: no metadata.");
                continue;
            }
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var line in text[4..end].Split('\n'))
            {
                var split = line.IndexOf(": ", StringComparison.Ordinal);
                if (split < 1 || !fields.TryAdd(line[..split], line[(split + 2)..].Trim().Trim('"')))
                    errors.Add($"{path}: invalid metadata line \"{line}\".");
            }
            articles.Add(new(path, fields, text[(end + 5)..]));
        }
        return articles;
    }

    private static string BuildIndex(IReadOnlyList<Device> devices, List<Article> articles)
    {
        var known = devices.ToDictionary(d => d.DefName, StringComparer.Ordinal);
        var text = new StringBuilder("""
            <!-- Generated by Tests/Runner --docs --write. Do not edit. -->
            # Device catalog

            Values come from the mod's definitions with default settings. Difficulty, mod settings and other mods can change them in the game. Names of materials and research are internal names. Return to the [player documentation](../README.md).

            """.ReplaceLineEndings("\n"));
        foreach (var category in articles.Where(a => known.ContainsKey(a.Fields.GetValueOrDefault("defName", "")))
                     .GroupBy(a => a.Fields.GetValueOrDefault("category", "")).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            text.Append($"\n## {Regex.Replace(category.Key, "(?<=[a-z])(?=[A-Z])", " ")}\n\n" +
                        "| Device | Size | Cost | Power | Research |\n|---|---|---|---|---|\n");
            foreach (var article in category)
            {
                var device = known[article.Fields["defName"]];
                var cost = device.Cost.Select(c => $"{c.Value} {c.Key}").ToList();
                if (device.StuffCount is > 0) cost.Insert(0, $"{device.StuffCount} {string.Join("/", device.StuffCategories)}");
                text.Append($"| [{device.Label}]({article.Path[(Folder.Length + 1)..]}) | {device.Size ?? "tile"} | " +
                            $"{Cell(string.Join(", ", cost))} | {(device.PowerUse is { } power ? power + " W" : "–")} | " +
                            $"{Cell(string.Join(", ", device.Research))} |\n");
            }
        }
        return text.ToString();
    }

    private static string Cell(string value) => value.Length > 0 ? value : "–";

    private static void CheckLinks(string root, List<string> errors)
    {
        var files = new HashSet<string>(StringComparer.Ordinal);
        var folders = new HashSet<string>(StringComparer.Ordinal) { "" };
        void Walk(string folder, string prefix)
        {
            foreach (var file in Directory.EnumerateFiles(folder)) files.Add(prefix + Path.GetFileName(file));
            foreach (var child in Directory.EnumerateDirectories(folder))
            {
                var name = Path.GetFileName(child);
                if (Skipped.Contains(name) || File.GetAttributes(child).HasFlag(FileAttributes.ReparsePoint)) continue;
                folders.Add(prefix + name);
                Walk(child, prefix + name + "/");
            }
        }
        Walk(root, "");

        var anchors = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        string Body(string path) => Regex.Replace(File.ReadAllText(Path.Combine(root, path)).ReplaceLineEndings("\n"),
            @"(?ms)^```.*?^```", "");
        HashSet<string> Anchors(string path)
        {
            if (anchors.TryGetValue(path, out var result)) return result;
            result = [];
            var repeats = new Dictionary<string, int>();
            foreach (Match match in Heading.Matches(Body(path)))
            {
                var title = Regex.Replace(match.Groups[1].Value, @"\[([^]]*)\]\([^)]*\)", "$1");
                var slug = Regex.Replace(title.ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-');
                var count = repeats[slug] = repeats.GetValueOrDefault(slug) + 1;
                result.Add(count == 1 ? slug : $"{slug}-{count - 1}");
            }
            return anchors[path] = result;
        }

        var graph = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var file in files.Where(f => f.EndsWith(".md", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            var targets = graph[file] = [];
            foreach (Match match in Link.Matches(Body(file)))
            {
                var link = match.Groups[1].Value;
                if (Regex.IsMatch(link, "^[a-z]+:")) continue;
                var parts = link.Split('#', 2);
                var target = parts[0].Length == 0 ? file : Normalize(file, parts[0]);
                if (target == null || !files.Contains(target) && !folders.Contains(target) ||
                    parts.Length == 2 && (!files.Contains(target) || !Anchors(target).Contains(parts[1])))
                    errors.Add($"{file}: broken link {link}.");
                else targets.Add(target);
            }
        }
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var next = new Stack<string>(["Docs/README.md"]);
        while (next.TryPop(out var page))
            if (reached.Add(page))
                foreach (var target in graph.GetValueOrDefault(page, [])) next.Push(target);
        // A program adds the folders of the releases, so no page has to list them.
        foreach (var page in graph.Keys.Where(p => Regex.IsMatch(p, "^Docs/(?!ReleaseNotes/.+/)") && !reached.Contains(p)))
            errors.Add($"{page}: not reachable from Docs/README.md.");
    }

    private static string Normalize(string file, string link)
    {
        var parts = new List<string>(file.Split('/')[..^1]);
        foreach (var part in link.TrimEnd('/').Split('/'))
        {
            if (part == ".") continue;
            if (part != "..") parts.Add(part);
            else if (parts.Count == 0) return null;
            else parts.RemoveAt(parts.Count - 1);
        }
        return string.Join('/', parts);
    }
}
