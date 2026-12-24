using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

internal sealed class MigrationRunner(string root, string folder, Options options)
{
    private sealed record Branch(Fixture Fixture, RunRequest Request, Dictionary<string, string> Files);
    private sealed record Stage(string Colony, string Name, string Profile)
    {
        public string Status { get; set; } = "INFRA_ERROR";
        public int Pid { get; set; }
        public int Tick { get; set; }
        public MigrationResult Data { get; set; }
        public List<string> Problems { get; } = [];
        public string File => Migration.Save(Profile);
    }

    private readonly List<Stage> stages = [];
    private Branch old, evolved;
    private Dictionary<string, string> runtime;

    public async Task<int> Run(DateTime start, string zipHash)
    {
        old = Prepare("Revived");
        evolved = Prepare("Evolved");
        if (zipHash != null && Hash(options.Package) != zipHash) throw new InvalidDataException("Changed ZIP.");
        var files = new[] { "RimWorld.exe", "Assembly-CSharp.dll", "Mods/Harmony/1.7/Assemblies/0Harmony.dll" };
        runtime = files.ToDictionary(f => f, f => Hash(Path.Combine(old.Fixture.Game, f)));
        if (old.Request.Version != evolved.Request.Version || old.Request.ProbeSha256 != evolved.Request.ProbeSha256 ||
            files.Any(f => Hash(Path.Combine(evolved.Fixture.Game, f)) != runtime[f]))
            throw new InvalidDataException("Mismatched game, Harmony or observer.");

        Write(Path.Combine(folder, "inputs.json"), new { options.Revived, options.Package, zipHash, options.Baseline, options.GoldStockpile,
            Runtime = runtime, Old = old.Request, Evolved = evolved.Request });
        foreach (var colony in options.Colony == null ? Migration.Cases : new[] { options.Colony })
        {
            var source = await Execute(colony, "original", null);
            // A complete save with a serialization warning is valuable evidence on both sides.
            if (source.Data?.Output == null || source.Tick == 0 || source.Status is "INFRA_ERROR" or "TIMEOUT") continue;
            var control = Execute(colony, "control", source);
            var migration = Execute(colony, "migration", source);
            await Task.WhenAll(control, migration);
            var a = await control;
            var b = await migration;
            Compare(a, b);
            var plain = Execute(colony, "plain-old", source);
            Stage next = null;
            if (b.Data?.Output != null && File.Exists(b.File))
                next = await Execute(colony, "restart1", b);
            await plain;
            var rollback = Execute(colony, "rollback", source);
            if (next?.Data?.Output != null && File.Exists(next.File))
            {
                await Execute(colony, "restart2", next);
                await Execute(colony, "plain-new", next);
            }
            var back = await rollback;
            Compare(a, back);
            if (Hash(source.File) != source.Data.Output) throw new InvalidDataException("Original changed.");
            var failed = stages.FirstOrDefault(s => s.Colony == colony && s.Status != "PASS");
            Console.WriteLine(failed == null ? $"{colony} comparison PASS" :
                $"{colony} comparison FAIL at {failed.Name}: {failed.Problems.FirstOrDefault()}");
        }
        foreach (var branch in new[] { old, evolved })
        {
            var now = branch.Fixture.Manifest();
            if (now.Count != branch.Files.Count || now.Any(p => branch.Files.GetValueOrDefault(p.Key) != p.Value))
                throw new InvalidDataException("Staged package changed.");
        }
        return Report(start);
    }

    private Branch Prepare(string name)
    {
        var fixture = new Fixture(root, folder, options, name);
        var request = fixture.Prepare();
        var manifest = fixture.Manifest();
        Write(Path.Combine(folder, name + ".json"), manifest);
        Console.WriteLine($"{name} {request.Version} {request.DllSha256}");
        return new(fixture, request, manifest);
    }

