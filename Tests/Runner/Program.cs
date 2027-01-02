using System.Diagnostics;
using System.Text;

namespace RimFactory.MachineTests;

internal sealed record Options
{
    public string Game = Environment.GetEnvironmentVariable("RIMWORLD_DIR");
    public string Harmony = Environment.GetEnvironmentVariable("HARMONY_DIR");
    public string Package, ExpectedHash;
    public int[] Issues = Verdict.Cases.Keys.Where(k => k is not (Verdict.Timing or Verdict.Gravship or Verdict.ClearingTiming)).ToArray();
    public bool SeparateMaps => Issues.Contains(Recovery.Repair) && Issues.Contains(Recovery.Field);
    public bool Gravship => Issues is [Verdict.Gravship];
    public int[] InitialIssues => SeparateMaps ? Recovery.Initial("R01") : Issues;
    public int Timeout = 180;
    public bool Restart;
    public int? Pair;
    public string Before, After, BeforeHash, AfterHash, Baseline;
    public string Revived, Colony;
    public bool GoldStockpile;
    public bool Compatibility;
    public string CompatibilityLanguage;
    public bool Interface;
    public bool Video;
    public bool Demo;
    public bool Belts;
    public bool Promo;
    public readonly List<string> Shots = [];
    public string Reencode;
    public readonly List<string> Screens = [];
    public readonly List<string> Packages = [], Profiles = [];
    public int Repeat = 1;

