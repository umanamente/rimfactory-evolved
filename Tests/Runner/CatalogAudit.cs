using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace RimFactory.MachineTests;

internal sealed class CatalogAudit
{
    internal sealed record Entry(string Scope, string Language)
    {
        public Dictionary<string,string> Keyed { get; } = [];
        public Dictionary<string,string> DefInjected { get; } = [];
        public List<string> Missing { get; } = [];
        public List<string> Extra { get; } = [];
        public List<string> SameAsEnglish { get; } = [];
    }

    private readonly List<Entry> catalogs = [];
    private readonly Dictionary<string,string> references = new();
    private readonly List<string> external = [];
    public List<string> Errors { get; } = [];
    public List<string> Review { get; } = [];
    private static readonly Regex Token = new(@"\{([a-zA-Z_0-9.]+)(?::[^{}]*)?\}|\[([a-zA-Z_0-9.]+)_[a-zA-Z]+(?:\s+[^\]]+)?\]");
    private static readonly Regex Rich = new(@"<(/?)(b|i|size|color|link|material|quad)(?:=[^<>]+)?\s*>", RegexOptions.IgnoreCase);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    // Keep multiplicities. Grammar and number formatting inside an argument may vary by language.
    internal static string Parameters(string text) => string.Join(" ", Token.Matches(text)
        .Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Order(StringComparer.Ordinal));

    internal static bool Balanced(string text)
    {
        var stack = new Stack<string>();
        foreach (Match tag in Rich.Matches(text))
        {
            string name = tag.Groups[2].Value.ToLowerInvariant();
            if (name == "quad") continue;
            if (tag.Groups[1].Length == 0) stack.Push(name);
            else if (!stack.TryPop(out var start) || start != name) return false;
        }
        var rest = Regex.Replace(Token.Replace(text, ""), @"\{[a-fA-F0-9]{8}-(?:[a-fA-F0-9]{4}-){3}[a-fA-F0-9]{12}\}", "");
        return stack.Count == 0 && !rest.Any(c => c is '{' or '}');
    }

