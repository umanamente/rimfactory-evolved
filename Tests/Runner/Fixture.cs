using System.IO.Compression;
using System.Xml.Linq;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

internal sealed class Fixture(string root, string folder, Options options, string branch = "")
{
    public string Work => Path.Combine(folder, "work", branch);
    public string Game => Path.Combine(Work, "Game");
    public string Profile => Path.Combine(folder, "profile");
    private bool Old => options.Revived != null && branch == "Revived";
    public string Mod => Path.Combine(Game, "Mods", Old ? "Revived" : "Evolved");
    private string ProbeName => options.Interface ? "InterfaceTests" : options.Revived == null ? "MachineTests" : "MigrationTests";
    private string Probe => Path.Combine(Game, "Mods", ProbeName);

    public RunRequest Prepare()
    {
        var game = options.Game ?? FindGame();
        var harmony = options.Harmony ?? Path.GetFullPath(Path.Combine(game, "../../workshop/content/294100/2009463077"));
        var version = File.ReadAllText(Path.Combine(game, "Version.txt")).Trim();
        if (!version.StartsWith("1.7.") || !File.Exists(Path.Combine(game, "RimWorld.exe")))
            throw new InvalidDataException("Expected a Windows RimWorld 1.7 installation. Specify --game.");
        if (!File.Exists(Path.Combine(harmony, "1.7/Assemblies/0Harmony.dll")))
            throw new FileNotFoundException("Cannot find Harmony for RimWorld 1.7. Specify --harmony.");

        var source = Old ? options.Revived : options.Package ?? Path.Combine(root, "artifacts/package/RimFactoryEvolved");
        if (File.Exists(source))
        {
            var zip = source;
            source = Path.Combine(Work, "extracted");
            ZipFile.ExtractToDirectory(zip, source);
            if (!File.Exists(Path.Combine(source, "LoadFolders.xml")))
                source = Directory.GetDirectories(source).Single();
        }

        // Only the designated mod's runtime files. Never copy a checkout or another game's Mods tree wholesale.
        string dll;
        if (Old)
        {
            if (!File.Exists(Path.Combine(source, "About", "Manifest.xml")) ||
                !File.Exists(Path.Combine(source, "Assemblies", "ProjectRimFactory.dll")) ||
                Hash(Path.Combine(source, "Assemblies", "ProjectRimFactory.dll")) != Migration.Pin)
                throw new InvalidDataException("Point --migration at the pinned Revived 3.0.0 mod folder.");
            CopyTree(source, Mod);
            Migration.VerifyPin(Manifest());
            dll = Path.Combine(Mod, "Assemblies", "ProjectRimFactory.dll");
        }
        else dll = StageEvolved();
        var hash = Hash(dll);
        if (!Old && options.ExpectedHash != null && !hash.Equals(options.ExpectedHash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Wrong ProjectRimFactory.dll. Expected {options.ExpectedHash}, got {hash}.");

        string StageEvolved()
        {
            Directory.CreateDirectory(Mod);
            foreach (string dir in new[] { "1.7", "About", "Compatibility", "Conflict", "Defs", "Languages",
                                           "Patches", "Settings", "Shaders", "Textures", "LICENSES" })
                CopyTree(Path.Combine(source, dir), Path.Combine(Mod, dir), skipAssemblies: true);
            // Newer packages also carry these two. A package of an older release has neither.
            foreach (string dir in new[] { "Fonts", "RetexturePacks" })
                if (Directory.Exists(Path.Combine(source, dir))) CopyTree(Path.Combine(source, dir), Path.Combine(Mod, dir));
            foreach (string name in new[] { "LoadFolders.xml", "LICENSE", "CREDITS.md", "THIRD_PARTY_NOTICES.md" })
                File.Copy(Path.Combine(source, name), Path.Combine(Mod, name));
            var main = InstallDll("ProjectRimFactory.dll", "Assemblies");
            InstallDll("RimFactoryEvolved.Conflict.dll", "Conflict/Assemblies");
            return main;
        }

        CopyTree(Path.Combine(root, "Tests", "Projects", options.Interface ? "Interface" : options.Revived == null ? "Integration" : "Migration", "About"), Path.Combine(Probe, "About"));
        var helper = Path.Combine(Directory.CreateDirectory(Path.Combine(Probe, "Assemblies")).FullName, ProbeName + ".dll");
        File.Copy(Path.Combine(folder, "work", "bin", ProbeName + ".dll"), helper);
        CopyTree(harmony, Path.Combine(Game, "Mods", "Harmony"));
        CopyTree(Path.Combine(game, "Data/Core"), Path.Combine(Game, "Data/Core"));
        foreach (string expansion in options.Promo ? new[] { "Biotech" } : options.Gravship ? ["Odyssey"] : [])
            CopyTree(Path.Combine(game, "Data", expansion), Path.Combine(Game, "Data", expansion));
        if (options.Promo) CopyTree(Path.GetFullPath(Path.Combine(game, "../../workshop/content/294100/2898411376")), Path.Combine(Game, "Mods", "RimFridge"));
        if (Directory.Exists(Path.Combine(game, "vulkan")))
            CopyTree(Path.Combine(game, "vulkan"), Path.Combine(Game, "vulkan"));
        // Without steam_appid.txt the copy does not ask Steam, so the mods that the player subscribed to stay out of it.
        foreach (var file in Directory.EnumerateFiles(game).Where(f => Path.GetFileName(f) != "steam_appid.txt"))
            File.Copy(file, Path.Combine(Game, Path.GetFileName(file)));

        var request = new RunRequest(Path.GetFileName(folder), options.InitialIssues, version, Profile, dll, hash, Hash(helper),
            options.Restart ? new RestartPlan(0) : null)
            { Active = options.Gravship ? [.. Mods[..2], Packages.Odyssey, .. Mods[2..]] : null };
        if (branch.Length == 0 && options.Revived == null) CreateProfile(request, request.Active);
        return request;

        string InstallDll(string name, string subdir)
        {
            string path = options.Package == null ? Path.Combine(folder, "work", "mod", name) : Path.Combine(source, subdir, name);
            string target = Path.Combine(Directory.CreateDirectory(Path.Combine(Mod, subdir)).FullName, name);
            File.Copy(path, target);
            if (Hash(path) != Hash(target)) throw new IOException($"Assembly changed while staging {name}.");
            return target;
        }
    }

    public RunRequest Continue(RunRequest previous, RestartResult result)
    {
        var plan = new RestartPlan(result.Step + 1, result.StartTick, result.OutputSha256);
        var request = previous with { Profile = Path.Combine(folder, plan.Name), Restart = plan };
        CreateProfile(request);
        CopySave(previous.Restart.OutputPath(previous.Profile), request, plan.InputSha256);
        return request;
    }

    public static void CopySave(string source, RunRequest request, string expectedHash)
    {
        var destination = RestartPlan.InputPath(request.Profile);
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        File.Copy(source, destination);
        if (Hash(destination) != expectedHash) throw new InvalidDataException("Checkpoint changed while copying.");
    }

    public static void CreateProfile(RunRequest request, string[] active = null)
    {
        if (Directory.Exists(request.Profile)) throw new IOException("Profile already exists.");
        var config = Directory.CreateDirectory(Path.Combine(request.Profile, "Config")).FullName;
        new XElement("ModsConfigData", new XElement("version", request.Version),
            new XElement("activeMods", (active ?? Mods).Select(id => new XElement("li", id))),
            new XElement("knownExpansions", (active ?? []).Where(id => id == Packages.Odyssey).Select(id => new XElement("li", id)))).Save(Path.Combine(config, "ModsConfig.xml"));
        // Built-in developer autostart loads the sole autostart.rws copy on cold starts.
        new XElement("PrefsData", new XElement("volumeMaster", 0), new XElement("runInBackground", true),
            new XElement("fullscreen", false), new XElement("devMode", active != null || request.Restart != null || request.Pair != null || request.Resume != null),
            new XElement("pauseOnLoad", false)).Save(Path.Combine(config, "Prefs.xml"));
        Write(Path.Combine(request.Profile, "request.json"), request);
    }

    public Dictionary<string, string> Manifest() =>
        Directory.EnumerateFiles(Mod, "*", SearchOption.AllDirectories)
            .ToDictionary(file => Path.GetRelativePath(Mod, file).Replace('\\', '/'), Hash);

    internal static string FindGame()
    {
        var libraries = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed)
            .Select(d => Path.Combine(d.Name, "SteamLibrary"))
            .Prepend(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        var games = libraries.Select(dir => Path.Combine(dir, "steamapps/common/RimWorld"))
            .Where(dir => File.Exists(Path.Combine(dir, "RimWorld.exe"))).ToArray();
        return games.Length == 1 ? games[0] : throw new InvalidOperationException("Specify your RimWorld directory with --game.");
    }

    internal static void CopyTree(string source, string destination, bool skipAssemblies = false)
    {
        var dir = new DirectoryInfo(source);
        if (!dir.Exists) throw new DirectoryNotFoundException(source);
        Directory.CreateDirectory(destination);
        foreach (var entry in dir.EnumerateFileSystemInfos())
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"Unexpected link in source: {entry.FullName}");
            var target = Path.Combine(destination, entry.Name);
            if (entry is DirectoryInfo)
            {
                if (skipAssemblies && entry.Name.Equals("Assemblies", StringComparison.OrdinalIgnoreCase)) continue;
                CopyTree(entry.FullName, target, skipAssemblies);
            }
            else File.Copy(entry.FullName, target);
        }
    }
}