    public Options(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--video") { Video = true; continue; }
            if (args[i] == "--colony") { Demo = true; continue; }
            if (args[i] == "--promo") { Promo = true; continue; }
            if (args[i] == "--belts") { Belts = true; continue; }
            if (args[i] == "--interface")
            {
                Interface = true;
                continue;
            }
            if (args[i] == "--compatibility")
            {
                Compatibility = true;
                continue;
            }
            if (args[i] == "--gold-stockpile")
            {
                GoldStockpile = true;
                continue;
            }
            if (args[i] == "--recovery")
            {
                if (args.Any(a => a is "--issue" or "--restart" or "--pair" or "--logistics"))
                    throw new ArgumentException("--recovery is a separate suite.");
                Issues = Recovery.Initial(i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[++i] : "all");
                continue;
            }
            if (args[i] == "--logistics")
            {
                if (args.Contains("--issue") || args.Contains("--restart") || args.Contains("--pair"))
                    throw new ArgumentException("--logistics is a separate suite.");
                Issues = Logistics.Cases.Keys.ToArray();
                continue;
            }
            if (args[i] == "--restart")
            {
                Restart = true;
                continue;
            }
            string value = i + 1 < args.Length ? args[i + 1] : throw new ArgumentException($"Missing value for {args[i]}");
            switch (args[i])
            {
                case "--game": Game = Path.GetFullPath(value); break;
                case "--shot": Shots.Add(value); break;
                case "--reencode" when Guid.TryParseExact(value,"N",out var take): Reencode = take.ToString("N"); break;
                case "--screen" when DisplayPlan.All.Any(p => p.Name == value): Screens.Add(value); break;
                case "--compat-language" when DisplayPlan.All.Any(p => p.Language == value): CompatibilityLanguage = value; break;
                case "--mod-dir": Packages.Add(Path.GetFullPath(value)); break;
                case "--profile" when Matrix.Names.Contains(value) || value.StartsWith("mod-"): Profiles.Add(value); break;
                case "--harmony": Harmony = Path.GetFullPath(value); break;
                case "--package": Package = Path.GetFullPath(value); break;
                case "--migration": Revived = Path.GetFullPath(value); break;
                case "--case" when Migration.Cases.Contains(value) || value == Migration.Stone: Colony = value; break;
                case "--dll-sha256": ExpectedHash = value; break;
                case "--pair" when value == "938": Pair = 938; break;
                case "--before": Before = Path.GetFullPath(value); break;
                case "--after": After = Path.GetFullPath(value); break;
                case "--before-sha256": BeforeHash = value; break;
                case "--after-sha256": AfterHash = value; break;
                case "--baseline" when Guid.TryParseExact(value, "N", out var id): Baseline = id.ToString("N"); break;
                case "--repeat" when int.TryParse(value, out int count) && count > 0: Repeat = count; break;
                case "--timeout" when int.TryParse(value, out int seconds) && seconds > 0: Timeout = seconds; break;
                case "--issue" when int.TryParse(value, out int issue) && Verdict.Cases.ContainsKey(issue): Issues = [issue]; break;
                default: throw new ArgumentException($"Unknown option or invalid value: {args[i]} {value}");
            }
            i++;
        }
        if ((Video || Reencode != null) && (args.Any(a => a is "--issue" or "--restart" or "--logistics" or "--recovery"
            or "--pair" or "--migration" or "--compatibility" or "--interface") || Reencode != null &&
            (Video || Package != null || ExpectedHash != null || Shots.Count == 0))) throw new ArgumentException("Use --video or --reencode ID --shot NAME separately.");
        if ((Demo ? 1 : 0) + (Belts ? 1 : 0) + (Promo ? 1 : 0) > 1 || (Demo || Belts || Promo) && args.Any(a => a is "--issue" or "--restart" or "--logistics" or "--recovery" or "--pair" or "--migration"
            or "--compatibility" or "--interface" or "--video" or "--reencode")) throw new ArgumentException("--colony, --belts and --promo are separate suites.");
        if (!Video && !Demo && !Promo && Reencode == null && Shots.Count > 0) throw new ArgumentException("--shot requires --video, --colony, --promo or --reencode.");
        if (Interface && args.Any(a => a is "--issue" or "--restart" or "--logistics" or "--recovery" or "--pair" or "--migration" or "--compatibility"))
            throw new ArgumentException("--interface is a separate suite.");
        if (!Interface && Screens.Count > 0) throw new ArgumentException("--screen requires --interface.");
        if (!Compatibility && CompatibilityLanguage != null) throw new ArgumentException("--compat-language requires --compatibility.");
        if (!Compatibility && (Packages.Count + Profiles.Count > 0))
            throw new ArgumentException("--mod-dir and --profile require --compatibility.");
        if (Compatibility && args.Any(a => a is "--issue" or "--restart" or "--logistics" or "--recovery" or "--pair" or "--migration"))
            throw new ArgumentException("--compatibility is a separate suite.");
        if (Restart && Issues.Length == 1) throw new ArgumentException("--restart requires all three machines. Omit --issue.");
        if (Revived != null && args.Any(a => a is "--issue" or "--restart" or "--logistics" or "--recovery" or "--pair" or "--repeat"))
            throw new ArgumentException("--migration is a separate suite.");
        if (Revived == null && Colony != null) throw new ArgumentException("--case requires --migration.");
        if (GoldStockpile && (Revived == null || Colony is not ("combined" or "D-MIG-02")))
            throw new ArgumentException("--gold-stockpile requires --migration with --case D-MIG-02 or combined.");
        if (Pair != null)
        {
            if (Before == null || After == null || Restart || Issues.Length == 1 || Package != null || ExpectedHash != null)
                throw new ArgumentException("Use --pair 938 with --before and --after, without --issue, --restart or --package.");
            Issues = [Pair.Value];
        }
        else if (Before != null || After != null || BeforeHash != null || AfterHash != null || Baseline != null && Revived == null || args.Contains("--repeat"))
            throw new ArgumentException("Pair options require --pair 938.");
    }
}