    private async Task<Stage> Execute(string colony, string name, Stage source)
    {
        var plan = new Migration(colony, name, source?.Data.Output, runtime, options.GoldStockpile);
        var branch = plan.Old ? old : evolved;
        var profile = Path.Combine(folder, colony, name);
        var stage = new Stage(colony, name, profile);
        stages.Add(stage);
        Console.WriteLine($"{colony} starting {name}");
        try
        {
            if (source == null && options.Baseline != null)
            {
                Import(stage, plan);
                return stage;
            }
            var request = branch.Request with { Profile = profile, Issues = [] };
            Fixture.CreateProfile(request, plan.Mods);
            Write(Path.Combine(profile, "migration.json"), plan);
            if (source != null) Fixture.CopySave(source.File, request, plan.Input);
            var start = new ProcessStartInfo(Path.Combine(branch.Fixture.Game, "RimWorld.exe"))
            {
                WorkingDirectory = branch.Fixture.Game,
                ArgumentList = { "-headless", "-savedatafolder=" + profile, "-NoCrashDialog" }
            };
            if (!plan.Plain)
            {
                start.ArgumentList.Add("-rfe-migration=" + request.RunId);
                if (source == null) start.ArgumentList.Add("-quicktest");
            }
            var monitor = plan.Plain ? new PlainGame(request, plan, source.Tick) : null;
            var run = await Program.Execute(start, profile, "game", options.Timeout, plan.Plain ? monitor.Observe : null);
            stage.Pid = run.Pid;
            stage.Problems.AddRange(new[] { "game.stdout.txt", "game.stderr.txt" }
                .SelectMany(f => File.ReadLines(Path.Combine(profile, f))).Where(Verdict.IsGameError).Take(10));
            if (run.Code != 0) throw new InvalidDataException($"Game exit code {run.Code}");
            if (source != null && (Hash(RestartPlan.InputPath(profile)) != plan.Input || Hash(source.File) != plan.Input))
                throw new InvalidDataException("Input changed.");
            if (plan.Plain)
            {
                stage.Tick = monitor.Tick;
                if (stage.Tick < source.Tick + 120)
                    throw new InvalidDataException("Probe-free load or tick evidence missing.");
            }
            else
            {
                var result = Read<MigrationResult>(profile, "observed.json");
                if (result.Error != null) stage.Problems.Add(result.Error);
                plan.Verify(request, result.Build, run.Pid, result.Runtime);
                if (result.Input != plan.Input) throw new InvalidDataException("Wrong save hash.");
                stage.Data = result;
                stage.Problems.AddRange(result.Failures);
                if (result.Error == null)
                {
                    string[] names = source == null ? ["saved"] : name == "migration" ? ["entry", "first", "end", "saved"] :
                        name == "restart1" ? ["entry", "first", "saved"] : ["entry", "first", "end"];
                    if (!result.Samples.Select(s => s.Name).SequenceEqual(names))
                        throw new InvalidDataException("Incomplete sample sequence.");
                    stage.Tick = result.Samples.Last().Tick;
                    if (source != null)
                    {
                        stage.Problems.AddRange(source.Data.Samples.Last().Compare(result.Samples[0], name == "migration")
                            .Select(d => "entry " + d));
                        if (result.Samples[1].Tick != source.Tick + 1 || stage.Tick <= result.Samples[1].Tick)
                            throw new InvalidDataException("Missing first tick or continuation.");
                    }
                    if (plan.Saves && (ValidateSave(stage.File, plan, request.Version) != stage.Tick ||
                        Hash(stage.File) != result.Output)) throw new InvalidDataException("Wrong checkpoint.");
                }
            }
            stage.Status = stage.Problems.Count == 0 ? "PASS" : "FAIL";
        }
        catch (Exception e)
        {
            stage.Problems.Add(e.Message);
            if (e is TimeoutException) stage.Status = "TIMEOUT";
        }
        finally
        {
            Console.WriteLine($"{colony} {name} {stage.Status} pid={stage.Pid} tick={stage.Tick} {stage.Problems.FirstOrDefault()}");
        }
        return stage;
    }

    private void Import(Stage stage, Migration plan)
    {
        var previous = Path.Combine(Directory.GetParent(folder).FullName, options.Baseline, stage.Colony, "original");
        var original = Read<Migration>(previous, "migration.json");
        var data = Read<MigrationResult>(previous, "observed.json");
        var request = Read<RunRequest>(previous, "request.json");
        var priorRoot = Path.Combine(previous, "../..");
        var producer = Read<JsonElement>(priorRoot, "inputs.json").GetProperty("Old").Deserialize<RunRequest>();
        var prior = Read<JsonElement>(priorRoot, "result.json").GetProperty("Stages")
            .EnumerateArray().Single(s => s.GetProperty("Colony").GetString() == stage.Colony &&
                s.GetProperty("Name").GetString() == "original");
        plan.Verify(request, data.Build, prior.GetProperty("Pid").GetInt32(), data.Runtime);
        if (prior.GetProperty("Status").GetString() is not ("PASS" or "FAIL") || original.Colony != stage.Colony ||
            original.Stage != "original" || data.Error != null || data.Failures.Count != 0 ||
            request.Version != old.Request.Version || producer.ProbeSha256 != data.Build.ProbeSha256 ||
            producer.DllSha256 != request.DllSha256 || producer.AssemblyPath != request.AssemblyPath ||
            producer.RunId != request.RunId || data.Samples.Single().Name != "saved" ||
            !JsonElement.DeepEquals(JsonSerializer.SerializeToElement(data), prior.GetProperty("Data")) ||
            data.Samples.Single().Tick != ValidateSave(Migration.Save(previous), plan, request.Version))
            throw new InvalidDataException("Incompatible migration baseline.");
        Directory.CreateDirectory(Path.Combine(stage.Profile, "Saves"));
        foreach (var f in new[] { "migration.json", "request.json", "observed.json", "game.stdout.txt", "game.stderr.txt" })
            File.Copy(Path.Combine(previous, f), Path.Combine(stage.Profile, f));
        File.Copy(Migration.Save(previous), stage.File);
        if (Hash(stage.File) != data.Output) throw new InvalidDataException("Changed original.");
        stage.Data = data;
        // The archived observer created the original only. Both continuations run
        // afresh with today's identical probe, even after instrumentation changes.
        Console.WriteLine($"Imported {stage.Colony} from {request.RunId}, source observer {data.Build.ProbeSha256}");
        stage.Tick = data.Samples.Single().Tick;
        stage.Pid = data.Build.Pid;
        stage.Problems.AddRange(prior.GetProperty("Problems").Deserialize<string[]>());
        stage.Status = prior.GetProperty("Status").GetString();
    }

