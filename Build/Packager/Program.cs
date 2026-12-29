using System.Security.Cryptography;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

try
{
    if (args.Length < 2)
        throw new ArgumentException("Usage: Packager validate ROOT [compile-list] | package ROOT MAIN_DLL CONFLICT_DLL");
    var project = new ProjectLayout(Path.GetFullPath(args[1]));
    project.Discover();
    switch (args[0])
    {
        case "validate":
            if (args.Length == 3) project.ValidateCompilation(args[2]);
            break;
        case "resources":
            if (args.Length != 3) throw new ArgumentException("Expected resource list path.");
            project.WriteResources(args[2]);
            break;
        case "package":
            if (args.Length != 4) throw new ArgumentException("Expected both assembly paths.");
            project.VerifyAssemblies(args[2], args[3]);
            project.Package(args[2], args[3], Environment.GetEnvironmentVariable("ReportServer"));
            break;
        default:
            throw new ArgumentException($"Unknown command: {args[0]}");
    }
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"RimFactory packaging: {error.Message}");
    return 1;
}

sealed partial class ProjectLayout(string root)
{
    private const string Conflict = "Compat.RimFactory.Conflict";
    private readonly Dictionary<string, Module> modules = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> outputs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, XDocument> documents = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> code = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> embeds = new(StringComparer.Ordinal);
    private readonly HashSet<string> discoveredEmbeds = new(StringComparer.Ordinal);
    private readonly List<XElement> loadRules = [];
    private static readonly string[] ignored = ["bin", "obj", ".git", ".local", "artifacts", "__pycache__"];

