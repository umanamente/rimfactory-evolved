using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using static RimFactory.MachineTests.RunRequest;

namespace RimFactory.MachineTests;

internal sealed partial class VideoRunner(string root,string folder,Options options)
{
    private readonly Fixture fixture = new(root,folder,options,"video");
    private readonly List<TakeResult> takes = [];
    private RunRequest request;
    private string harmony;
    private string origin;
    private GameResult control;
    private string controlError;

    internal sealed record TakeResult(string Id)
    {
        public string CaptureStatus { get; set; } = "PENDING";
        public string VideoStatus { get; set; } = "PENDING";
        public string Error { get; set; }
        public List<string> Warnings { get; } = [];
        public int Count { get; set; }
        public int Poster { get; set; }
        public string SourceHash { get; set; }
        public string ClipHash { get; set; }
        public string PosterHash { get; set; }
        public string Encoder { get; set; }
        public string Camera { get; set; }
        public string Gpu { get; set; }
        public string ModVersion { get; set; }
        public List<FilmEvent> Events { get; set; } = [];
        public double Duration { get; set; }
        public Dictionary<string,string> Checks { get; } = [];
    }

    internal async Task<int> Run(string zip)
    {
        origin = options.Reencode == null ? folder : Path.Combine(root,"artifacts","machine-tests",options.Reencode);
        string scenes = Path.Combine(options.Reencode == null ? Path.Combine(root,"Tests/Projects/Integration") : origin,"Scenes.json");
        var plans = JsonSerializer.Deserialize<FilmPlan[]>(File.ReadAllText(scenes));
        foreach (var plan in plans) plan.Validate();
        if (plans.Select(p => p.Id).Distinct().Count() != plans.Length || options.Shots.Distinct().Count() != options.Shots.Count ||
            options.Shots.Except(plans.Select(p => p.Id)).Any())
            throw new ArgumentException("Unknown or duplicate shot in the catalog.");
        File.Copy(scenes,Path.Combine(folder,"Scenes.json"));
        var selected = plans.Where(p => options.Shots.Count == 0 || options.Shots.Contains(p.Id)).ToList();
        Dictionary<string,string> files = null;
        if (options.Reencode == null)
        {
            long required = selected.Sum(s => s.Limit + 9) * (long)FilmPlan.Width * FilmPlan.Height * 4 + 4_000_000_000L;
            if (new DriveInfo(Path.GetPathRoot(folder)).AvailableFreeSpace < required)
                throw new IOException("Insufficient disk space for private game copy and PNG sequence.");
            request = fixture.Prepare() with { Issues = selected.Any(s => s.Scene == "S02a") ? [Logistics.Duplex] : [] };
            if (zip != null && Hash(options.Package) != zip) throw new InvalidDataException("Package changed while staging.");
            files = fixture.Manifest();
            harmony = Hash(Path.Combine(fixture.Game,"Mods/Harmony/1.7/Assemblies/0Harmony.dll"));
            Write(Path.Combine(folder,"manifest.json"),files);
            Write(Path.Combine(folder,"capture.json"),new { Request = request, Harmony = harmony, Zip = zip,
                Seed = FilmPlan.Seed, MapSize = 101, Scenes = Hash(Path.Combine(folder,"Scenes.json")), Manifest = Hash(Path.Combine(folder,"manifest.json")) });
            Console.WriteLine($"Game {request.Version}, Evolved {request.DllSha256}");
            if (selected.Any(s => s.Scene == "S02a"))
            {
                try { await Baseline(); }
                catch (Exception e) { controlError = e.Message; Console.WriteLine("Control failed: " + e.Message); }
            }
        }
        else
        {
            using var meta = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(origin,"capture.json")));
            var data = meta.RootElement;
            request = data.GetProperty("Request").Deserialize<RunRequest>();
            harmony = data.GetProperty("Harmony").GetString();
            if (request.RunId != options.Reencode || Hash(scenes) != data.GetProperty("Scenes").GetString() ||
                data.TryGetProperty("Manifest",out var manifest) && Hash(Path.Combine(origin,"manifest.json")) != manifest.GetString())
                throw new InvalidDataException("Capture identity or plans changed.");
            using var previous = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(origin,"video.json")));
            var report = previous.RootElement;
            if (report.GetProperty("Source").GetString() != request.RunId ||
                report.GetProperty("DllSha256").GetString() != request.DllSha256 ||
                report.GetProperty("ControlError").ValueKind != JsonValueKind.Null ||
                report.GetProperty("Status").GetString() == "RUNNING")
                throw new InvalidDataException("Incomplete or inconsistent original recording.");
            foreach (var plan in selected)
            {
                var recorded = report.GetProperty("Takes").EnumerateArray().Single(t => t.GetProperty("Id").GetString() == plan.Id);
                if (recorded.GetProperty("CaptureStatus").GetString() != "PASS" ||
                    recorded.GetProperty("SourceHash").GetString() != Hash(Path.Combine(origin,plan.Id,"film.json")))
                    throw new InvalidDataException("No verified original simulation for " + plan.Id);
            }
        }
        foreach (var p in selected)
        {
            var row = new TakeResult(p.Id);
            takes.Add(row);
            Console.WriteLine($"Starting {p.Id}");
            try
            {
                if (options.Reencode == null) await Record(p,row);
                else CheckLog(p.Id,0,row);
                var dir = Path.Combine(origin,p.Id);
                var path = Path.Combine(dir,"film.json");
                var result = JsonSerializer.Deserialize<FilmResult>(File.ReadAllText(path));
                var stage = Stage(p.Id);
                stage.Verify(result.Build);
                row.Camera = result.Camera;
                row.Gpu = File.ReadLines(Path.Combine(origin,p.Id + ".stdout.txt")).FirstOrDefault(s => s.Contains("Selected GPU"));
                row.ModVersion = result.Build.ModVersion;
                row.Events = result.Events;
                if (result.Build.Pid <= 0 || result.Test?.Issue != (p.Scene == "S02a" ? Logistics.Duplex : 0))
                    throw new InvalidDataException("Missing process or wrong scenario.");
                if (result.Harmony != harmony || JsonSerializer.Serialize(p) != JsonSerializer.Serialize(result.Plan))
                    throw new InvalidDataException("Harmony or plan mismatch.");
                result.VerifySequence();
                if (result.Test?.Passed != true) throw new InvalidDataException("Simulation assertions failed.");
                if (p.Scene == "S02a")
                {
                    Logistics.Cases[Logistics.Duplex].Verify(result.Test,dir);
                    if (control == null && options.Reencode != null)
                    {
                        var stageControl = Stage("control");
                        CheckLog("control",0,null);
                        var prior = JsonSerializer.Deserialize<GameResult>(File.ReadAllText(Path.Combine(stageControl.Profile,"game-result.json")));
                        control = Verdict.Read(stageControl.Profile,stageControl,prior.Build.Pid);
                    }
                    if (control == null || !control.Cases.Single().Passed || !control.Cases.Single().Milestones.SequenceEqual(result.Test.Milestones))
                        throw new InvalidDataException("Missing or failed S02a headless control.");
                    row.Checks["S02a"] = $"Headless {control.Cases.Single().AuditedTicks} and filmed {result.Test.AuditedTicks} audited ticks, same milestones and balance";
                }
                row.Count = result.Frames.Count;
                row.CaptureStatus = "PASS";
                row.SourceHash = Hash(path);
                await Produce(dir,result,row);
            }
            catch (Exception e)
            {
                if (row.CaptureStatus == "PENDING") row.CaptureStatus = "FAIL";
                row.VideoStatus = "FAIL";
                row.Error = e.ToString();
            }
            Console.WriteLine($"{p.Id}: {row.CaptureStatus} / {row.VideoStatus} {row.Error?.Split('\n')[0]}");
            Summary("RUNNING");
        }
        if (files != null)
        {
            var final = fixture.Manifest();
            if (files.Count != final.Count || files.Any(e => final.GetValueOrDefault(e.Key) != e.Value))
                controlError = "Staged mod changed during recording.";
        }
        bool failed = takes.Count == 0 || takes.Any(r => r.VideoStatus != "PASS") || controlError != null;
        Summary(failed ? "FAIL" : "PASS");
        if (!failed)
            Write(Path.Combine(folder,"gallery.json"),new
            {
                Source = request.RunId, request.Version, request.DllSha256, request.ProbeSha256, Harmony = harmony,
                Scenes = Hash(Path.Combine(folder,"Scenes.json")), Manifest = Hash(Path.Combine(origin,"manifest.json")),
                Clips = takes.Select(t => new
                {
                    t.Id, t.ModVersion, t.SourceHash, t.Count, t.Duration, t.Encoder, t.VideoStatus,
                    Plan = selected.Single(p => p.Id == t.Id), FilmPlan.Width, FilmPlan.Height,
                    States = t.Events.Where(e => e.NextFrame < t.Count).Select(e => new {e.Name,e.NextFrame,e.Tick}),
                    Video = t.Id + "/clip.mp4", t.ClipHash, Cover = t.Id + "/poster.webp", t.Poster, t.PosterHash,
                    Edit = t.Id == "belts" ? "Speed captions" : "None"
                })
            });
        return failed ? 1 : 0;
    }

    private RunRequest Stage(string name) => request with
    {
        Profile = Path.Combine(origin,name), Issues = name is "control" or "overview" or "transfer" ? [Logistics.Duplex] : [0]
    };

    private async Task Baseline()
    {
        var stage = Stage("control");
        Fixture.CreateProfile(stage);
        var psi = Program.GameStart(fixture,stage);
        psi.ArgumentList.Add("-rfe-film-map");
        var process = await Program.Execute(psi,folder,"control",options.Timeout);
        CheckLog("control",process.Code,null);
        control = Verdict.Read(stage.Profile,stage,process.Pid);
        if (!control.Cases.Single().Passed) throw new InvalidDataException(control.Cases.Single().Error);
        Console.WriteLine("Headless S02a passed");
    }

    private async Task Record(FilmPlan plan,TakeResult row)
    {
        var stage = Stage(plan.Id);
        Fixture.CreateProfile(stage);
        Write(Path.Combine(stage.Profile,"plan.json"),plan);
        string prefs = Path.Combine(stage.Profile,"Config/Prefs.xml");
        var doc = XDocument.Load(prefs);
        doc.Root.Add(new XElement("langFolderName","English"),new XElement("screenWidth",FilmPlan.Width),
            new XElement("screenHeight",FilmPlan.Height),new XElement("windowedSizeLogical",false),
            new XElement("scaleRelativeToSystem",true),new XElement("ignoreSystemScaling",true),
            new XElement("uiScale",1),new XElement("textureCompression",false));
        doc.Save(prefs);
        var info = Program.GameStart(fixture,stage);
        info.ArgumentList.Remove("-headless");
        info.ArgumentList.Add("-rfe-film-map");
        info.ArgumentList.Add("-rfe-film");
        var process = await Program.Execute(info,folder,plan.Id,options.Timeout);
        CheckLog(plan.Id,process.Code,row);
        var observed = JsonSerializer.Deserialize<FilmResult>(File.ReadAllText(Path.Combine(stage.Profile,"film.json")));
        if (observed.Error != null) throw new InvalidDataException(observed.Error);
        if (observed.Build.Pid != process.Pid) throw new InvalidDataException("Wrong PID.");
    }

    private void CheckLog(string name,int exit,TakeResult row)
    {
        if (exit != 0) throw new InvalidOperationException($"Game exit {exit}");
        foreach (var line in new[] {".stdout.txt",".stderr.txt"}.SelectMany(e => File.ReadLines(Path.Combine(origin,name + e))).Where(Verdict.IsGameError))
        {
            if (row != null && line.Contains("[Loader Message] loader_get_json: Failed to open JSON file") &&
                line.EndsWith(@"\EOSOverlayVkLayer-Win64.json",StringComparison.OrdinalIgnoreCase))
                row.Warnings.Add("External Vulkan overlay: " + line);
            else throw new InvalidDataException(line);
        }
    }

    private void Summary(string status)
    {
        string file = Path.Combine(folder,"video.json");
        Write(file + ".next",new { Status = status, Source = request.RunId,
            request.DllSha256, request.ProbeSha256, request.Version, ControlError = controlError, Takes = takes });
        File.Move(file + ".next",file,true);
        var md = new StringBuilder($"# Scenario capture — {status}\n\nGame {request.Version} · Evolved `{request.DllSha256}` · source `{request.RunId}`\n\n");
        if (controlError != null) md.AppendLine(controlError);
        foreach (var t in takes)
        {
            md.AppendLine($"## {t.Id} · simulation {t.CaptureStatus} · video {t.VideoStatus}\n");
            if (t.VideoStatus == "PASS") md.AppendLine($"[{t.Count} frames, {t.Duration:F2} seconds]({t.Id}/clip.mp4) · [Poster]({t.Id}/poster.webp) · [Contact sheet]({t.Id}/sheet.png)\n");
            foreach (var c in t.Checks) md.AppendLine("- " + c.Key + " " + c.Value);
            foreach (var warning in t.Warnings) md.AppendLine("- Review " + warning);
            if (t.Error != null) md.AppendLine("- " + t.Error.Split('\n')[0]);
        }
        File.WriteAllText(Path.Combine(folder,"summary.md"),md.ToString());
    }
}
