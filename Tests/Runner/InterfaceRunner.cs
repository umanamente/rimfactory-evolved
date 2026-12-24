using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

internal sealed class InterfaceRunner(string root, string folder, Options options)
{
    private readonly Fixture fixture = new(root, folder, options, "interface");
    private readonly List<Row> rows = [];
    private RunRequest request;
    private sealed record Row(string Name)
    {
        public UiResult Actual { get; set; }
        public List<string> Problems { get; } = [];
        public Dictionary<string,string> Images { get; } = [];
        public Dictionary<string,FrameCheck> Pixels { get; } = [];
        public string Status => Problems.Count > 0 ? "FAIL" : Actual.Warnings.Count > 0 ? "REVIEW" : "PASS";
    }

    internal async Task<int> Run(string zip)
    {
        string work = Path.Combine(folder, "work");
        string game = options.Game ?? Fixture.FindGame();
        string harmony = options.Harmony ?? Path.GetFullPath(Path.Combine(game, "../../workshop/content/294100/2009463077"));
        var build = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { "build", "Tests/Projects/Interface", "-c", "Release", "--artifacts-path", Path.Combine(work,"build"),
                "-p:GameRoot=" + game, "-p:HarmonyRoot=" + harmony,
                "-p:ModAssembly=" + Path.Combine(work, "mod/ProjectRimFactory.dll"),
                "-p:PathMap=" + work + "=/_/work%2C" + root + "=/_/", "-o", Path.Combine(work, "bin") }
        };
        if ((await Program.Execute(build, folder, "ui-build", 180)).Code != 0)
            throw new InvalidOperationException("See ui-build.stdout.txt for the graphics probe build.");
        request = fixture.Prepare();
        if (zip != null && Hash(options.Package) != zip) throw new InvalidDataException("Archive changed during staging.");
        var files = fixture.Manifest();
        Write(Path.Combine(folder, "manifest.json"), files);
        var coreLanguages = Directory.EnumerateFileSystemEntries(Path.Combine(fixture.Game,"Data/Core/Languages"))
            .Where(p => Directory.Exists(p) || p.EndsWith(".tar"))
            .Select(p => Path.GetFileNameWithoutExtension(p).Split(" (")[0]);
        int catalogExit = CatalogAudit.Run(fixture.Mod, folder, options.Package == null ? root : null, coreLanguages,
            packageInput: options.Package);
        Console.WriteLine($"{request.Version}, Evolved {request.DllSha256}");
        foreach (var plan in DisplayPlan.All.Where(p => options.Screens.Count == 0 || options.Screens.Contains(p.Name)))
        {
            var first = await Launch(plan, null);
            if (plan.Restart && first.Actual?.Output != null) await Launch(plan, first);
            else if (plan.Restart && first.Problems.Count == 0) first.Problems.Add("Missing checkpoint.");
            Summary("RUNNING");
        }
        var final = fixture.Manifest();
        if (files.Count != final.Count || files.Any(p => final.GetValueOrDefault(p.Key) != p.Value))
            rows.Last().Problems.Add("Staged mod changed.");
        bool fail = catalogExit != 0 || rows.Any(r => r.Status == "FAIL");
        Summary(fail ? "FAIL" : rows.Any(r => r.Status == "REVIEW") ? "REVIEW" : "PASS");
        UiRegressions.Review(folder,folder);
        return fail ? 1 : 0;