internal static class Program
{
    private static async Task PreparePackage(string root, string folder)
    {
        var build = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root,
            ArgumentList = { "build", "Build/ProjectRimFactory.csproj", "-c", "Release", "-t:Package" }
        };
        if ((await Execute(build, folder, "package", 180)).Code != 0)
            throw new InvalidOperationException("Package build failed. See package.stdout.txt and package.stderr.txt.");
    }

    private static async Task<int> Main(string[] args)
    {
        if (args is ["--help"])
        {
            Console.WriteLine("Run all three headless machine tests or select one issue.\n" +
                "dotnet run --project Tests/Runner -c Release -- [--issue 938|953|935|215|183|729|464|740|890|895|1|2|3|4|5|6|20 | --restart | --logistics | --recovery [R01|D01]] " +
                "[--package DIR_OR_ZIP] [--dll-sha256 HEX] [--game DIR] [--harmony DIR] [--timeout SECONDS]\n" +
                "dotnet run --project Tests/Runner -c Release -- --pair 938 --before DIR_OR_ZIP --after DIR_OR_ZIP " +
                "[--before-sha256 HEX] [--after-sha256 HEX] [--repeat N] [--baseline RUN_ID]\n" +
                "dotnet run --project Tests/Runner -c Release -- --migration REVIVED_300_DIR " +
                "[--case D-MIG-01|D-MIG-02|D-MIG-03|D-MIG-04|combined|D-MIG-03-stone] [--baseline RUN_ID] [--gold-stockpile]\n" +
                "dotnet run --project Tests/Runner -c Release -- --compatibility [--mod-dir DIR]... [--profile NAME]... [--compat-language LANGUAGE]\n" +
                "Profiles: " + string.Join(", ", Matrix.Names) + "\n" +
                "  Every mod folder also gets the profile mod-PACKAGE_ID: the test factory next to that mod and the mods it requires.\n" +
                "dotnet run --project Tests/Runner -c Release -- --interface [--screen NAME]...\n" +
                "Screens: " + string.Join(", ", DisplayPlan.All.Select(p => p.Name)) + "\n" +
                "dotnet run --project Tests/Runner -c Release -- --catalogs [--package DIR_OR_ZIP]\n" +
                "  Evaluates and verifies the current checkout's Release sources. External packages are read without rebuilding.\n" +
                "dotnet run --project Tests/Runner -c Release -- --docs [--write]\n" +
                "  Checks links and device articles. --write regenerates the device data and catalog.\n" +
                "dotnet run --project Tests/Runner -c Release -- --coverage\n" +
                "  Runs the unit and performance tests and reports the covered lines and branches of the mod.\n" +
                "dotnet run --project Tests/Runner -c Release -- --review-regressions RUN_ID\n" +
                "dotnet run --project Tests/Runner -c Release -- --video [--shot overview|transfer|belts|terminal|drone]...\n" +
                "dotnet run --project Tests/Runner -c Release -- --reencode RUN_ID --shot NAME\n" +
                "dotnet run --project Tests/Runner -c Release -- --colony [--shot NAME]...\n" +
                "dotnet run --project Tests/Runner -c Release -- --belts\n" +
                "dotnet run --project Tests/Runner -c Release -- --promo [--shot NAME]...\n" +
                "  Requires the Biotech expansion. Takes: " + string.Join(", ",PromoPlan.Takes));
            return 0;
        }
        string root = Directory.GetCurrentDirectory();
        if (!File.Exists(Path.Combine(root, "Tests/Projects/Integration/MachineTests.csproj")))
        {
            Console.Error.WriteLine("Run from the repository root.");
            return 2;
        }

        if (args is ["--docs"] or ["--docs", "--write"]) return DocsAudit.Run(root, args.Length == 2);

        string id = Guid.NewGuid().ToString("N");
        var folder = Path.Combine(root, "artifacts", "machine-tests", id);
        if (Directory.Exists(folder)) throw new IOException("Run directory already exists.");
        Directory.CreateDirectory(folder);
        Console.WriteLine($"Run: {folder}");
        var start = DateTime.UtcNow;
        string status = "INFRA_ERROR";
        string error = null;
        GameResult result = null;
        List<GameResult> additionalRuns = [];
        Queue<RunRequest> pending = new();
        RunRequest request = null;
        Options options = null;
        int? exitCode = null;
        List<string> logErrors = [];
        List<RestartResult> stages = [];
        List<string> differences = [];
        string zipHash = null;
        var work = Path.Combine(folder, "work");
        bool canCleanUp = true;
        try
        {
            if (args is ["--catalogs"] or ["--catalogs", "--package", _])
            {
                if (args.Length == 1) await PreparePackage(root, folder);
                var catalogPackage = args.Length == 1 ? Path.Combine(root, "artifacts/package/RimFactoryEvolved") : Path.GetFullPath(args[2]);
                try
                {
                    var resolved = CatalogAudit.ResolvePackage(catalogPackage, Path.Combine(work, "catalog-package"));
                    int code = CatalogAudit.Run(resolved, folder, root, packageInput: catalogPackage);
                    UiRegressions.Review(folder,folder);
                    return code;
                }
                finally { CleanUp(folder, work); }
            }
            if (args is ["--coverage"])
            {
                try { return await CoverageReport.Run(root, folder, async (test, name) => (await Execute(test, folder, name, 600)).Code); }
                finally
                {
                    CleanUp(folder, work);
                    // The measured build also packages itself. Put the optimized package back.
                    await PreparePackage(root, folder);
                }
            }
            if (args is ["--review-regressions", var before] && Guid.TryParseExact(before, "N", out var previous))
                return KnownRegressions.Review(Path.Combine(root, "artifacts", "machine-tests", previous.ToString("N")), folder);
            options = new Options(args);
            if (options.Gravship && !Directory.Exists(Path.Combine(options.Game ?? Fixture.FindGame(), "Data/Odyssey")))
            {
                Console.WriteLine("SKIPPED This case needs the Odyssey expansion, and the game folder does not have it.");
                return 0;
            }
            if (options.Package == null && options.Reencode == null) await PreparePackage(root, folder);
            if (options.Reencode != null) return await new VideoRunner(root,folder,options).Run(null);
            var fixture = new Fixture(root, folder, options);
            if (File.Exists(options.Package)) zipHash = RunRequest.Hash(options.Package);
            Directory.CreateDirectory(work);
            // Map the random intermediate directory first so equal inputs yield identical assemblies.
            var build = new ProcessStartInfo("dotnet")
            {
                ArgumentList = { "build", options.Revived == null ? "Tests/Projects/Integration" : "Tests/Projects/Migration", "-c", "Release", "--artifacts-path",
                    Path.Combine(work, "build"), "-p:MachineModOutput=" + Path.Combine(work, "mod") + "/",
                    $"-p:PathMap={work}=/_/work%2C{root}=/_/",
                    "-o", Path.Combine(work, "bin") }
            };
            if ((await Execute(build, folder, "build", 180)).Code != 0)
                throw new InvalidOperationException("Build failed. See build.stdout.txt and build.stderr.txt.");

            if (options.Demo || options.Belts || options.Promo)
            {
                int code = await new ColonyRunner(root,folder,options).Run(zipHash);
                CleanUp(folder, work);
                return code;
            }
            if (options.Video)
            {
                int code = await new VideoRunner(root,folder,options).Run(zipHash);
                CleanUp(folder, work);
                return code;
            }
            if (options.Interface)
            {
                int code = await new InterfaceRunner(root, folder, options).Run(zipHash);
                CleanUp(folder, work);
                return code;
            }
            if (options.Compatibility)
            {
                int code = await new CompatibilityRunner(root, folder, options).Run(start, zipHash);
                KnownRegressions.Review(folder, folder);
                CleanUp(folder, work);
                return code;
            }
            if (options.Revived != null)
            {
                var code = await new MigrationRunner(root, folder, options).Run(start, zipHash);
                if (File.Exists(Path.Combine(folder,"result.json"))) KnownRegressions.Review(folder, folder);
                CleanUp(folder, work);
                return code;
            }
            if (options.Pair != null)
            {
                var runner = new PairRunner(root, folder, options);
                var code = await runner.Run(start);
                if (runner.CanCleanUp) CleanUp(folder, work);
                return code;
            }

            request = fixture.Prepare();
            if (zipHash != null && RunRequest.Hash(options.Package) != zipHash)
                throw new InvalidDataException("Package archive changed while staging.");
            var files = fixture.Manifest();
            RunRequest.Write(Path.Combine(folder, "manifest.json"), files);
            Console.WriteLine($"Starting RimWorld {request.Version}, DLL {request.DllSha256}");
            var stage = request;
            // Clearing a map does not remove historical messages referring to the old worktables.
            // Start the field group on its own quick-test map, using the same staged binaries.
            if (options.SeparateMaps)
                pending.Enqueue(request with { Issues = Recovery.Initial("D01"), Profile = Path.Combine(folder, "D01") });
            while (true)
            {
                string name = stage.Restart?.Name ?? stage.Resume?.Name ?? (stage == request ? "game" : "D01");
                var game = GameStart(fixture, stage);
                Console.WriteLine($"Starting {name}");
                canCleanUp = false;
                var run = await Execute(game, folder, name, options.Timeout);
                canCleanUp = true;
                exitCode = run.Code;
                logErrors.AddRange(new[] { name + ".stdout.txt", name + ".stderr.txt" }
                    .SelectMany(file => File.ReadLines(Path.Combine(folder, file)))
                    .Where(Verdict.IsGameError).Take(20).Select(line => $"{name}: {line}"));
                if (exitCode != 0)
                {
                    status = "CRASH";
                    throw new InvalidOperationException($"{name} exited with code {exitCode}.");
                }

                var after = fixture.Manifest();
                if (files.Count != after.Count || files.Any(pair => after.GetValueOrDefault(pair.Key) != pair.Value))
                    throw new InvalidDataException("Staged package changed during the run.");
                if (stage.Restart == null)
                {
                    var batch = Verdict.Read(stage.Profile, stage, run.Pid);
                    if (result == null) result = batch;
                    else
                    {
                        if (result.Build.Pid == run.Pid || additionalRuns.Any(b => b.Build.Pid == run.Pid))
                            throw new InvalidDataException("Reused recovery process.");
                        additionalRuns.Add(batch);
                    }
                    if (stage.Resume is { } input && RunRequest.Hash(RestartPlan.InputPath(stage.Profile)) != input.Sha256)
                        throw new InvalidDataException("Recovery input changed during replay.");
                    foreach (var test in batch.Cases.Where(c => c.Passed && c.Checkpoint != null))
                    {
                        var save = test.Checkpoint;
                        var next = request with { Issues = [save.Continuation], Profile = Path.Combine(folder, save.Name), Resume = save };
                        Fixture.CreateProfile(next);
                        Fixture.CopySave(save.PathIn(stage.Profile), next, save.Sha256);
                        pending.Enqueue(next);
                    }
                    if (!pending.TryDequeue(out stage)) break;
                    if (stage.Resume == null) Fixture.CreateProfile(stage);
                    continue;
                }
                var observed = RestartVerdict.Read(stage, run.Pid, stages);
                stages.Add(observed);
                differences.AddRange(RestartVerdict.Compare(observed, stages[0]));
                Console.WriteLine($"{name} PID={run.Pid} ticks={observed.Samples.First().Tick}..{observed.Samples.Last().Tick}");
                if (observed.Step == 2) break;
                stage = fixture.Continue(stage, observed);
            }
            foreach (var observed in stages) RestartVerdict.VerifyFiles(observed);
            status = result?.Cases.Any(c => !c.Passed) == true || additionalRuns.Any(g => g.Cases.Any(c => !c.Passed))
                || differences.Count > 0 || logErrors.Count > 0 ? "FAIL" : "PASS";
        }
        catch (TimeoutException e)
        {
            canCleanUp = true;
            status = "TIMEOUT";
            error = e.Message;
        }
        catch (Exception e)
        {
            error = e.Message;
        }

        var package = options?.Package ?? "checkout";
        var finished = DateTime.UtcNow;
        if (options?.Compatibility == true && File.Exists(Path.Combine(folder, "result.json")))
        {
            Console.Error.WriteLine($"{status} {error}");
            File.WriteAllText(Path.Combine(folder, "incomplete.txt"), $"{status} {error}");
            if (canCleanUp) CleanUp(folder, work);
            return 2;
        }
        RunRequest.Write(Path.Combine(folder, "result.json"), new
        {
            RunId = id, Status = status, StartedUtc = start, FinishedUtc = finished, Package = package,
            ZipSha256 = zipHash, Issues = options?.Issues, Expected = request, Actual = result,
            GameExitCode = exitCode, LogErrors = logErrors, Error = error, Stages = stages, Differences = differences,
            AdditionalRuns = additionalRuns
        });
        var summary = new StringBuilder($"# Machine regressions — {status}\n\nRun `{id}` · {start:u} · {(finished - start).TotalSeconds:F1} s\n\n");
        summary.AppendLine($"Input `{package}`  ");
        if (zipHash != null) summary.AppendLine($"ZIP SHA-256 `{zipHash}`  ");
        if (request != null) summary.AppendLine($"Expected DLL SHA-256 `{request.DllSha256}`  ");
        foreach (var batch in new[] { result }.Concat(additionalRuns).Where(b => b != null))
        {
            var profile = Path.GetFileName(batch.Build.Profile);
            summary.AppendLine($"\nLoaded DLL SHA-256 `{batch.Build.DllSha256}`  ");
            string log = profile == "profile" ? "game" : profile;
            summary.AppendLine($"RimWorld {batch.Build.Version} · Evolved {batch.Build.ModVersion} · PID {batch.Build.Pid} · " +
                $"[{profile}]({profile}/game-result.json) · [log]({log}.stdout.txt)");
            foreach (var test in batch.Cases)
            {
                var scenario = Logistics.Scenario(test.Issue);
                string name = scenario?.Name ?? $"#{test.Issue} {Verdict.Cases[test.Issue].Name}";
                string title = $"{name} — {(test.Passed ? "PASS" : "FAIL")} ({test.Ticks} ticks)";
                Console.WriteLine(title);
                summary.AppendLine($"\n## {title}\n");
                if (scenario != null)
                    summary.AppendLine($"[Trace]({profile}/{scenario.File}) · {test.AuditedTicks} ticks audited\n");
                if (test.Checkpoint is { } save)
                    summary.AppendLine($"[Save at +{save.Offset}]({profile}/Saves/{save.Name}.rws) · SHA-256 `{save.Sha256}`\n");
                foreach (var check in test.Checks)
                    summary.AppendLine($"- {(check.Passed ? "PASS" : "**FAIL**")} {check.Detail}");
                if (test.Error != null) summary.AppendLine($"\n```text\n{test.Error}\n```");
            }
        }
        if (options?.Restart == true) RestartSummary.Append(summary, folder, stages, differences);
        if (error != null) summary.AppendLine($"\n**{status}** {error}");
        if (logErrors.Count > 0) summary.AppendLine("\n## Game log errors\n\n```text\n" + string.Join("\n", logErrors) + "\n```");
        var reports = new[] { "result.json", "manifest.json", "profile/results.txt", "profile/game-result.json",
                              "game.stdout.txt", "game.stderr.txt", "build.stdout.txt", "build.stderr.txt" };
        summary.AppendLine("\n" + string.Join(" · ", reports.Where(path => File.Exists(Path.Combine(folder, path)))
            .Select(path => $"[{path}]({path})")));
        File.WriteAllText(Path.Combine(folder, "summary.md"), summary.ToString());
        Console.WriteLine($"{status} {error ?? differences.FirstOrDefault() ?? logErrors.FirstOrDefault()}\nReport: {Path.Combine(folder, "summary.md")}");

        if (canCleanUp) CleanUp(folder, work);
        return status == "PASS" ? 0 : status == "FAIL" ? 1 : 2;
    }

    internal static ProcessStartInfo GameStart(Fixture fixture, RunRequest stage)
    {
        bool resume = stage.Restart?.Step > 0 || stage.Pair?.InputSha256 != null || stage.Resume != null;
        var game = new ProcessStartInfo(Path.Combine(fixture.Game, "RimWorld.exe"))
        {
            WorkingDirectory = fixture.Game,
            ArgumentList = { "-headless", resume ? "-rfe-resume" : "-quicktest", "-rfe-machine-tests",
                "-rfe-run=" + stage.RunId, "-savedatafolder=" + stage.Profile, "-NoCrashDialog" }
        };
        if (stage.Pair != null) game.ArgumentList.Add("-rfe-pair");
        if (stage.Issues.All(Recovery.Cases.ContainsKey)) game.ArgumentList.Add("-rfe-recovery");
        return game;
    }

    private static void CleanUp(string folder, string work)
    {
        // Only the newly allocated per-run workspace. Preserve the profile and all evidence outside it.
        if (Directory.Exists(work) && Directory.GetParent(work).FullName == folder)
        {
            try { Directory.Delete(work, recursive: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Temporary files retained: {e.Message}");
            }
        }
    }

    internal static async Task<(int Code, int Pid)> Execute(ProcessStartInfo info, string folder, string name, int seconds,
        Func<Process, bool> completed = null)
    {
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.WindowStyle = ProcessWindowStyle.Hidden;
        info.RedirectStandardOutput = info.RedirectStandardError = true;
        using var output = File.Open(Path.Combine(folder, name + ".stdout.txt"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var errors = File.Open(Path.Combine(folder, name + ".stderr.txt"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var process = Process.Start(info);
        var stdout = process.StandardOutput.BaseStream.CopyToAsync(output);
        var stderr = process.StandardError.BaseStream.CopyToAsync(errors);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        try
        {
            if (completed != null)
            {
                while (!process.HasExited && !completed(process)) await Task.Delay(750, timeout.Token);
                if (!process.HasExited)
                {
                    // A probe-free game has no scripted Quit. Stop only our own process after observing progress.
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync();
                    return (0, process.Id);
                }
            }
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw new TimeoutException($"{name} exceeded {seconds} s.");
        }
        catch
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw;
        }
        finally
        {
            await Task.WhenAll(stdout, stderr);
        }
        return (process.ExitCode, process.Id);
    }
}
