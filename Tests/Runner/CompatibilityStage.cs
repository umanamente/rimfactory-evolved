using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using static RimFactory.MachineTests.Packages;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

internal sealed partial class CompatibilityRunner(string root, string folder, Options options)
{
    private readonly Fixture fixture = new(root, folder, options, "matrix");
    private RunRequest request;
    private XElement rules;
    private readonly Dictionary<string, Package> packages = new(StringComparer.OrdinalIgnoreCase);
    private sealed record Package(string Directory, string Version, string Fingerprint, bool Fixture);
    private readonly Dictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);
    private string[] dlc;

    private static Dictionary<string, string> Tree(string path) => Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
        .ToDictionary(file => Path.GetRelativePath(path, file).Replace('\\', '/'), Hash);

    // Vehicle Framework shows its update notes once, before there is a world, and records that in its own folder.
    // Mark them as read in the copy, as in the game of a player who closed them.
    private static void ReadUpdateNotes(string path)
    {
        string file = Path.Combine(path, "Updates/UpdateLog.xml");
        if (!File.Exists(file)) return;
        var notes = XDocument.Load(file);
        if (notes.Root.Element("update") is not { } unread) return;
        unread.Value = "false";
        notes.Save(file);
    }

    private void Register(string path, bool synthetic = false)
    {
        path = Path.GetFullPath(path);
        var meta = XDocument.Load(Path.Combine(path, "About/About.xml")).Root;
        string id = meta.Element("packageId").Value.ToLowerInvariant();
        string manifest = Path.Combine(path, "About/Manifest.xml");
        string version = (string)meta.Element("modVersion") ??
            (File.Exists(manifest) ? (string)XDocument.Load(manifest).Root.Element("version") : null);
        var inventory = Tree(path);
        if (id == Revived) Migration.VerifyPin(inventory);
        if (id == Lite && !synthetic && !inventory.Keys.Any(p => p.Split('/').Contains("Defs", StringComparer.OrdinalIgnoreCase)))
            throw new InvalidDataException("A metadata-only Lite package cannot be used for a real Lite profile.");
        var data = string.Concat(inventory.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"{x.Key} {x.Value}\n"));
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
        packages.Add(id, new Package(path, version ?? (id.StartsWith(Core) ? request.Version : "unknown"), fingerprint, synthetic));
        foreach (var pair in inventory) files.Add(Path.GetFullPath(pair.Key, path), pair.Value);
    }

    private void Synthetic(string id, bool legacy = false)
    {
        string path = Path.Combine(fixture.Game, "Mods", id);
        Directory.CreateDirectory(Path.Combine(path, "About"));
        new XElement("ModMetaData", new XElement("packageId", id), new XElement("name", "Test fixture " + id),
            new XElement("author", "Tests"), new XElement("description", "Synthetic test only"),
            new XElement("supportedVersions", new XElement("li", "1.7")),
            !legacy ? null : new XElement("modDependencies", new XElement("li", new XElement("packageId", Revived),
                new XElement("displayName", "Project RimFactory Revived"), new XElement("downloadUrl", "https://example.invalid/fixture"))),
            !legacy ? null : new XElement("loadAfter", new XElement("li", Revived))).Save(Path.Combine(path, "About/About.xml"));
        if (legacy)
        {
            XElement Tab(string key, string require = null, bool any = false) =>
                new("ResearchTabDef", require == null ? null : new XAttribute(any ? "MayRequireAnyOf" : "MayRequire", require),
                    new XElement("defName", "RfeTest" + key), new XElement("label", key));
            void Defs(string subfolder, params XElement[] defs) =>
                new XElement("Defs", defs).Save(Path.Combine(Directory.CreateDirectory(Path.Combine(path, subfolder, "Defs")).FullName, "Test" + subfolder + ".xml"));
            if (id == Xml)
            {
                Defs("", Tab("Legacy", Revived), Tab("Any", "test.absent," + Revived, true), Tab("Missing", Revived + ",test.absent"));
                Defs("All", Tab("All"));
                Defs("Old", Tab("LegacyFolder"));
                new XElement("loadFolders", new XElement("v1.7", new XElement("li", "/"),
                    new XElement("li", new XAttribute("IfModActiveAll", Core + ",brrainz.harmony"), "All"),
                    new XElement("li", new XAttribute("IfModActive", Revived), "Old"))).Save(Path.Combine(path, "LoadFolders.xml"));
            }
            else Defs("", Tab("LegacyBranch", Revived), Tab("Explicit", Evolved));
        }
        else
        {
            var defs = Directory.CreateDirectory(Path.Combine(path, "Defs"));
            new XElement("Defs", new XElement("ResearchTabDef", new XElement("defName", "RfeTestLiteMarker"),
                new XElement("label", "Lite ID fixture"))).Save(Path.Combine(defs.FullName, "Marker.xml"));
        }
        Register(path, synthetic: true);
    }

    private const string Explicit = "umanamente.rfe.explicitfixture";

    private async Task Prepare(Row[] selected)
    {
        var work = Path.Combine(folder, "work");
        var build = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { "build", "Tests/Projects/Compatibility", "-c", "Release", "--artifacts-path",
                Path.Combine(work, "build"), "-p:PathMap=" + work + "=/_/work%2C" + root + "=/_/", "-o", Path.Combine(work, "menu") }
        };
        if ((await Program.Execute(build, folder, "menu-build", 180)).Code != 0)
            throw new InvalidOperationException("Menu observer build failed.");
        request = fixture.Prepare();
        var game = options.Game ?? Fixture.FindGame();
        var target = Path.Combine(fixture.Game, "Mods", "CompatibilityTests");
        Fixture.CopyTree(Path.Combine(root, "Tests/Projects/Compatibility/About"), Path.Combine(target, "About"));
        File.Copy(Path.Combine(work, "menu/CompatibilityTests.dll"),
            Path.Combine(Directory.CreateDirectory(Path.Combine(target, "Assemblies")).FullName, "CompatibilityTests.dll"));
        foreach (string path in Directory.GetDirectories(Path.Combine(fixture.Game, "Mods"))) Register(path);
        Register(Path.Combine(fixture.Game, "Data/Core"));
        var needed = selected.SelectMany(r => r.Extra).Distinct().ToArray();
        foreach (string name in new[] { "Royalty", "Ideology", "Biotech", "Anomaly", "Odyssey" })
        {
            string origin = Path.Combine(game, "Data", name);
            if (!needed.Contains(Core + "." + name.ToLowerInvariant()) || !Directory.Exists(origin)) continue;
            var dest = Path.Combine(fixture.Game, "Data", name);
            Fixture.CopyTree(origin, dest);
            Register(dest);
        }
        dlc = packages.Keys.Where(k => k.StartsWith(Core + ".")).ToArray();
        var supplied = new HashSet<string>();
        foreach (string source in options.Packages)
        {
            var id = XDocument.Load(Path.Combine(source, "About/About.xml")).Root.Element("packageId").Value.ToLowerInvariant();
            if (!rows.Any(r => r.Extra.Contains(id)) || id.StartsWith(Core) || id == Xml || !supplied.Add(id))
                throw new InvalidDataException("Unexpected or duplicate mod: " + id);
            if (!needed.Contains(id) && id is not (Revived or Lite)) continue;
            var dest = Path.Combine(fixture.Game, "Mods", id);
            Fixture.CopyTree(source, dest);
            ReadUpdateNotes(dest);
            Register(dest);
        }
        if (needed.Contains(Lite) && !packages.ContainsKey(Lite) && selected.Any(r => r.Simulation && r.Extra.Contains(Lite)))
            Synthetic(Lite);
        if (needed.Contains(Xml)) { Synthetic(Xml, true); Synthetic(Explicit, true); }

        rules = XDocument.Load(Path.Combine(fixture.Mod, "LoadFolders.xml")).Root.Element("v1.7");
        var reach = rules.Elements("li").Select(e => new
        {
            Rule = e.ToString(), SelectedBy = selected.Where(r => Matrix.Applies(e, r.Order())).Select(r => r.Name).ToArray()
        }).ToArray();
        Write(Path.Combine(folder, "folders.json"), new
        {
            Rules = reach,
            Unreferenced = Directory.GetDirectories(Path.Combine(fixture.Mod, "Compatibility"))
                .Select(d => "Compatibility/" + Path.GetFileName(d)).Except(rules.Elements().Select(e => e.Value))
        });
        Write(Path.Combine(folder, "manifest.json"), new { request.Version, Packages = packages, Files = files });
    }

    private void Validate(RuntimeState state, RunRequest stage, int pid)
    {
        if (state.Pid != pid || state.Run != stage.RunId || state.Profile != stage.Profile || state.Version != stage.Version)
            throw new InvalidDataException("Unexpected PID, run, profile or game version.");
        Matrix.VerifyRuntime(state, stage.Active, rules);
        var harmony = state.Mods.Single(m => m.Id == "brrainz.harmony").Modules
            .Single(m => Path.GetFileName(m.Path) == "0Harmony.dll");
        foreach (var pack in state.Mods)
        {
            var dir = packages[pack.Id].Directory;
            if (!Path.GetFullPath(pack.Root).Equals(dir, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unexpected mod root " + pack.Root);
            foreach (var module in pack.Modules)
            {
                // A package bundling an older Harmony can resolve to the already loaded, verified copy.
                if (pack.Id != "brrainz.harmony" && module == harmony) continue;
                // The same goes for a system library that the game ships itself.
                if (Path.GetFileName(module.Path).StartsWith("System.") && Path.GetDirectoryName(Path.GetFullPath(module.Path))
                    .Equals(Path.GetFullPath(fixture.Game), StringComparison.OrdinalIgnoreCase)) continue;
                // A library that two mods bundle resolves to the copy of the mod that loaded first.
                if (!packages.Values.Any(p => Path.GetFullPath(module.Path).StartsWith(p.Directory + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase)) || files.GetValueOrDefault(module.Path) != module.Hash)
                    throw new InvalidDataException("Unexpected loaded DLL " + module.Path);
            }
        }
        foreach (string id in new[] { Revived, Lite })
            if (packages.ContainsKey(id) && !state.Installed.Contains(id))
                throw new InvalidDataException("Missing installed provider " + id);
    }
}
