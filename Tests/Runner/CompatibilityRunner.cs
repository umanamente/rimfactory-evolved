using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using static RimFactory.MachineTests.Packages;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

internal sealed partial class CompatibilityRunner
{
    private sealed record Trial(string Name, string Path, string[] Active)
    {
        public int? Pid { get; set; }
        public int? Exit { get; set; }
        public string Input { get; set; }
        public string Output { get; set; }
        public string[] Unsupported { get; set; } = [];
        public string[] Errors { get; set; } = [];
        public string[] Passed { get; set; } = [];
        public int ErrorCount { get; set; }
        public bool EvidenceVerified { get; set; }
    }

    private sealed record Result(string Name, bool Synthetic)
    {
        public string Status { get; set; }
        public List<Trial> Trials { get; } = [];
        public List<string> Failures { get; } = [];
    }

    private readonly List<Result> results = [];
    private Result current;
    private Row row;
    private Row[] rows;
    private string dir;
    private string[] order;
    private string original;
    private static T Read<T>(string path, string name) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(path, name + ".json")));

    internal async Task<int> Run(DateTime start, string zip)
    {
        rows = [.. Matrix.Rows, .. Matrix.Supplied(options.Packages)];
        var selected = rows.Where(r => options.Profiles.Count == 0 || options.Profiles.Contains(r.Name)).ToArray();
        var absent = options.Profiles.Except(rows.Select(r => r.Name)).ToArray();
        if (absent.Length > 0) throw new ArgumentException("No mod folder for " + string.Join(", ", absent));
        await Prepare(selected);
        if (zip != null && Hash(options.Package) != zip) throw new IOException("Package changed during staging.");
        Console.WriteLine($"RimWorld {request.Version}, DLL {request.DllSha256}");
        foreach (var profile in selected)
        {
            row = profile;
            current = new Result(row.Name, row.Simulation);
            results.Add(current);
            dir = Directory.CreateDirectory(Path.Combine(folder, row.Name)).FullName;
            string[] missing = row.Required.Where(id => !packages.TryGetValue(id, out var p) || p.Fixture && id != Xml).ToArray();
            if (missing.Length > 0 || row.Simulation && row.Extra.Contains(Lite) && packages.TryGetValue(Lite, out var lite) && !lite.Fixture)
            {
                current.Status = "NOT_TESTED";
                current.Failures.Add(missing.Length > 0 ? "Missing " + string.Join(", ", missing) : "Real Lite installed");
            }
            else
            {
                try
                {
                    order = row.Order();
                    if (row.Extra.Contains(Xml)) order = [.. order, Explicit];
                    await RunProfile();
                    current.Status = current.Failures.Count > 0 || current.Trials.Any(t => !t.EvidenceVerified || t.ErrorCount > 0)
                        ? "FAIL" : current.Trials.Any(t => t.Unsupported.Length > 0) ? "LIMITED" : "PASS";
                }
                catch (Exception e)
                {
                    current.Status = e is TimeoutException ? "TIMEOUT" : "FAIL";
                    current.Failures.Add(e.Message);
                    File.WriteAllText(Path.Combine(dir, "failure.txt"), e.ToString());
                }
            }
            Console.WriteLine($"{row.Name}: {current.Status} {current.Failures.FirstOrDefault()}");
            Report("RUNNING");
        }
        foreach (var p in packages.Values)
        {
            var actual = Tree(p.Directory);
            if (actual.Count != files.Keys.Count(f => f.StartsWith(p.Directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                || actual.Any(f => files.GetValueOrDefault(Path.GetFullPath(f.Key, p.Directory)) != f.Value))
            {
                current = new Result("integrity", false) { Status = "FAIL" };
                current.Failures.Add("Staged package changed: " + p.Directory);
                results.Add(current);
            }
        }
        bool fail = results.Any(r => r.Status is "FAIL" or "TIMEOUT");
        bool missingAny = results.Any(r => r.Status == "NOT_TESTED");
        Report(fail ? "FAIL" : missingAny ? "INCOMPLETE" : results.Any(r => r.Status == "LIMITED") ? "LIMITED" : "PASS");
        return fail ? 1 : missingAny ? 2 : 0;

        void Report(string status)
        {
            var json = Path.Combine(folder, "result.json");
            File.WriteAllText(json + ".partial", JsonSerializer.Serialize(new { Status = status, StartedUtc = start, UpdatedUtc = DateTime.UtcNow,
                request.Version, request.DllSha256, ZipSha256 = zip, Profiles = results }, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(json + ".partial", json, true);
            var counts = string.Join(" · ", results.GroupBy(r => r.Status).Select(g => $"{g.Key} {g.Count()}"));
            var summary = new StringBuilder($"# Mod compatibility — {status}\n\nRimWorld {request.Version} · {start:u} · DLL `{request.DllSha256}`\n\n{counts}\n\n" +
                "[Packages and hashes](manifest.json) · [1.7 folder rules](folders.json) · [All trials](result.json)\n\n" +
                "| Profile | Result | Evidence | Notes |\n|---|---|---|---|\n");
            foreach (var r in results)
            {
                string Link(Trial t)
                {
                    string prefix = t.Name == "menu" && r.Trials.Any(s => s.Name == "restart") ? "before-" : "";
                    var path = $"{r.Name}/{t.Path}";
                    string evidence = t.Name == "logistics" ? "game-result" : t.Name is "new" or "reload" or "control" ? "factory" : prefix + "menu";
                    return $"[{t.Name}]({path}/{evidence}.json) [mods]({path}/{prefix}runtime.json) [log]({r.Name}/{t.Name}.stdout.txt)";
                }
                var notes = r.Failures.Concat(r.Trials.Where(t => t.ErrorCount > 0).Select(t =>
                        $"{t.Name} ({t.ErrorCount} log errors) {t.Errors[0].Split(" Context:")[0]}"))
                    .Concat(r.Trials.SelectMany(t => t.Unsupported).Distinct().Select(id => "Version warning: " + id));
                summary.AppendLine($"| {r.Name} {(r.Synthetic ? "(synthetic)" : "")} | {r.Status} | " +
                    $"{string.Join(" · ", r.Trials.Select(Link))} | {string.Join(" · ", notes).Replace("|", "/").ReplaceLineEndings(" ")} |");
            }
            File.WriteAllText(Path.Combine(folder, "summary.md"), summary.ToString());
        }
    }

    private async Task RunProfile()
    {
        if (row.Action is "map" or "logistics" or "addon" or "migration")
        {
            bool migrate = row.Action == "migration";
            if (row.Action == "addon")
            {
                try { await Launch("sort", "sort"); }
                catch (Exception e) { current.Failures.Add("Sort: " + e.Message); }
            }
            if (row.Action == "logistics")
            {
                try { await Launch("logistics", "logistics"); }
                catch (Exception e) { current.Failures.Add("Logistics: " + e.Message); }
            }
            if (migrate) order = row.Order(old: true);
            var first = await Launch("new", "map");
            if (migrate)
            {
                try { await Launch("control", "map", first); }
                catch (Exception e) { current.Failures.Add("Revived control: " + e.Message); }
                order = row.Order().Where(id => id != Revived).ToArray();
            }
            await Launch("reload", "map", first);
            if (migrate && File.Exists(Path.Combine(dir, "control/factory.json")))
            {
                var control = Read<FactoryResult>(Path.Combine(dir, "control"), "factory");
                var migrated = Read<FactoryResult>(Path.Combine(dir, "reload"), "factory");
                if (control.AtExit != null)
                    Matrix.VerifySave(control.AtExit, migrated.AtExit, "Revived and Evolved disagree after production.");
            }
            return;
        }
        Trial seed = null;
        if (row.Action == "auto")
        {
            order = row.Order(old: true);
            seed = await Launch("seed", "seed");
            order = row.Order();
        }
        var menu = await Launch("menu", row.Action, seed);
        if (row.Action == "switch")
        {
            order = order.Where(id => id != Revived).ToArray();
            await Launch("restart", "menu", same: menu);
        }
    }

    private async Task<Trial> Launch(string name, string action, Trial input = null, Trial same = null)
    {
        bool map = action is "map" or "logistics";
        // RimWorld adds Core and all installed expansions to a -mod order.
        string[] ids = action == "cli" ? [order[0], Core, .. dlc, .. order.Skip(2), Menu] : [.. order, map ? Mods.Last() : Menu];
        var trial = new Trial(name, same == null ? name : same.Path, ids);
        current.Trials.Add(trial);
        string path = Path.Combine(dir, trial.Path);
        var stage = request with { Profile = path, Active = ids,
            Issues = action == "logistics" ? Logistics.Cases.Keys.ToArray() : request.Issues };
        if (!ids.Contains(Evolved))
        {
            string dll = Path.Combine(packages[Revived].Directory, "Assemblies", "ProjectRimFactory.dll");
            stage = stage with { AssemblyPath = dll, DllSha256 = Hash(dll) };
        }
        string config = Path.Combine(path, "Config/ModsConfig.xml");
        string language = options.CompatibilityLanguage;
        if (language != null && language != "English")
        {
            string langs = Path.Combine(fixture.Game, "Data/Core/Languages");
            language = Path.GetFileNameWithoutExtension(Directory.GetFiles(langs, language + " (*.tar").Single());
        }
        if (same == null)
        {
            Fixture.CreateProfile(stage, ids);
            if (language != null)
            {
                string prefs = Path.Combine(path, "Config/Prefs.xml");
                var preferences = XDocument.Load(prefs);
                preferences.Root.SetElementValue("langFolderName", language);
                preferences.Save(prefs);
            }
            var doc = XDocument.Load(config);
            doc.Root.Element("knownExpansions").Add(dlc.Select(id => new XElement("li", id)));
            doc.Save(config);
            original = Path.Combine(path, "original.xml");
            File.Copy(config, original);
        }
        else
        {
            foreach (string file in new[] { "runtime.json", "menu.json", "request.json" })
                File.Move(Path.Combine(path, file), Path.Combine(path, "before-" + file));
            Write(Path.Combine(path, "request.json"), stage);
        }
        if (input != null)
        {
            var source = Path.Combine(dir, input.Path, "Saves", action == "auto" ? "seed.rws" : "checkpoint.rws");
            trial.Input = input.Output;
            Fixture.CopySave(source, stage, trial.Input);
        }

        var info = new ProcessStartInfo(Path.Combine(fixture.Game, "RimWorld.exe"))
        {
            WorkingDirectory = fixture.Game,
            ArgumentList = { "-headless", "-NoCrashDialog", "-savedatafolder=" + path, "-rfe-run=" + stage.RunId }
        };
        if (language != null) info.ArgumentList.Add("-rfe-language=" + language);
        if (map)
        {
            info.ArgumentList.Add("-rfe-machine-tests");
            info.ArgumentList.Add("-rfe-compat=" + action);
        }
        else info.ArgumentList.Add("-rfe-menu=" + action);
        if (action == "cli") info.ArgumentList.Add("-mod=" + string.Join(",", ids.Except([Core, .. dlc])));
        if (input != null) info.ArgumentList.Add("-rfe-resume");
        else if (map || action == "seed") info.ArgumentList.Add("-quicktest");
        Console.WriteLine($"  {row.Name}/{name}");
        var run = await Program.Execute(info, dir, name, options.Timeout);
        trial.Pid = run.Pid;
        trial.Exit = run.Code;
        var errors = new List<string>();
        foreach (string line in new[] { ".stdout.txt", ".stderr.txt" }.SelectMany(ext => File.ReadLines(Path.Combine(dir, name + ext))))
        {
            if (!Verdict.IsGameError(line)) continue;
            trial.ErrorCount++;
            if (errors.Count < 20) errors.Add(line);
        }
        trial.Errors = errors.ToArray();
        if (run.Code != 0 || current.Trials.Any(t => t != trial && t.Pid == run.Pid))
            throw new InvalidDataException($"Exit {run.Code} or reused PID {run.Pid}");
        if (!File.Exists(Path.Combine(path, "runtime.json")) && File.Exists(Path.Combine(path, "results.txt")))
            throw new InvalidDataException(name + ": " + File.ReadLines(Path.Combine(path, "results.txt")).FirstOrDefault());
        var runtime = Read<RuntimeState>(path, "runtime");
        trial.Unsupported = runtime.Mods.Where(m => !m.Supported).Select(m => m.Id).ToArray();
        Validate(runtime, stage, run.Pid);
        if (input != null && (Hash(RestartPlan.InputPath(path)) != trial.Input ||
            Hash(Path.Combine(dir, input.Path, "Saves", action == "auto" ? "seed.rws" : "checkpoint.rws")) != trial.Input))
            throw new InvalidDataException("Autostart save changed.");
        if (action == "logistics")
        {
            var batch = Verdict.Read(path, stage, run.Pid);
            trial.Passed = batch.Cases.Where(c => c.Passed).Select(c => Logistics.Cases[c.Issue].Name).ToArray();
            foreach (var test in batch.Cases.Where(c => !c.Passed))
                current.Failures.Add(Logistics.Cases[test.Issue].Name + ": " + test.Error?.Split('\n')[0]);
        }
        else if (action == "map")
        {
            var state = Read<FactoryResult>(path, "factory");
            trial.Passed = state.Checks;
            if (state.Error != null)
            {
                if (state.AtExit == null) throw new InvalidDataException(state.Error.Split('\n')[0]);
                current.Failures.AddRange(state.Error.Split('\n').Select(msg => name + ": " + msg));
            }
            if (state.Checks.Length == 0 || state.AtExit.Tick <= state.AtEntry.Tick)
                throw new InvalidDataException("Incomplete map trial.");
            if (input == null) trial.Output = Hash(Path.Combine(path, "Saves/checkpoint.rws"));
            else Matrix.VerifySave(Read<FactoryResult>(Path.Combine(dir, input.Path), "factory").AtExit, state.AtEntry);
        }
        else
        {
            var observed = Read<MenuState>(path, "menu");
            trial.Passed = observed.Checks;
            if (observed.Error != null) throw new InvalidDataException(observed.Error.Split('\n')[0]);
            if (observed.Action != action || observed.Restart != (action == "switch") || observed.Checks.Length == 0 ||
                observed.Window != (ids.Contains(Evolved) && (ids.Contains(Revived) || ids.Contains(Lite))))
                throw new InvalidDataException("Unexpected menu state.");
            if (action == "seed") trial.Output = Hash(Path.Combine(path, "Saves/seed.rws"));
            Matrix.VerifySwitch(original, config, Directory.GetFiles(Path.GetDirectoryName(config), "ModsConfig.xml.rfe-*.bak"),
                action == "switch" || same != null, action == "short-write");
        }
        trial.EvidenceVerified = true;
        return trial;
    }
}
