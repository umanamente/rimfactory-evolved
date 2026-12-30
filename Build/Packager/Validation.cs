using System.Xml;
using System.Xml.Linq;

sealed partial class ProjectLayout
{
    private readonly HashSet<string> compositionSources = new(StringComparer.Ordinal);
    private readonly HashSet<string> destinationFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> destinationDirectories = new(StringComparer.OrdinalIgnoreCase);

    private static void Container(XElement element)
    {
        if (element.Nodes().OfType<XText>().Any(text => !string.IsNullOrWhiteSpace(text.Value)))
            throw new InvalidDataException($"Unexpected text in {element.Name} at line {((IXmlLineInfo)element).LineNumber}.");
    }

    private static void Leaf(XElement element)
    {
        Container(element);
        if (element.HasElements)
            throw new InvalidDataException($"Unexpected child in {element.Name} at line {((IXmlLineInfo)element).LineNumber}.");
    }

    // Strip the game's optional load-folder prefix before determining the asset kind.
    private static string[] RuntimeParts(string path)
    {
        var parts = SafePath(path).Split('/');
        if (parts[0] == "Compatibility" && parts.Length > 2) return parts[2..];
        if (parts[0] == "Conflict" || System.Text.RegularExpressions.Regex.IsMatch(parts[0], @"^\d+\.\d+$"))
            return parts[1..];
        return parts;
    }

    private static string RuntimeCategory(string path)
    {
        var parts = RuntimeParts(path);
        if (parts.Length < 2 || parts[0] is not ("Defs" or "Patches" or "Settings" or "Textures" or "Shaders" or "Languages" or "Fonts"))
            throw new InvalidDataException($"Invalid runtime asset path: {path}");
        return parts[0];
    }

    private static void ValidateAssetExtension(string path, string category)
    {
        string extension = Path.GetExtension(path);
        bool valid = category switch
        {
            "Defs" or "Patches" or "Languages" => extension == ".xml",
            "Settings" => extension is ".xml" or ".txt",
            "Textures" => extension == ".png",
            "Shaders" => extension == ".glsl",
            "Fonts" => extension == ".rfefont",
            _ => false
        };
        if (!valid) throw new InvalidDataException($"Invalid extension for {category}: {path}");
    }

    private void CheckDestination(string path)
    {
        if (destinationDirectories.TryGetValue(path, out var directory))
            throw new InvalidDataException($"File and directory collision: {directory} and {path}");
        for (int slash = path.LastIndexOf('/'); slash >= 0; slash = path.LastIndexOf('/', slash - 1))
        {
            var parent = path[..slash];
            if (destinationFiles.Contains(parent))
                throw new InvalidDataException($"File and directory collision: {parent} and {path}");
            if (destinationDirectories.TryGetValue(parent, out var existing) && existing != parent)
                throw new InvalidDataException($"Directory case collision: {existing} and {parent}");
            destinationDirectories.TryAdd(parent, parent);
        }
        destinationFiles.Add(path);
    }

    private void ReadCompositions()
    {
        var path = At("Build/Package/Compositions.xml");
        if (!File.Exists(path)) return;
        var table = Read(path).Root!;
        if (table.Name != "Compositions") throw new InvalidDataException($"{path}: expected Compositions.");
        Attributes(table);
        Container(table);
        foreach (var part in table.Elements())
        {
            if (part.Name != "Part") throw new InvalidDataException($"{path}: unknown element {part.Name}");
            Attributes(part, "Package", "Source", "Order", "Start", "Count");
            Leaf(part);
            var target = SafePath(Required(part, "Package"));
            if (RuntimeCategory(target) != "Defs" || RuntimeScope(target) == "Conflict" ||
                !target.EndsWith(".xml", StringComparison.Ordinal))
                throw new InvalidDataException($"{path}: invalid composition destination {target}");
            foreach (var number in new[] { "Order", "Start", "Count" })
                if (!int.TryParse(Required(part, number), out int value) || value <= 0)
                    throw new InvalidDataException($"{path}: invalid {number} at line {((IXmlLineInfo)part).LineNumber}");
            compositions.Add(part);
            compositionInputs.Add(At(SafePath(Required(part, "Source"))));
        }
    }