    private string At(string path)
    {
        // Check the ancestors too: a discovery root may sit below a linked directory.
        string result = root;
        foreach (var part in path.Split('/'))
        {
            result = Path.Combine(result, part);
            if ((File.Exists(result) || Directory.Exists(result)) &&
                (File.GetAttributes(result) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException($"Linked path is not supported: {result}");
        }
        return result;
    }
    private static string Relative(string parent, string file) => Path.GetRelativePath(parent, file).Replace('\\', '/');
    private sealed record LoadOrdinal(int Value);

    private static int ParseOrdinal(string? text, string version, string folder, string origin)
    {
        if (!int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture,
                out int ordinal) || ordinal <= 0)
            throw new InvalidDataException($"Invalid LoadFolders Ordinal '{text ?? "missing"}' in {version}: {folder} ({origin})");
        return ordinal;
    }

    private static XDocument Read(string path, string? context = null)
    {
        try
        {
            using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return XDocument.Load(reader, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
        }
        catch (XmlException error)
        {
            string location = context == null ? path : $"{path} ({context})";
            throw new InvalidDataException($"{location}: {error.Message}", error);
        }
    }
    private static string Required(XElement node, string attribute) =>
        (string?)node.Attribute(attribute) is { } value && !string.IsNullOrWhiteSpace(value) ? value :
            throw new InvalidDataException($"Missing {attribute} at line {((IXmlLineInfo)node).LineNumber}.");

    private static void Attributes(XElement node, params string[] allowed)
    {
        foreach (var attribute in node.Attributes())
            if (!allowed.Contains(attribute.Name.ToString()))
                throw new InvalidDataException($"Unknown {node.Name} attribute {attribute.Name} at line {((IXmlLineInfo)node).LineNumber}.");
    }

    private static string SafePath(string path, bool directory = false)
    {
        var value = directory && path.EndsWith('/') ? path[..^1] : path;
        if (value.Length == 0 || value.Contains('\\') || value.Contains(':') ||
            value.Split('/').Any(part => part.Length == 0 || part is "." or ".." ||
                part.EndsWith('.') || part.EndsWith(' ') || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
            throw new InvalidDataException($"Invalid relative path: {path}");
        return value;
    }

    private static IEnumerable<string> Files(string directory)
    {
        if (!Directory.Exists(directory)) yield break;
        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException($"Linked path is not supported: {directory}");
        foreach (var path in Directory.EnumerateFileSystemEntries(directory).Order(StringComparer.Ordinal))
        {
            if (ignored.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)) continue;
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException($"Linked path is not supported: {path}");
            if ((attributes & FileAttributes.Directory) != 0)
            {
                foreach (var child in Files(path)) yield return child;
            }
            else yield return path;
        }
    }

    public void Discover()
    {
        ReadCompositions();
        foreach (var path in new[] { "Modules", "Compatibility/DLC", "Compatibility/Mods", "Compatibility/RimFactory", "Compatibility/Shared" })
        {
            var files = Files(At(path)).ToArray();
            foreach (var manifest in files.Where(file => Path.GetFileName(file) == "Module.xml"))
            {
                var directory = Path.GetDirectoryName(manifest)!;
                var relative = Relative(root, directory);
                var id = relative.StartsWith("Modules/") ? relative[8..].Replace('/', '.') :
                    "Compat." + relative["Compatibility/".Length..].Replace('/', '.');
                Register(manifest, directory, id);
            }
            foreach (var file in files.Where(file => !file.EndsWith("/Module.xml") && Path.GetFileName(file) != "Module.xml"))
            {
                if (!modules.Values.Any(m => Relative(m.Directory, file) is var rel && !rel.StartsWith("../") && !Path.IsPathRooted(rel)))
                    throw new InvalidDataException($"File has no module owner: {file}");
            }
        }
        if (File.Exists(At("Build/Package/Core.xml")))
            Register(At("Build/Package/Core.xml"), At("Core"), "Core");
        var visited = new HashSet<string>();
        var active = new List<string>();
        void Visit(Module module)
        {
            if (active.Contains(module.Id))
                throw new InvalidDataException($"Dependency cycle: {string.Join(" -> ", active.Append(module.Id))}");
            if (!visited.Add(module.Id)) return;
            active.Add(module.Id);
            foreach (string dependency in module.Dependencies)
            {
                if (!modules.TryGetValue(dependency, out var required) || required.Id != dependency)
                    throw new InvalidDataException($"{module.Id}: missing dependency {dependency}");
                Visit(required);
            }
            active.RemoveAt(active.Count - 1);
        }
        foreach (var module in modules.Values.OrderBy(m => m.Id, StringComparer.Ordinal)) Visit(module);
        foreach (var module in modules.Values) Scan(module);
        foreach (var path in embeds.Keys)
            if (!discoveredEmbeds.Contains(path))
                throw new InvalidDataException($"Missing owned embedded model or incorrect casing: {path}");
        foreach (var part in compositions)
        {
            string source = Required(part, "Source");
            if (!compositionSources.Contains(At(source)))
                throw new InvalidDataException($"Compositions.xml line {((IXmlLineInfo)part).LineNumber}: Composition source is missing, has incorrect casing or is not an owned Defs document: {source}");
        }
    }

    private void Register(string manifest, string directory, string expectedId)
    {
        try
        {
            var element = Read(manifest).Root!;
            Attributes(element, "Schema", "Id");
            Container(element);
            if (expectedId.Split('.').Any(string.IsNullOrWhiteSpace) ||
                (expectedId != "Core" && Relative(root, directory).Split('/').Any(segment => segment.Contains('.'))))
                throw new InvalidDataException($"Invalid module ID or directory: {expectedId}");
            if (element.Name != "Module" || Required(element, "Schema") != "1" || Required(element, "Id") != expectedId)
                throw new InvalidDataException($"Expected Module Schema=1 Id={expectedId}");
            if (modules.Values.Any(m => directory.StartsWith(m.Directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || m.Directory.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException($"Nested module {expectedId}");
            var module = new Module(expectedId, directory, element);
            if (!modules.TryAdd(expectedId, module)) throw new InvalidDataException($"Duplicate module {expectedId}");
            foreach (var child in element.Elements())
            {
                Leaf(child);
                switch (child.Name.ToString())
                {
                    case "Requires":
                        Attributes(child, "Module");
                        var dependency = Required(child, "Module");
                        if (module.Dependencies.Contains(dependency, StringComparer.OrdinalIgnoreCase))
                            throw new InvalidDataException($"Duplicate dependency {dependency}");
                        module.Dependencies.Add(dependency);
                        break;
                    case "Map":
                        Attributes(child, "From", "To");
                        string from = Required(child, "From"), to = Required(child, "To");
                        if (from.EndsWith('/') != to.EndsWith('/')) throw new InvalidDataException($"Map directory mismatch: {from} -> {to}");
                        SafePath(from, from.EndsWith('/')); SafePath(to, to.EndsWith('/'));
                        // One file may serve several destinations, for example where a retexture pack can paint each of them.
                        module.Maps.Add((from, to));
                        break;
                    case "Embed":
                        Attributes(child, "From", "LogicalName");
                        var resource = SafePath(Required(child, "From"));
                        var logicalName = Required(child, "LogicalName");
                        if (!logicalName.EndsWith(".mesh", StringComparison.Ordinal) || logicalName.Contains('|'))
                            throw new InvalidDataException($"Invalid model logical name: {logicalName}");
                        var path = Path.GetFullPath(Path.Combine(directory, resource));
                        if (!resource.StartsWith("Graphics/Models/") || !resource.EndsWith(".mesh"))
                            throw new InvalidDataException($"Embedded model must be a mesh under Graphics/Models: {resource}");
                        if (embeds.Values.Contains(logicalName, StringComparer.Ordinal) ||
                            embeds.Keys.Contains(path, StringComparer.OrdinalIgnoreCase) || !embeds.TryAdd(path, logicalName))
                            throw new InvalidDataException($"Missing or duplicate embedded resource {path}");
                        break;
                    case "Load":
                        Attributes(child, "Version", "Ordinal", "Folder", "IfModActive", "IfModActiveAll", "IfModNotActive");
                        string loadVersion = Required(child, "Version");
                        string folder = Required(child, "Folder");
                        if (loadVersion != "v1.7")
                            throw new InvalidDataException($"Invalid Load version for {expectedId}: {loadVersion}");
                        SafePath(folder);
                        string origin = $"{manifest}, owner {expectedId}, line {((IXmlLineInfo)child).LineNumber}";
                        int ordinal = ParseOrdinal((string?)child.Attribute("Ordinal"), loadVersion, folder, origin);
                        child.AddAnnotation(origin);
                        child.AddAnnotation(new LoadOrdinal(ordinal));
                        loadRules.Add(child);
                        break;
                    default: throw new InvalidDataException($"Unknown element {child.Name}");
                }
            }
        }
        catch (Exception error) { throw new InvalidDataException($"{manifest}: {error.Message}", error); }
    }

    private void Scan(Module module)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Files(module.Directory))
        {
            var rel = Relative(module.Directory, file);
            if (rel == "Module.xml" || rel.EndsWith(".csproj") || rel.EndsWith(".md") ||
                rel.StartsWith("Tests/") || rel.StartsWith("Graphics/Art/")) continue;
            if (rel.EndsWith(".cs") && (module.Id == "Core" || rel.StartsWith("Code/")))
            {
                if (module.Id != Conflict) code.Add(file);
                continue;
            }
            if (embeds.ContainsKey(file))
            {
                discoveredEmbeds.Add(file);
                continue;
            }
            if (embeds.Keys.Contains(file, StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException($"{module.Id}: incorrect casing of embedded model path {file}");
            if (rel.EndsWith(".txt") && !rel.Contains("Data/") && (module.Id == "Core" || rel.StartsWith("Code/"))) continue;
            var target = DefaultDestination(module.Id, rel);
            if (target == null) throw new InvalidDataException($"{module.Id}: no rule for {rel}");
            string category = RuntimeCategory(target);
            ValidateAssetExtension(rel, category);
            bool composed = compositionInputs.Contains(file);
            if (RuntimeScope(target) == "Conflict" && module.Id != Conflict ||
                module.Id == Conflict && (RuntimeScope(target) != "Conflict" || category != "Languages"))
                throw new InvalidDataException($"{module.Id}: invalid Conflict asset {rel} -> {target}");
            var mappings = module.Maps.Where(m => m.From.EndsWith('/') ? rel.StartsWith(m.From, StringComparison.Ordinal) : rel == m.From)
                .GroupBy(m => m.From).MaxBy(m => m.Key.Length);
            if (mappings != null && composed && !mappings.Key.EndsWith('/'))
                throw new InvalidDataException($"{module.Id}: Map and composition both specify {rel}");
            List<string> targets = [target];
            if (mappings != null && !composed)
            {
                targets = mappings.Select(m => m.To + rel[m.From.Length..]).ToList();
                foreach (var mapped in targets)
                    if (RuntimeCategory(mapped) != category || Path.GetExtension(mapped) != Path.GetExtension(rel) ||
                        (RuntimeScope(mapped) == "Conflict") != (module.Id == Conflict) ||
                        category == "Languages" && mapped[..mapped.LastIndexOf('/')] != target[..target.LastIndexOf('/')])
                        throw new InvalidDataException($"{module.Id}: invalid runtime mapping {rel} -> {mapped}");
                used.Add(mappings.Key);
            }
            foreach (var destination in targets) ValidateAssetExtension(destination, category);
            // Parts of mixed documents are produced by the composition table.
            if (composed)
            {
                if (category != "Defs" || !compositionSources.Add(file))
                    throw new InvalidDataException($"Invalid or duplicate composition source: {file}");
            }
            else foreach (var destination in targets) Add(destination, file);
        }
        foreach (var mapping in module.Maps.Select(m => m.From))
            if (!used.Contains(mapping)) throw new InvalidDataException($"{module.Id}: unused map {mapping}");
    }

    private static string? DefaultDestination(string id, string path)
    {
        if (id == "Core" && path.StartsWith("Settings/Data/Settings/")) return path[14..];
        if (path.StartsWith("Data/Defs/") || path.StartsWith("Data/Patches/") || path.StartsWith("Data/Settings/"))
            return path[5..];
        if (path.StartsWith("Graphics/Textures/") || path.StartsWith("Graphics/Fonts/")) return path[9..];
        if (path.StartsWith("Graphics/Shaders/Defs/")) return "Defs/ShaderDefs/" + path[22..];
        if (path.StartsWith("Graphics/Shaders/")) return path[9..];
        if (!path.StartsWith("Localization/")) return null;
        var parts = path.Split('/');
        if (parts.Length < 3 || !path.EndsWith(".xml", StringComparison.Ordinal))
            throw new InvalidDataException($"{id}: invalid localization path {path}");
        var lang = parts[1];
        if (id == Conflict)
        {
            if (parts.Length != 3 || parts[2] != "Keyed.xml")
                throw new InvalidDataException($"{id}: invalid conflict localization path {path}");
            return $"Conflict/Languages/{lang}/Keyed/Conflict.xml";
        }
        if (parts.Length > 3)
        {
            if (parts[2] is "DefInjected" or "Keyed" or "LanguageInfo" ||
                !(parts.Length == 5 && parts[3] == "Keyed" ||
                  parts.Length == 6 && parts[3] == "DefInjected"))
                throw new InvalidDataException($"{id}: invalid conditional localization path {path}");
            return $"Compatibility/{parts[2]}/Languages/{lang}/" + string.Join('/', parts.Skip(3));
        }
        var name = Path.GetFileNameWithoutExtension(path);
        if (name == "LanguageInfo") return $"Languages/{lang}/LanguageInfo.xml";
        return name == "Keyed" ? $"Languages/{lang}/Keyed/{id}.xml" : $"Languages/{lang}/DefInjected/{name}/{id}.xml";
    }

    private void Add(string destination, string source)
    {
        SafePath(destination);
        CheckDestination(destination);
        if (!outputs.TryAdd(destination, source))
            throw new InvalidDataException($"Output collision {destination}: {outputs[destination]} and {source}");
    }

    // Every spelling must match an enumerated owned input before Compose reads it.
    private readonly HashSet<string> compositionInputs = new(StringComparer.Ordinal);
    private readonly List<XElement> compositions = [];

    public void WriteResources(string list)
    {
        if (embeds.Values.Distinct(StringComparer.Ordinal).Count() != embeds.Count)
            throw new InvalidDataException("Duplicate embedded-resource logical name.");
        var ordered = embeds.OrderBy(p => Relative(root, p.Key), StringComparer.Ordinal).ToArray();
        WriteIfChanged(list, string.Join(Environment.NewLine, ordered.Select(p => p.Key + "|" + p.Value)));
        // Logical names and deleted entries are compile inputs, even if no mesh timestamp changes.
        var signature = JsonSerializer.Serialize(ordered.Select(p => new
        {
            Path = Relative(root, p.Key), LogicalName = p.Value,
            SHA256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p.Key)))
        }));
        WriteIfChanged(list + ".signature", signature);
    }

    private static void WriteIfChanged(string path, string contents)
    {
        if (!File.Exists(path) || File.ReadAllText(path) != contents)
            File.WriteAllText(path, contents);
    }

    public void VerifyAssemblies(string main, string conflict)
    {
        using var mainStream = File.OpenRead(main);
        using var mainPe = new PEReader(mainStream);
        var metadata = mainPe.GetMetadataReader();
        var assembly = metadata.GetAssemblyDefinition();
        if (metadata.GetString(assembly.Name) != "ProjectRimFactory")
            throw new InvalidDataException($"Wrong main assembly: {main}");
        var version = Version.Parse(Read(At("Build/Package/About/Manifest.xml")).Descendants("version").Single().Value);
        if (assembly.Version.Major != version.Major || assembly.Version.Minor != version.Minor ||
            assembly.Version.Build != version.Build || (version.Revision >= 0 && assembly.Version.Revision != version.Revision))
            throw new InvalidDataException($"Assembly version {assembly.Version} differs from Manifest.xml ({version}).");
        var resources = metadata.ManifestResources.Select(metadata.GetManifestResource)
            .ToDictionary(resource => metadata.GetString(resource.Name), StringComparer.Ordinal);
        var extraModels = resources.Keys.Where(name => name.EndsWith(".mesh", StringComparison.OrdinalIgnoreCase)
            && !embeds.Values.Contains(name, StringComparer.Ordinal)).ToArray();
        if (extraModels.Length != 0)
            throw new InvalidDataException("Unexpected embedded models: " + string.Join(", ", extraModels));
        foreach (var entry in embeds)
        {
            if (!resources.TryGetValue(entry.Value, out var resource) || !resource.Implementation.IsNil)
                throw new InvalidDataException($"Missing embedded model: {entry.Value}");
            var reader = mainPe.GetSectionData(mainPe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress +
                checked((int)resource.Offset)).GetReader();
            var bytes = reader.ReadBytes(reader.ReadInt32());
            if (!bytes.AsSpan().SequenceEqual(File.ReadAllBytes(entry.Key)))
                throw new InvalidDataException($"Embedded model differs from {entry.Key}");
        }
        using var conflictStream = File.OpenRead(conflict);
        using var conflictPe = new PEReader(conflictStream);
        var conflictMetadata = conflictPe.GetMetadataReader();
        if (conflictMetadata.GetString(conflictMetadata.GetAssemblyDefinition().Name) != "RimFactoryEvolved.Conflict" ||
            conflictMetadata.AssemblyReferences.Select(conflictMetadata.GetAssemblyReference)
                .Any(reference => conflictMetadata.GetString(reference.Name) == "ProjectRimFactory"))
            throw new InvalidDataException($"Wrong or dependent conflict assembly: {conflict}");
    }

    public void ValidateCompilation(string list)
    {
        var actual = File.ReadAllLines(list).Where(l => l.Length != 0).Select(Path.GetFullPath)
            .Where(f => !Relative(root, f).Split('/').Any(p => p is "obj" or "bin")).ToArray();
        if (actual.Length != actual.Distinct(StringComparer.OrdinalIgnoreCase).Count() ||
            !code.SetEquals(actual))
            throw new InvalidDataException("Compile input mismatch: missing " + string.Join(", ", code.Except(actual, StringComparer.OrdinalIgnoreCase)) +
                "; unexpected " + string.Join(", ", actual.Except(code, StringComparer.OrdinalIgnoreCase)));
    }

    // Steam rejects a preview of 1 MB or more when the mod is uploaded.
    private static void CheckPreview(string path)
    {
        var data = File.ReadAllBytes(path);
        if (data.Length >= 1_000_000)
            throw new InvalidDataException($"{path} has {data.Length} bytes. The limit is 999999.");
        if (!data.AsSpan().StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            throw new InvalidDataException($"{path} is not a PNG image.");
    }

    public void Package(string main, string conflict, string? reportServer = null)
    {
        Add("Languages/TRANSLATORS.md", At("Docs/maintainers/Localization/Translators.md"));
        Add("About/About.xml", At("Build/Package/About/About.xml"));
        Add("About/Manifest.xml", At("Build/Package/About/Manifest.xml"));
        var preview = At("Build/Package/About/Preview.png");
        if (File.Exists(preview))
        {
            CheckPreview(preview);
            Add("About/Preview.png", preview);
        }
        // The address of the report server is not in the source.
        var reports = Read(At("Build/Package/About/TellTheModder.xml"));
        if (!string.IsNullOrEmpty(reportServer)) reports.Root!.AddFirst(new XElement("server", reportServer));
        documents.Add("About/TellTheModder.xml", reports);
        foreach (var file in new[] { "LICENSE", "CREDITS.md", "THIRD_PARTY_NOTICES.md" })
            Add(file, At(file));
        foreach (var file in Files(At("LICENSES"))) Add(Relative(root, file), file);
        // The list of published retexture packs and their pictures. The guides are for authors.
        foreach (var file in Files(At("RetexturePacks")).Where(f => Path.GetExtension(f) != ".md")) Add(Relative(root, file), file);
        Add("Assemblies/ProjectRimFactory.dll", Path.GetFullPath(main));
        Add("Conflict/Assemblies/RimFactoryEvolved.Conflict.dll", Path.GetFullPath(conflict));
        var template = Read(At("Build/Package/LoadFolders.template.xml"));
        if (template.Root?.Name != "loadFolders" || template.Root.Elements("v1.7").Count() != 1)
            throw new InvalidDataException("Invalid LoadFolders template.");
        var version = template.Root.Element("v1.7")!;
        var rows = new SortedDictionary<int, XElement>();
        var implicitRows = new List<XElement>();
        void Reserve(int position, XElement row)
        {
            if (!rows.TryAdd(position, row))
            {
                var previous = rows[position];
                throw new InvalidDataException($"Duplicate LoadFolders Ordinal {position} in v1.7: {row.Value} {row.Annotation<string>()}; previous {previous.Value} {previous.Annotation<string>()}");
            }
        }
        foreach (var row in version.Elements("li"))
        {
            Attributes(row, "Ordinal", "IfModActive", "IfModActiveAll", "IfModNotActive");
            string origin = $"{At("Build/Package/LoadFolders.template.xml")}, line {((IXmlLineInfo)row).LineNumber}";
            int? position = row.Attribute("Ordinal") is { } attribute
                ? ParseOrdinal(attribute.Value, "v1.7", row.Value, origin) : null;
            row.Attribute("Ordinal")?.Remove();
            var copy = new XElement(row);
            copy.AddAnnotation($"({origin})");
            if (position.HasValue) Reserve(position.Value, copy);
            else implicitRows.Add(copy);
        }
        foreach (var rule in loadRules)
        {
            var row = new XElement("li", rule.Attributes().Where(a => a.Name.LocalName.StartsWith("IfMod")).Select(a => new XAttribute(a)),
                Required(rule, "Folder"));
            row.AddAnnotation($"({rule.Annotation<string>()})");
            Reserve(rule.Annotation<LoadOrdinal>()!.Value, row);
        }
        int next = 1;
        foreach (var row in implicitRows)
        {
            while (rows.ContainsKey(next)) next++;
            Reserve(next++, row);
        }
        if (rows.Count == 0) throw new InvalidDataException("LoadFolders positions are not consecutive (empty v1.7).");
        int expectedPosition = 1;
        foreach (var entry in rows)
        {
            if (entry.Key != expectedPosition)
            {
                string gap = $"LoadFolders positions are not consecutive in v1.7: expected Ordinal {expectedPosition}, got {entry.Key}: {entry.Value.Value} {entry.Value.Annotation<string>()}";
                var outliers = rows.Where(pair => pair.Key > rows.Count && pair.Key != entry.Key)
                    .Select(pair => $"out-of-range Ordinal {pair.Key}: {pair.Value.Value} {pair.Value.Annotation<string>()}");
                throw new InvalidDataException(string.Join("; ", new[] { gap + $" (valid range 1..{rows.Count})" }.Concat(outliers)));
            }
            expectedPosition++;
        }
        ValidateLoadRules(template, rows.Values);
        version.ReplaceNodes(rows.Values);
        documents.Add("LoadFolders.xml", template);
        Compose();
        ValidateRuntimeXml(template);
        foreach (var entry in outputs)
        {
            if (!File.Exists(entry.Value)) throw new FileNotFoundException($"Missing input for {entry.Key}", entry.Value);
            if (documents.ContainsKey(entry.Key)) throw new InvalidDataException($"Duplicate generated output {entry.Key}");
        }
        Publish();
    }

    private void Publish()
    {
        var parent = At("artifacts/package");
        Directory.CreateDirectory(parent);
        using var gate = new FileStream(At("artifacts/package/.package.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var staged = Path.Combine(parent, ".stage-" + Guid.NewGuid().ToString("N"));
        var previous = Path.Combine(parent, ".previous-" + Guid.NewGuid().ToString("N"));
        var stagedReport = staged + ".json";
        var destination = At("artifacts/package/RimFactoryEvolved");
        var reportPath = At("artifacts/package/manifest.json");
        Directory.CreateDirectory(staged);
        bool preserveRecovery = false;
        try
        {
            foreach (var entry in outputs.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var path = Path.Combine(staged, entry.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.Copy(entry.Value, path);
            }
            foreach (var entry in documents.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var path = Path.Combine(staged, entry.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                entry.Value.Save(path, SaveOptions.DisableFormatting);
            }
            var report = Files(staged).Order(StringComparer.Ordinal).Select(file => new
            {
                Path = Relative(staged, file),
                Source = outputs.TryGetValue(Relative(staged, file), out var source) ? Relative(root, source) : "Generated XML",
                Owner = source == null ? "Build" :
                    modules.Values.FirstOrDefault(module => source.StartsWith(module.Directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))?.Id ?? "Build",
                SHA256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant()
            }).ToArray();
            if (report.Length != outputs.Count + documents.Count) throw new InvalidDataException("Incomplete staged output.");
            File.WriteAllText(stagedReport, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            bool oldMoved = false, newMoved = false;
            try
            {
                if (Directory.Exists(destination))
                {
                    Directory.Move(destination, previous);
                    oldMoved = true;
                }
                Directory.Move(staged, destination);
                newMoved = true;
                File.Move(stagedReport, reportPath, overwrite: true);
            }
            catch (Exception publicationError)
            {
                try
                {
                    if (newMoved) Directory.Move(destination, staged);
                    if (oldMoved) Directory.Move(previous, destination);
                }
                catch (Exception rollbackError)
                {
                    preserveRecovery = true;
                    throw new IOException($"Publication failed: {publicationError.Message}. Rollback failed: {rollbackError.Message}. Recovery paths: {destination}, {previous}, {reportPath}, {staged}, {stagedReport}.", publicationError);
                }
                throw;
            }
            // The package and manifest are committed. Cleanup failure can no longer invalidate them.
            TryCleanup(previous, DeletePrevious);
            Console.WriteLine($"Packaged {report.Length} files in {destination}");
        }
        finally
        {
            if (!preserveRecovery)
            {
                TryCleanup(staged, RemoveOwnedTree);
                TryCleanup(stagedReport, RemoveOwnedFile);
            }
        }
    }

    internal Action<string> DeletePrevious { get; init; } = RemoveOwnedTree;

    private static void TryCleanup(string path, Action<string> cleanup)
    {
        try
        {
            if (File.Exists(path) || Directory.Exists(path)) cleanup(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Warning: package cleanup failed for {path}: {error.Message}");
        }
    }

    private static FileAttributes UnlinkedAttributes(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException($"Refusing to clean linked path: {path}");
        return attributes;
    }

    private static void RemoveOwnedFile(string path)
    {
        var attributes = UnlinkedAttributes(path);
        if (OperatingSystem.IsWindows() && (attributes & FileAttributes.ReadOnly) != 0)
        {
            using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            if (!GetFileInformationByHandle(handle, out var info))
                throw new IOException($"Cannot determine hard link count: {path}",
                    new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error()));
            if (info.NumberOfLinks != 1)
                throw new IOException($"Refusing to change ReadOnly attributes of a hard-linked file: {path} ({info.NumberOfLinks} links)");
            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
            File.Delete(path);
            return;
        }
        File.Delete(path);
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct FileInformation
    {
        public uint Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime, LastAccessTime, LastWriteTime;
        public uint VolumeSerialNumber, FileSizeHigh, FileSizeLow, NumberOfLinks, FileIndexHigh, FileIndexLow;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,
        out FileInformation information);

    private static void RemoveOwnedTree(string path)
    {
        var attributes = UnlinkedAttributes(path);
        foreach (var entry in Directory.EnumerateFileSystemEntries(path))
        {
            if ((UnlinkedAttributes(entry) & FileAttributes.Directory) != 0)
                RemoveOwnedTree(entry);
            else
                RemoveOwnedFile(entry);
        }
        if ((attributes & FileAttributes.ReadOnly) != 0)
            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        Directory.Delete(path);
    }

    private sealed record Module(string Id, string Directory, XElement Manifest)
    {
        public List<string> Dependencies { get; } = [];
        public List<(string From, string To)> Maps { get; } = [];
    }
}