    private static T Read<T>(string path, string file) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(path, file)));

    private static int ValidateSave(string path, Migration plan, string version)
    {
        var save = XDocument.Load(path).Root;
        var meta = save.Element("meta");
        var game = save.Element("game");
        if (meta.Element("gameVersion")?.Value != version ||
            !meta.Element("modIds").Elements().Select(e => e.Value).SequenceEqual(plan.Mods, StringComparer.OrdinalIgnoreCase) ||
            game.Descendants().Attributes("Class").Any(a => a.Value.Contains("RimFactory.MachineTests")) ||
            plan.Old && game.Descendants().Any(e => e.Name.LocalName is "rfeMachineAccess" or "rfePawnIntake"))
            throw new InvalidDataException("Unexpected mods, test component or Evolved-only fields in save.");
        return (int)game.Element("tickManager").Element("ticksGame");
    }

    private static void Compare(Stage a, Stage b)
    {
        if (a.Data?.Error != null || b.Data?.Error != null || a.Data == null || b.Data == null) return;
        foreach (var sample in a.Data.Samples)
        {
            var other = b.Data.Samples.SingleOrDefault(s => s.Name == sample.Name);
            if (other == null) continue;
            b.Problems.AddRange(sample.Compare(other, b.Name == "migration").Select(d => $"control/{sample.Name} {d}"));
        }
        if (b.Problems.Count > 0 && b.Status == "PASS") b.Status = "FAIL";
    }

    private int Report(DateTime start)
    {
        int exit = stages.Any(s => s.Status is "INFRA_ERROR" or "TIMEOUT") ? 2 :
            stages.Any(s => s.Status != "PASS") || stages.GroupBy(s => s.Colony).Any(g => g.Count() != 8) ? 1 : 0;
        var status = new[] { "PASS", "FAIL", "INFRA_ERROR" }[exit];
        Write(Path.Combine(folder, "result.json"), new { Status = status, StartedUtc = start, FinishedUtc = DateTime.UtcNow, Stages = stages });
        var report = new StringBuilder($"# Revived 3.0.0 → Evolved · {status}\n\nRimWorld {old.Request.Version} · [Inputs](inputs.json) · [Results](result.json)\n\n");
        report.AppendLine($"Revived DLL `{old.Request.DllSha256}`  \nEvolved DLL `{evolved.Request.DllSha256}`\n");
        if (options.Baseline != null) report.AppendLine($"Originals imported from `{options.Baseline}`. Their PIDs refer to that run.\n");
        if (options.GoldStockpile) report.AppendLine("Diagnostic variant with a Critical gold stockpile on the belt output.\n");
        foreach (var group in stages.GroupBy(s => s.Colony))
        {
            var verdict = group.Count() == 8 && group.All(s => s.Status == "PASS") ? "PASS" : "FAIL";
            report.AppendLine($"## {group.Key} · {verdict}\n\nOriginal SHA-256 `{group.First().Data?.Output}`\n");
            foreach (var s in group)
            {
                var path = group.Key + "/" + s.Name;
                var evidence = s.Data != null ? $" · [observations]({path}/observed.json)" :
                    File.Exists(Path.Combine(s.Profile, "clock.json")) ? $" · [clock]({path}/clock.json)" : "";
                report.AppendLine($"- **{s.Status}** [{s.Name}]({path}/game.stdout.txt) · PID {s.Pid} · tick {s.Tick}" + evidence);
                foreach (var p in s.Problems) report.AppendLine($"  - {p.Replace("\n", " ")}");
            }
            report.AppendLine();
        }
        File.WriteAllText(Path.Combine(folder, "summary.md"), report.ToString());
        Console.WriteLine($"{status} {Path.Combine(folder, "summary.md")}");
        return exit;
    }
}