    private void Compose()
    {
        var sources = compositions.GroupBy(p => Required(p, "Source"), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => Read(At(group.Key),
                string.Join("; ", group.Select(part => $"Part line {((IXmlLineInfo)part).LineNumber} -> {Required(part, "Package")}"))),
                StringComparer.Ordinal);
        var used = sources.ToDictionary(p => p.Key, p => new bool[p.Value.Root!.Elements().Count()]);
        foreach (var group in compositions.GroupBy(p => Required(p, "Package"), StringComparer.OrdinalIgnoreCase))
        {
            var parts = group.OrderBy(p => (int)p.Attribute("Order")!).ToArray();
            if (parts.Any(part => Required(part, "Package") != group.Key))
                throw new InvalidDataException($"Composition destination differs only by case: {group.Key}");
            var firstPath = Required(parts[0], "Source");
            var first = sources[firstPath];
            var result = new XElement("Defs", first.Root!.Attributes());
            var document = new XDocument();
            var headers = new List<XNode>();
            var tails = new List<XNode>();
            var previousEnd = new Dictionary<string, int>(StringComparer.Ordinal);
            int order = 0;
            foreach (var part in parts)
            {
                if ((int)part.Attribute("Order")! != ++order) throw new InvalidDataException($"Bad composition order {group.Key}");
                var path = Required(part, "Source");
                var source = sources[path];
                if (source.Root!.Name != "Defs" ||
                    !source.Root.Attributes().Select(a => (a.Name, a.Value)).SequenceEqual(
                        first.Root.Attributes().Select(a => (a.Name, a.Value))))
                    throw new InvalidDataException($"Incompatible composition roots: {firstPath} and {path}");
                if (source.Declaration?.Standalone != first.Declaration?.Standalone ||
                    (source.Declaration?.Version ?? "1.0") != (first.Declaration?.Version ?? "1.0") ||
                    !string.Equals(source.Declaration?.Encoding ?? "utf-8", first.Declaration?.Encoding ?? "utf-8",
                        StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Incompatible XML declarations: {firstPath} and {path}");
                var start = (int)part.Attribute("Start")! - 1;
                var count = (int)part.Attribute("Count")!;
                var elements = source.Root.Elements().Count();
                if (start < previousEnd.GetValueOrDefault(path) || start > elements ||
                    count > elements - start || used[path].AsSpan(start, count).Contains(true))
                    throw new InvalidDataException($"Overlapping or missing composition nodes: {path}");
                used[path].AsSpan(start, count).Fill(true);
                previousEnd[path] = start + count;
                if (start == 0)
                    headers.AddRange(Framing(source.Nodes().TakeWhile(n => n != source.Root)));
                int element = 0;
                var pending = new List<XNode>();
                foreach (var node in source.Root.Nodes())
                {
                    pending.Add(node);
                    if (node is not XElement) continue;
                    if (element >= start && element - start < count) result.Add(pending);
                    pending.Clear();
                    element++;
                }
                if (start + count == elements)
                {
                    result.Add(pending);
                    tails.AddRange(Framing(source.Nodes().SkipWhile(n => n != source.Root).Skip(1)));
                }
            }
            if (first.Declaration is { } declaration &&
                (declaration.Standalone != null || declaration.Version != "1.0" ||
                    !string.Equals(declaration.Encoding ?? "utf-8", "utf-8", StringComparison.OrdinalIgnoreCase)))
                document.Declaration = new XDeclaration(declaration);
            document.Add(headers);
            document.Add(result);
            document.Add(tails);
            CheckDestination(group.Key);
            if (documents.Keys.Any(path => path.Equals(group.Key, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException($"Duplicate composition destination {group.Key}");
            documents.Add(group.Key, document);
        }
        foreach (var source in sources)
            if (used[source.Key].Contains(false))
                throw new InvalidDataException($"Unassigned composition elements {source.Key}");
    }

    private static IEnumerable<XNode> Framing(IEnumerable<XNode> nodes)
    {
        var framing = nodes.ToArray();
        // Preserve whitespace around actual prolog and epilog content. A bare
        // declaration uses the package writer's normal XML formatting.
        return framing.Any(node => node is not XText text || !string.IsNullOrWhiteSpace(text.Value)) ? framing : [];
    }

    internal sealed class LoadConditionKey(string folder, HashSet<string> any, HashSet<string> all, HashSet<string> excluded)
        : IEquatable<LoadConditionKey>
    {
        private string Folder { get; } = folder;
        private HashSet<string> Any { get; } = any;
        private HashSet<string> All { get; } = all;
        private HashSet<string> Excluded { get; } = excluded;

        public bool Equals(LoadConditionKey? other) =>
            other != null && Folder == other.Folder && Any.SetEquals(other.Any) &&
            All.SetEquals(other.All) && Excluded.SetEquals(other.Excluded);

        public override bool Equals(object? obj) => obj is LoadConditionKey other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(Folder, StringComparer.Ordinal);
            foreach (var set in new[] { Any, All, Excluded })
            {
                hash.Add(set.Count);
                foreach (string id in set.Order(StringComparer.OrdinalIgnoreCase))
                    hash.Add(id, StringComparer.OrdinalIgnoreCase);
            }
            return hash.ToHashCode();
        }
    }

    internal static LoadConditionKey LoadKey(XElement row, string version)
    {
        string context = $"{version}: {row.Value} {row.Annotation<string>()}";
        HashSet<string> Ids(string name)
        {
            if (row.Attribute(name) is not { } attr) return new(StringComparer.OrdinalIgnoreCase);
            var ids = attr.Value.Split(',').Select(id => id.Trim()).ToArray();
            if (ids.Any(string.IsNullOrWhiteSpace))
                throw new InvalidDataException($"{context}: Empty {name} condition.");
            return ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var any = Ids("IfModActive");
        var all = Ids("IfModActiveAll");
        var excluded = Ids("IfModNotActive");
        bool requiresAny = any.Count != 0;
        any.ExceptWith(excluded);
        if (all.Overlaps(excluded) || requiresAny && any.Count == 0)
            throw new InvalidDataException($"{context}: Unsatisfiable LoadFolders conditions: {row}");
        if (any.Overlaps(all)) any.Clear();
        else if (any.Count == 1)
        {
            all.UnionWith(any);
            any.Clear();
        }

        if (row.Value != "/") SafePath(row.Value);
        if (row.HasElements) throw new InvalidDataException("Unexpected child of LoadFolders li.");
        return new LoadConditionKey(row.Value.ToLowerInvariant(), any, all, excluded);
    }

    private static void ValidateLoadRules(XDocument template, IEnumerable<XElement> current)
    {
        Attributes(template.Root!);
        Container(template.Root!);
        var versions = new HashSet<XName>();
        foreach (var version in template.Root!.Elements())
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(version.Name.ToString(), @"^v\d+\.\d+$") ||
                !versions.Add(version.Name))
                throw new InvalidDataException($"Invalid or duplicate LoadFolders version {version.Name}");
            // The game refuses to upload a mod whose load folders name a version that About.xml does not support.
            if (version.Name != "v1.7")
                throw new InvalidDataException($"Unsupported LoadFolders version {version.Name}");
            Attributes(version);
            Container(version);
            if (version.Elements().Any(row => row.Name != "li"))
                throw new InvalidDataException($"Unexpected LoadFolders element in {version.Name}");
            var keys = new HashSet<LoadConditionKey>();
            foreach (var row in current)
            {
                Attributes(row, "IfModActive", "IfModActiveAll", "IfModNotActive");
                if (!keys.Add(LoadKey(row, version.Name.LocalName)))
                    throw new InvalidDataException($"Duplicate LoadFolders rule in {version.Name}: {row.Value} {row.Annotation<string>()}");
            }
        }
    }

    private static string RuntimeScope(string path)
    {
        var parts = SafePath(path).Split('/');
        if (parts[0] == "Compatibility" && parts.Length > 2)
            return string.Join('/', parts[..2]);
        if (parts[0] == "Conflict" || System.Text.RegularExpressions.Regex.IsMatch(parts[0], @"^\d+\.\d+$"))
            return parts[0];
        return "/";
    }

    private void ValidateRuntimeXml(XDocument loadFolders)
    {
        var destinations = outputs.Keys.Concat(documents.Keys).ToArray();
        var currentScopes = loadFolders.Root!.Element("v1.7")!.Elements("li").Select(row => row.Value).ToHashSet(StringComparer.Ordinal);
        var actualScopes = destinations.Select(RuntimeScope).ToHashSet(StringComparer.Ordinal);
        foreach (var scope in currentScopes)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(scope, @"^\d+\.\d+$") && scope != "1.7")
                throw new InvalidDataException($"Invalid current version LoadFolders directory: {scope} (v1.7)");
            if (!actualScopes.Contains(scope))
                throw new InvalidDataException($"Missing or empty LoadFolders directory: {scope} (v1.7)");
        }
        foreach (var destination in destinations)
        {
            string scope = RuntimeScope(destination);
            if (!currentScopes.Contains(scope))
                throw new InvalidDataException($"Runtime asset has no LoadFolders rule in v1.7: {destination} ({scope})");
        }
        var translations = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in outputs.Where(entry => entry.Key.EndsWith(".xml", StringComparison.Ordinal)))
        {
            var owner = modules.Values.FirstOrDefault(module => entry.Value.StartsWith(
                module.Directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            string context = $"destination {entry.Key}, owner {owner?.Id ?? "Build"}";
            ValidateXml(entry.Key, entry.Value, Read(entry.Value, context), currentScopes, translations);
        }
        foreach (var entry in documents)
            ValidateXml(entry.Key, entry.Key, entry.Value, currentScopes, translations);
    }

    private static void ValidateXml(string target, string source, XDocument xml, HashSet<string> scopes,
        Dictionary<string, string> translations)
    {
        var parts = RuntimeParts(target);
        string expected = target switch
        {
            "About/About.xml" => "ModMetaData",
            "About/Manifest.xml" => "Manifest",
            "About/TellTheModder.xml" => "TellTheModder",
            "LoadFolders.xml" => "loadFolders",
            _ => parts[0] switch
            {
                "Defs" => "Defs", "Patches" => "Patch",
                "Languages" => parts.Length == 3 && parts[2] == "LanguageInfo.xml" ? "LanguageInfo" : "LanguageData",
                "Settings" => xml.Root?.Name == "Sculptures" ? "Sculptures" : "SettingRows",
                _ => throw new InvalidDataException($"Unexpected XML destination {target} from {source}")
            }
        };
        if (xml.Root?.Name != expected)
            throw new InvalidDataException($"{source}: expected {expected} at {target}, got {xml.Root?.Name}");
        if (parts[0] != "Languages") return;
        string scope = target.StartsWith("Compatibility/", StringComparison.Ordinal) ? string.Join('/', target.Split('/')[..2]) :
            target.StartsWith("Conflict/", StringComparison.Ordinal) ? "Conflict" : "/";
        if (!scopes.Contains(scope)) throw new InvalidDataException($"{source}: localization scope is not loaded: {scope}");
        if (expected == "LanguageInfo") return;
        if (!(parts.Length == 4 && parts[2] == "Keyed" || parts.Length == 5 && parts[2] == "DefInjected"))
            throw new InvalidDataException($"{source}: invalid localization destination {target}");
        if (parts[2] == "DefInjected") parts[3] = RimFactory.Build.DefInjectedType.Canonical(parts[3]);
        var category = string.Join('/', parts[..^1]);
        foreach (var key in xml.Root!.Elements())
        {
            string location = source + ":" + ((IXmlLineInfo)key).LineNumber;
            if (key.Name.NamespaceName.Length != 0)
                throw new InvalidDataException($"{location}: Unsupported namespace {key.Name.NamespaceName} on localization key {key.Name.LocalName} at {target}");
            string id = scope + "/" + category + "/" + key.Name.LocalName;
            if (!translations.TryAdd(id, location))
                throw new InvalidDataException($"Duplicate localization key {id}: {translations[id]} and {location}");
        }
    }
}