    internal static IReadOnlyList<string> CompileSources(string source, bool verifyCheckout = false)
    {
        string[] projects = ["Build/ProjectRimFactory.csproj", "Compatibility/RimFactory/Conflict/RimFactoryEvolved.Conflict.csproj"];
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string project in projects)
        {
            var info = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = source, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true,
                ArgumentList = { "msbuild", project, "-p:Configuration=Release", "-getItem:Compile" }
            };
            using var process = Process.Start(info) ?? throw new InvalidOperationException($"Cannot evaluate {project}");
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(60000))
            {
                process.Kill(entireProcessTree: true);
                throw new InvalidDataException($"Compile evaluation timed out: {project}");
            }
            var json = output.GetAwaiter().GetResult();
            var diagnostic = errors.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
                throw new InvalidDataException($"Cannot evaluate Compile in {project}: {diagnostic}\n{json}");
            var input = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var result = JsonDocument.Parse(json);
                foreach (var item in result.RootElement.GetProperty("Items").GetProperty("Compile").EnumerateArray())
                {
                    var file = Path.GetFullPath(item.GetProperty("FullPath").GetString());
                    var relative = Path.GetRelativePath(source, file);
                    if (Path.IsPathRooted(relative) || relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Contains(".."))
                        throw new InvalidDataException($"Compile input outside checkout: {file}");
                    if (!File.Exists(file) || !input.Add(file))
                        throw new InvalidDataException($"Missing or duplicate Compile input in {project}: {file}");
                }
            }
            catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                throw new InvalidDataException($"Invalid Compile evaluation for {project}: {error.Message}", error);
            }
            if (input.Count == 0) throw new InvalidDataException($"Empty Compile evaluation for {project}");
            if (verifyCheckout) VerifyCompileInventory(source, project, input);
            files.UnionWith(input);
        }
        return files.Order(StringComparer.Ordinal).ToArray();
    }

    private static readonly string[] IgnoredSourceDirectories = ["bin", "obj", ".local", ".git", "artifacts", "__pycache__"];

    private static void RequireUnlinked(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException($"Linked path is not supported: {path}");
    }

    private static void RequireUnlinkedAncestors(string path)
    {
        for (string current = Path.GetFullPath(path); current != null; current = Path.GetDirectoryName(current))
            RequireUnlinked(current);
    }

    private static IEnumerable<string> TreeFiles(string directory, Func<string, bool> skipDirectory)
    {
        RequireUnlinked(directory);
        foreach (string entry in Directory.EnumerateFileSystemEntries(directory))
        {
            if (Directory.Exists(entry) && skipDirectory(entry)) continue;
            RequireUnlinked(entry);
            if (Directory.Exists(entry))
            {
                foreach (string child in TreeFiles(entry, skipDirectory)) yield return child;
            }
            else yield return entry;
        }
    }

    private static void VerifyCompileInventory(string source, string project, HashSet<string> evaluated)
    {
        source = Path.GetFullPath(source);
        RequireUnlinkedAncestors(source);
        var expected = new HashSet<string>(StringComparer.Ordinal);
        const string conflictRoot = "Compatibility/RimFactory/Conflict";
        bool Skip(string path) => IgnoredSourceDirectories.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);
        string Relative(string path) => Path.GetRelativePath(source, path).Replace('\\', '/');
        bool InConflict(string path) => Relative(path).StartsWith(conflictRoot + "/", StringComparison.OrdinalIgnoreCase);
        bool IsMainSource(string path) => !InConflict(path) &&
            !Relative(path).Split('/').Contains("Tests", StringComparer.OrdinalIgnoreCase);
        void Collect(string relative, Func<string, bool> include, bool requireOwner, bool conflict = false)
        {
            string directory = Path.GetFullPath(Path.Combine(source, relative));
            if (!Directory.Exists(directory))
                throw new InvalidDataException($"Missing checkout source root: {relative}");
            RequireUnlinkedAncestors(directory);
            // Discover ownership throughout the module tree, including Tests and Conflict.
            // The source inventory below applies the distinct compile exclusions.
            var tree = TreeFiles(directory, path => !conflict && (Skip(path) ||
                !requireOwner && Path.GetFileName(path).Equals("Tests", StringComparison.OrdinalIgnoreCase))).ToArray();
            var owners = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (requireOwner)
            {
                foreach (string manifest in tree.Where(path => Path.GetFileName(path) == "Module.xml"))
                    owners.Add(Path.GetDirectoryName(manifest));
                foreach (string owner in owners.Order(StringComparer.Ordinal))
                {
                    for (string parent = Path.GetDirectoryName(owner);
                         parent != null && owner != directory;
                         parent = Path.GetDirectoryName(parent))
                    {
                        if (owners.Contains(parent))
                        {
                            string owningProject = InConflict(owner) || Relative(owner) == conflictRoot
                                ? conflictRoot + "/RimFactoryEvolved.Conflict.csproj" : project;
                            throw new InvalidDataException($"Nested module in {owningProject}: {Path.Combine(owner, "Module.xml")} under {Path.Combine(parent, "Module.xml")}");
                        }
                        if (parent == directory) break;
                    }
                }
            }
            var files = tree.Where(path => (conflict || IsMainSource(path)) &&
                path.EndsWith(".cs", StringComparison.Ordinal) && include(path)).ToArray();
            var accepted = new HashSet<string>(StringComparer.Ordinal);
            foreach (string file in files)
            {
                if (requireOwner)
                {
                    string owner = null;
                    for (string parent = Path.GetDirectoryName(file); parent != null; parent = Path.GetDirectoryName(parent))
                    {
                        if (owners.Contains(parent))
                        {
                            owner = parent;
                            break;
                        }
                        if (parent == directory) break;
                    }
                    if (owner == null) throw new InvalidDataException($"Compile input has no module owner: {file}");
                    // Only Code at the owning module root supplies game code.
                    if (!Path.GetRelativePath(owner, file).Replace('\\', '/').StartsWith("Code/", StringComparison.Ordinal))
                        continue;
                }
                accepted.Add(file);
            }
            if (accepted.Count == 0)
                throw new InvalidDataException($"Empty checkout source root: {relative}");
            expected.UnionWith(accepted);
        }

        if (project == "Build/ProjectRimFactory.csproj")
        {
            foreach (string required in new[] { "Build/Package/Core.xml", "Build/Targets/Compilation.targets" })
            {
                var file = Path.Combine(source, required);
                if (!File.Exists(file)) throw new InvalidDataException($"Missing checkout input: {required}");
                RequireUnlinkedAncestors(file);
            }
            Collect("Core", file => !Path.GetRelativePath(Path.Combine(source, "Core"), file)
                .Replace('\\', '/').StartsWith("Graphics/Art/", StringComparison.Ordinal), false);
            foreach (string directory in new[] { "Modules", "Compatibility/DLC", "Compatibility/Mods", "Compatibility/Shared", "Compatibility/RimFactory" })
                Collect(directory, file => Path.GetRelativePath(Path.Combine(source, directory), file)
                    .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Contains("Code"), true);
        }
        else
        {
            string manifest = Path.GetFullPath(Path.Combine(source, "Compatibility/RimFactory/Conflict/Module.xml"));
            if (!File.Exists(manifest)) throw new InvalidDataException($"Missing checkout input: {manifest}");
            RequireUnlinkedAncestors(manifest);
            Collect("Compatibility/RimFactory/Conflict/Code", _ => true, false, conflict: true);
            string provider = Path.GetFullPath(Path.Combine(source, "Core/Bootstrap/CoreProvider.cs"));
            if (!File.Exists(provider)) throw new InvalidDataException($"Missing checkout input: {provider}");
            RequireUnlinkedAncestors(provider);
            expected.Add(provider);
        }

        var missing = expected.Except(evaluated, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        var unexpected = evaluated.Except(expected, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        if (missing.Length != 0 || unexpected.Length != 0)
            throw new InvalidDataException($"Incomplete or unexpected Compile inventory for {project}. Missing: {string.Join(", ", missing)}. Unexpected: {string.Join(", ", unexpected)}");
    }

    internal static string ResolvePackage(string input, string extraction)
    {
        if (Directory.Exists(input))
        {
            string selectedDirectory = NormalizeDirectory(input);
            RequirePackage(selectedDirectory);
            ValidatePackageTree(selectedDirectory);
            return selectedDirectory;
        }
        if (!File.Exists(input) || !Path.GetExtension(input).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Expected a package directory or ZIP: {input}");
        if (Directory.Exists(extraction) || File.Exists(extraction))
            throw new IOException($"Extraction directory already exists: {extraction}");
        using (var archive = ZipFile.OpenRead(input))
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var directories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in archive.Entries)
            {
                var raw = entry.FullName.Replace('\\', '/');
                bool directory = raw.EndsWith('/');
                var name = directory ? raw[..^1] : raw;
                if (name.Split('/').Any(InvalidZipSegment) || !names.Add(name) ||
                    (entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0 ||
                    ((entry.ExternalAttributes >> 16) & 0xf000) == 0xa000)
                    throw new InvalidDataException($"Invalid or duplicate ZIP entry: {entry.FullName}");
                if (directory && entry.Length != 0)
                    throw new InvalidDataException($"ZIP directory contains data: {entry.FullName}");
                if (!directory && (directories.ContainsKey(name) || !files.Add(name)))
                    throw new InvalidDataException($"ZIP file and directory collision: {name}");
                for (string parent = directory ? name : ParentName(name); parent != null; parent = ParentName(parent))
                {
                    if (files.Contains(parent) || directories.TryGetValue(parent, out string existing) && existing != parent)
                        throw new InvalidDataException($"ZIP directory collision: {parent}");
                    directories.TryAdd(parent, parent);
                }
            }

            Directory.CreateDirectory(extraction);
            foreach (var entry in archive.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                string target = Path.Combine(extraction, name);
                if (name.EndsWith('/')) Directory.CreateDirectory(target);
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    entry.ExtractToFile(target, overwrite: false);
                }
            }
        }
        var children = Directory.GetDirectories(extraction);
        string selected;
        if (File.Exists(Path.Combine(extraction, "LoadFolders.xml")))
            selected = extraction;
        else if (children.Length == 1 && Directory.GetFiles(extraction).Length == 0)
            selected = children[0];
        else
            throw new InvalidDataException("ZIP must contain one identifiable package root.");
        RequirePackage(selected);
        ValidatePackageTree(selected);
        return selected;
    }

    private static string ParentName(string path)
    {
        int slash = path.LastIndexOf('/');
        return slash < 0 ? null : path[..slash];
    }

    private static bool InvalidZipSegment(string part)
    {
        if (part is "" or "." or ".." || part.EndsWith('.') || part.EndsWith(' ') ||
            part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.IndexOfAny([':', '<', '>', '"', '|', '?', '*']) >= 0)
            return true;
        string device = part.Split('.')[0].ToUpperInvariant();
        return device is "CON" or "PRN" or "AUX" or "NUL" ||
            Regex.IsMatch(device, @"^(COM|LPT)[1-9¹²³]$");
    }

    private static bool IsPackageRoot(string path) =>
        File.Exists(Path.Combine(path, "LoadFolders.xml")) &&
        File.Exists(Path.Combine(path, "About", "About.xml")) &&
        Directory.Exists(Path.Combine(path, "Languages")) &&
        Directory.Exists(Path.Combine(path, "Compatibility"));

    private static void RequirePackage(string mod)
    {
        if (!IsPackageRoot(mod))
            throw new InvalidDataException($"Invalid catalog package root: {mod}");
    }

    private static string NormalizeDirectory(string path)
    {
        path = Path.GetFullPath(path);
        while (Path.EndsInDirectorySeparator(path))
        {
            string trimmed = Path.TrimEndingDirectorySeparator(path);
            if (trimmed == path) break;
            path = trimmed;
        }
        return path;
    }

    private static void ValidatePackageTree(string mod)
    {
        mod = NormalizeDirectory(mod);
        RequireUnlinkedAncestors(mod);
        foreach (string file in TreeFiles(mod, _ => false))
        {
            if (Path.GetFileName(file).Equals("LoadFolders.xml", StringComparison.OrdinalIgnoreCase))
            {
                string parent = NormalizeDirectory(Path.GetDirectoryName(file));
                if (parent != mod && IsPackageRoot(parent))
                    throw new InvalidDataException($"Package contains multiple package roots: {parent}");
            }
        }
    }

    internal static int Run(string mod, string folder, string source, IEnumerable<string> installed = null,
        string packageInput = null)
    {
        var audit = new CatalogAudit();
        audit.Scan(mod,source);
        var langs = audit.catalogs.Where(c => c.Scope == "Main").Select(c => c.Language).ToArray();
        var absent = installed?.Except(langs).Order().ToArray();
        string status = audit.Errors.Count > 0 ? "FAIL" : audit.Review.Count > 0 ||
            audit.catalogs.Any(c => c.Missing.Count + c.Extra.Count > 0) ? "REVIEW" : "PASS";
        File.WriteAllText(Path.Combine(folder,"catalogs.json"),JsonSerializer.Serialize(new { Status = status, audit.Errors,
            audit.Review, CoreWithoutCatalog = absent, References = audit.references, ExternalOrUnresolvedTextures = audit.external,
            Catalogs = audit.catalogs, PackageInput = packageInput ?? mod,
            SourceRoot = source, SourceScan = source == null ? "NotScanned" : "CurrentCheckout" },Json));
        var md = new StringBuilder($"# Catalogs — {status}\n\n{audit.Errors.Count} errors, {audit.Review.Count} review notes. " +
            "Gaps are relative to the English keys in the same folder. See [full inventory](catalogs.json).\n\n");
        md.AppendLine($"Package: {packageInput ?? mod}\n");
        md.AppendLine(source == null ? "Source references were not scanned.\n" :
            $"Source references use the evaluated Release projects in {source}. Association with the supplied DLL is unverified.\n");
        if (absent != null) md.AppendLine("Core languages without a main catalog: " + string.Join(", ",absent) + "\n");
        md.AppendLine("| Scope | Language | Keyed | DefInjected | Missing | Extra | Unchanged |\n|---|---|---:|---:|---:|---:|---:|");
        foreach (var c in audit.catalogs)
            md.AppendLine($"| {c.Scope} | {c.Language} | {c.Keyed.Count} | {c.DefInjected.Count} | {c.Missing.Count} | {c.Extra.Count} | {c.SameAsEnglish.Count} |");
        md.AppendLine("\n## Errors\n");
        foreach (var error in audit.Errors) md.AppendLine("- " + error);
        File.WriteAllText(Path.Combine(folder,"catalogs.md"),md.ToString());
        Console.WriteLine($"Catalogs {status}, {audit.catalogs.Count} language folders, {audit.Errors.Count} errors");
        return audit.Errors.Count > 0 ? 1 : 0;
    }

    internal void Scan(string mod, string source)
    {
        string[] scopes = ["Main","Conflict",.. Directory.GetDirectories(Path.Combine(mod,"Compatibility"))
            .Where(d => Directory.Exists(Path.Combine(d,"Languages"))).Select(d => "Compatibility/" + Path.GetFileName(d)).Order()];
        var allCode = new StringBuilder();
        if (source != null)
            foreach (var file in CompileSources(source, verifyCheckout: true))
                allCode.AppendLine(File.ReadAllText(file));
        var literals = Regex.Matches(allCode.ToString(),"\"([A-Za-z0-9_.]+)\"").Select(m => m.Groups[1].Value).ToHashSet();
        var direct = Regex.Matches(allCode.ToString(),"\"([A-Za-z0-9_.]+)\"\\s*\\.\\s*Translate\\s*\\(")
            .Select(m => m.Groups[1].Value).ToHashSet();
        foreach (var scope in scopes)
        {
            var dir = Path.Combine(mod,scope == "Main" ? "" : scope,"Languages");
            if (!Directory.Exists(dir)) { Errors.Add("Missing " + scope + "/Languages"); continue; }
            var rows = Directory.GetDirectories(dir).Order().Select(path => Read(scope,path)).ToList();
            catalogs.AddRange(rows);
            var english = rows.SingleOrDefault(c => c.Language == "English");
            if (english == null)
            {
                if (!scope.StartsWith("Compatibility/") || rows.Any(c => c.Keyed.Count > 0))
                    Errors.Add("Missing English: " + scope);
                continue;
            }
            foreach (var key in english.Keyed.Keys)
            {
                bool constructed = literals.Any(prefix => prefix.EndsWith('_') && key.StartsWith(prefix,StringComparison.Ordinal)
                    && literals.Contains(key[prefix.Length..]));
                references[scope + "/" + key] = source == null ? "NotScanned" : direct.Contains(key) ? "Direct" :
                    literals.Contains(key) ? "Literal" : constructed ? "Constructed" : "Unresolved";
            }
            foreach (var row in rows.Where(c => c != english))
            {
                row.Missing.AddRange(english.Keyed.Keys.Except(row.Keyed.Keys).Order());
                row.Extra.AddRange(row.Keyed.Keys.Except(english.Keyed.Keys).Order());
                foreach (var key in row.Keyed.Keys.Intersect(english.Keyed.Keys))
                {
                    string from = english.Keyed[key], to = row.Keyed[key];
                    if (from == to) row.SameAsEnglish.Add(key);
                    if (Parameters(from) != Parameters(to))
                        Errors.Add($"{scope}/{row.Language}/{key} arguments: [{Parameters(from)}] vs [{Parameters(to)}]");
                    if (Rich.Matches(from).Count != Rich.Matches(to).Count) Review.Add($"{scope}/{row.Language}/{key} markup changed");
                }
            }
        }
        foreach (var key in direct.Where(k => k.StartsWith("RFE_") || k.StartsWith("PRF")))
            if (!catalogs.Any(c => c.Language == "English" && c.Keyed.ContainsKey(key))) Review.Add("Unresolved game or mod key: " + key);
        Paths(mod, scopes);
    }

    private Entry Read(string scope, string path)
    {
        var row = new Entry(scope,Path.GetFileName(path));
        var aliases = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        var locations = new Dictionary<(bool Keyed, string Key), string>();
        foreach (var file in Directory.EnumerateFiles(path,"*.xml",SearchOption.AllDirectories).Order())
        {
            string relative = Path.GetRelativePath(path,file).Replace('\\','/');
            var parts = relative.Split('/');
            var label = $"{scope}/{row.Language}/{relative}";
            if (relative == "LanguageInfo.xml")
            {
                if (Load(file,label)?.Root?.Name != "LanguageInfo") Errors.Add(label + " wrong metadata root");
                continue;
            }
            bool keyed = parts[0] == "Keyed";
            if (!keyed && (parts[0] != "DefInjected" || parts.Length < 3))
                Review.Add(label + " unexpected catalog path or case");
            var doc = Load(file,label);
            if (doc == null) continue;
            if (doc.Root.Name.NamespaceName.Length != 0)
            {
                Errors.Add($"{label}:{((IXmlLineInfo)doc.Root).LineNumber} unsupported namespace {doc.Root.Name.NamespaceName} on catalog root {doc.Root.Name.LocalName}");
                continue;
            }
            bool standardRoot = doc.Root.Name == "LanguageData";
            if (!standardRoot) Review.Add(label + " non-standard XML root " + doc.Root.Name);
            foreach (var entry in doc.Root.Elements())
            {
                if (entry.Name.NamespaceName.Length != 0)
                {
                    if (standardRoot)
                        Errors.Add($"{label}:{((IXmlLineInfo)entry).LineNumber} unsupported namespace {entry.Name.NamespaceName} on localization key {entry.Name.LocalName}");
                    continue;
                }
                string type = parts.Length < 3 ? "" : RimFactory.Build.DefInjectedType.Canonical(parts[1]);
                string key = (keyed ? "" : type + "/") + entry.Name.LocalName;
                string value = entry.Value;
                string at = $"{label}:{((IXmlLineInfo)entry).LineNumber} {key}";
                if (!(keyed ? row.Keyed : row.DefInjected).TryAdd(key,value))
                    Errors.Add(at + " duplicate of " + locations[(keyed, key)]);
                else
                    locations.Add((keyed, key), at);
                if (!aliases.TryAdd(key,key) && aliases[key] != key) Review.Add(at + " case alias of " + aliases[key]);
                if (string.IsNullOrWhiteSpace(value) || value.Trim() is "TODO" or "TBD" or "TODO_TRANSLATE")
                    Review.Add(at + " empty or placeholder");
                if (!Balanced(value) || value.Contains('\uFFFD')) Errors.Add(at + " malformed formatting or replacement character");
                if (value != value.Trim()) Review.Add(at + " outer whitespace");
            }
        }
        return row;
    }

    private XDocument Load(string file,string label)
    {
        try { return XDocument.Load(file,LoadOptions.SetLineInfo); }
        catch (XmlException e) { Errors.Add(label + ": " + e.Message); return null; }
    }

    private void Paths(string mod, string[] scopes)
    {
        var paths = new HashSet<string>();
        foreach (var scope in scopes)
        {
            string dir = Path.Combine(mod,scope == "Main" ? "" : scope,"Textures");
            if (!Directory.Exists(dir)) continue;
            foreach (string file in Directory.EnumerateFiles(dir,"*",SearchOption.AllDirectories))
            {
                string name = Path.ChangeExtension(Path.GetRelativePath(dir,file),null).Replace('\\','/');
                paths.Add(name);
                paths.Add(Regex.Replace(name,"_(north|east|west|south|[0-9]+)$",""));
                if (name.Contains('/')) paths.Add(name[..name.LastIndexOf('/')]);
            }
        }
        var insensitive = paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string scope in scopes)
        foreach (string type in new[] { "Defs", "Patches" })
        {
            string dir = Path.Combine(mod,scope == "Main" ? "" : scope,type);
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.EnumerateFiles(dir,"*.xml",SearchOption.AllDirectories))
            {
                string label = Path.GetRelativePath(mod,file);
                var doc = Load(file,label);
                if (doc == null) continue;
                foreach (var node in doc.Descendants().Where(n => n.Name.LocalName is "uiIconPath" or "texPath"))
                {
                    string path = node.Value.Trim();
                    if (path.Length == 0 || paths.Contains(path)) continue;
                    if (insensitive.Contains(path)) Errors.Add($"{label} texture path case: {path}");
                    else external.Add($"{label} {node.Name} {path}");
                }
            }
        }
    }

    internal static void Compare(string folder, string profile, string language, UiResult live)
    {
        using var input = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder,"catalogs.json")));
        var row = input.RootElement.GetProperty("Catalogs").EnumerateArray()
            .Single(x => x.GetProperty("Scope").GetString() == "Main" && x.GetProperty("Language").GetString() == language);
        var keys = row.GetProperty("Keyed").EnumerateObject().Select(p => p.Name).Except(live.Keys).ToList();
        var defs = live.Definitions.ToHashSet();
        var names = row.GetProperty("DefInjected").EnumerateObject().Select(p => p.Name).ToList();
        var active = names.Where(n => defs.Contains(n.Split('.')[0])).ToList();
        var absent = active.Except(live.Injected).ToList();
        File.WriteAllText(Path.Combine(profile,"translation.json"),JsonSerializer.Serialize(new { Language = language,
            KeyedNotLoaded = keys, ActiveFields = active.Count, ConfirmedInjections = active.Count - absent.Count,
            UnconfirmedPaths = absent, OtherOrInactiveDefs = names.Except(active),
            LoaderMessagesAllMods = live.TranslationErrors },Json));
        if (keys.Count > 0 || absent.Count > 0)
            live.Warnings.Add($"Check translation.json: {keys.Count} keys and {absent.Count} injection paths not confirmed.");
    }
}