        void Summary(string status)
        {
            var md = new StringBuilder($"# Interface — {status}\n\nRimWorld {request.Version} · Evolved `{request.DllSha256}`\n\n");
            md.AppendLine($"[Catalog audit](catalogs.md) · exit {catalogExit}\n");
            foreach (var row in rows)
            {
                var a = row.Actual;
                md.AppendLine($"## {row.Name} — {row.Status}\n");
                if (a != null)
                {
                    md.AppendLine($"PID {a.Pid} · {a.Language} · {a.Width}×{a.Height} @ {a.Scale} · {a.Checks.Count} checks · {a.Icons.Count} icons\n");
                    md.AppendLine(string.Join(" · ", row.Images.Keys.Select(id => $"[{id}]({row.Name}/{id}.png)")));
                    md.AppendLine($"\n[Evidence]({row.Name}/ui-result.json) · [Log]({row.Name}.stdout.txt)\n");
                    if (File.Exists(Path.Combine(folder,row.Name,"translation.json")))
                        md.AppendLine($"[Loaded translations]({row.Name}/translation.json)\n");
                    foreach (var note in a.Warnings.Take(12)) md.AppendLine("- Review " + note);
                }
                foreach (var problem in row.Problems) md.AppendLine("- **FAIL** " + problem.Split('\n')[0]);
            }
            File.WriteAllText(Path.Combine(folder, "summary.md"), md.ToString());
            File.WriteAllText(Path.Combine(folder, "ui.json"), JsonSerializer.Serialize(new { Status = status, Zip = zip, CatalogExit = catalogExit,
                request.DllSha256, Trials = rows }, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private async Task<Row> Launch(DisplayPlan plan, Row previous)
    {
        var row = new Row(plan.Name + (previous == null ? "" : "-reload"));
        rows.Add(row);
        Console.WriteLine($"Starting {row.Name}");
        try
        {
            var stage = request with { Profile = Path.Combine(folder, row.Name), Active = DisplayPlan.Active };
            string langs = Path.Combine(fixture.Game, "Data/Core/Languages");
            string language = plan.Language == "English" ? plan.Language :
                Path.GetFileNameWithoutExtension(Directory.GetFiles(langs, plan.Language + " (*.tar").Single());
            Fixture.CreateProfile(stage, stage.Active);
            var prefs = Path.Combine(stage.Profile, "Config/Prefs.xml");
            var doc = XDocument.Load(prefs);
            // Developer mode intentionally distorts fallback text. Only autostart needs it.
            doc.Root.SetElementValue("devMode", previous != null);
            doc.Root.Add(new XElement("langFolderName", language), new XElement("screenWidth", plan.Width),
                new XElement("screenHeight", plan.Height), new XElement("windowedSizeLogical", false),
                new XElement("scaleRelativeToSystem", true), new XElement("ignoreSystemScaling", true), new XElement("uiScale", plan.Scale),
                new XElement("textureCompression", false));
            doc.Save(prefs);
            var expected = new UiRequest(stage.RunId, stage.Profile, language, plan, previous?.Actual.Output, stage.Version,
                stage.AssemblyPath, stage.DllSha256, stage.ProbeSha256, Hash(Path.Combine(fixture.Game, "Mods/Harmony/1.7/Assemblies/0Harmony.dll")));
            Write(Path.Combine(stage.Profile, "ui-request.json"), expected);
            if (previous != null)
                Fixture.CopySave(Path.Combine(folder, previous.Name, "Saves/checkpoint.rws"), stage, expected.Input);
            var info = new ProcessStartInfo(Path.Combine(fixture.Game, "RimWorld.exe"))
            {
                WorkingDirectory = fixture.Game,
                ArgumentList = { "-savedatafolder=" + stage.Profile, "-NoCrashDialog", "-rfe-interface=" + stage.RunId,
                    previous == null ? "-quicktest" : "-rfe-resume" }
            };
            var run = await Program.Execute(info, folder, row.Name, options.Timeout);
            var errors = new[] { ".stdout.txt", ".stderr.txt" }.SelectMany(ext =>
                File.ReadLines(Path.Combine(folder, row.Name + ext))).Where(Verdict.IsGameError).Distinct().ToArray();
            var overlays = errors.Where(s => s.Contains("[Loader Message] loader_get_json: Failed to open JSON file")
                && s.EndsWith(@"\EOSOverlayVkLayer-Win64.json", StringComparison.OrdinalIgnoreCase)).ToList();
            row.Problems.AddRange(errors.Except(overlays).Take(12));
            if (run.Code != 0) row.Problems.Add("Game exited with " + run.Code);
            var actual = row.Actual = JsonSerializer.Deserialize<UiResult>(File.ReadAllText(Path.Combine(stage.Profile, "ui-result.json")));
            row.Problems.AddRange(actual.Failures);
            actual.Warnings.AddRange(overlays.Select(s => "External Vulkan overlay: " + s));
            if (actual.Output != null && Hash(Path.Combine(stage.Profile, "Saves/checkpoint.rws")) != actual.Output)
                row.Problems.Add("Wrong save hash.");
            if (previous != null && (previous.Actual.Pid == run.Pid || actual.State != previous.Actual.State ||
                Hash(RestartPlan.InputPath(stage.Profile)) != previous.Actual.Output))
                row.Problems.Add("Restored state, save or PID mismatch.");
            foreach (var shot in actual.Shots)
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(shot.Name, "^[a-z0-9-]+$")) throw new InvalidDataException("Invalid frame ID.");
                string file = Path.Combine(stage.Profile, shot.Name + ".png");
                try
                {
                    row.Images.Add(shot.Name, Hash(file));
                    row.Pixels.Add(shot.Name, FrameCheck.Inspect(File.ReadAllBytes(file), actual.Width, actual.Height, shot));
                }
                catch (Exception e) { row.Problems.Add(shot.Name + ": " + e.Message); }
            }
            if (row.Pixels.TryGetValue("day", out var day) && row.Pixels.TryGetValue("night", out var night) &&
                day.Luma - night.Luma < 5) row.Problems.Add($"Day/night contrast: {day.Luma} vs {night.Luma}.");
            if (row.Images.Values.Distinct().Count() != row.Images.Count) row.Problems.Add("Identical captures.");
            actual.Verify(expected, run.Pid);
            if (previous == null) CatalogAudit.Compare(folder, stage.Profile, plan.Language, actual);
        }
        catch (Exception e) { row.Problems.Add(e.Message); }
        Console.WriteLine($"{row.Name} {row.Status} {row.Problems.FirstOrDefault()}");
        return row;
    }
}
