using System.Diagnostics;
using System.Text.Json;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
internal static class FilmHooks
{
    internal static Action Tick;
    internal static bool Mark;
    static FilmHooks()
    {
        if (!GenCommandLine.CommandLineArgPassed("rfe-film-map") ||
            !GenCommandLine.CommandLineArgPassed("rfe-machine-tests") ||
            !GenCommandLine.TryGetCommandLineArg("rfe-run", out var id) || !Guid.TryParseExact(id,"N",out _) ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder",out var path) || path != GenFilePaths.SaveDataFolderPath ||
            !File.Exists(Path.Combine(path,"request.json"))) return;
        var h = new Harmony("umanamente.rfe.tests.film");
        HarmonyMethod Hook(string name) => new(typeof(FilmHooks),name);
        h.Patch(AccessTools.Method(typeof(Root_Play), nameof(Root_Play.SetupForQuickTestPlay)),
            prefix: Hook(nameof(Seed)),postfix: Hook(nameof(Resize)));
        if (!GenCommandLine.CommandLineArgPassed("rfe-film")) return;
        h.Patch(AccessTools.Method(typeof(TickManager),nameof(TickManager.DoSingleTick)),postfix: Hook(nameof(Observe)));
        h.Patch(AccessTools.Method(typeof(UIRoot_Play),nameof(UIRoot_Play.UIRootOnGUI)),postfix: Hook(nameof(Calibrate)));
    }
    private static void Seed() => Rand.PushState(FilmPlan.Seed);
    private static void Resize() { Find.GameInitData.mapSize = GenCommandLine.CommandLineArgPassed("rfe-promo") ? PromoPlan.MapSize : 101; Rand.PopState(); }
    private static void Observe() => Tick?.Invoke();
    private static void Calibrate()
    {
        if (!Mark || Event.current.type != EventType.Repaint) return;
        // Two guard cells followed by the low 16 bits of render frame and simulation tick.
        for (int i = 0; i < 34; i++)
        {
            int n = i < 18 ? Time.frameCount : Find.TickManager.TicksGame;
            bool on = i < 2 ? i == 0 : (n & (1 << ((i-2) % 16))) != 0;
            Widgets.DrawBoxSolid(new Rect(12 + i * 12,12,12,18),on ? Color.white : Color.black);
        }
    }
}

public sealed partial class MachineTests
{
    private IEnumerator<int> film;
    private readonly FilmResult footage = new();
    private static string FilmDir => GenFilePaths.SaveDataFolderPath;
    private static int FilmTick => Find.TickManager.TicksGame;
    private FilmPlan Plan => footage.Plan;
    private List<FilmFrame> Frames => footage.Frames;
    private readonly Stopwatch wall = new();
    private StreamWriter journal;
    private bool finished;
    private int focusFrame = -1;
    private string phase = "ready";

    private void UpdateFilm()
    {
        if (finished) return;
        try
        {
            if (footage.Error == null && film.MoveNext()) return;
        }
        catch (Exception e) { footage.Error = e.ToString(); }
        finished = true;
        FilmHooks.Tick = null;
        journal?.Dispose();
        RunRequest.Write(Path.Combine(FilmDir,"film.json"),footage);
        Report(footage.Error ?? "END FILM");
        Application.Quit();
    }

    private void Signal(string name,string detail)
    {
        var e = new FilmEvent(name,FilmTick,Time.frameCount,Frames.Count,detail);
        footage.Events.Add(e);
        Report($"EVENT {name} tick={e.Tick} frame={e.NextFrame} {detail}");
        if (name == Plan.Focus) focusFrame = Frames.Count;
        phase = name;
    }

    private void Take(List<FilmFrame> frames,bool marker = false)
    {
        int n = frames.Count;
        var file = marker ? $"sync{n:D2}.png" : FilmResult.FileName(n);
        if (n >= 12 && !File.Exists(Path.Combine(FilmDir,frames[n-12].File)))
            throw new IOException("Screenshot backlog exceeds twelve requests.");
        var f = new FilmFrame(n,Time.frameCount,wall.Elapsed.TotalSeconds,n > 0 ? frames[^1].After : FilmTick,FilmTick,
            Find.TickManager.CurTimeSpeed.ToString(),phase,footage.Events.Count,ReadCycle(),Cargo(),file);
        frames.Add(f);
        ScreenCapture.CaptureScreenshot(Path.Combine(FilmDir,file));
    }

    private IEnumerable<int> Capture(string id)
    {
        var (_,build) = IdentifyRun(id);
        footage.Build = build;
        footage.Harmony = RunRequest.Hash(typeof(Harmony).Assembly.Location);
        footage.Plan = JsonSerializer.Deserialize<FilmPlan>(File.ReadAllText(Path.Combine(FilmDir,"plan.json")));
        Plan.Validate();
        var tm = Find.TickManager;
        tm.Pause();
        DebugSettings.enableStoryteller = false;
        Find.UIRoot.screenshotMode.Active = true;
        Find.CameraDriver.config.sizeRange = new FloatRange(2f,60f);
        wall.Start();
        for (int i = 0; i < 30; i++) yield return 0;
        footage.Width = Screen.width;
        footage.Height = Screen.height;
        footage.Scale = Prefs.UIScale;
        if (Screen.width != FilmPlan.Width || Screen.height != FilmPlan.Height || Prefs.UIScale != 1)
            throw new InvalidDataException($"Screen {Screen.width}x{Screen.height} scale {Prefs.UIScale}");
        FilmHooks.Mark = true;
        foreach (var speed in new[] {TimeSpeed.Normal,TimeSpeed.Superfast,TimeSpeed.Paused})
        {
            tm.CurTimeSpeed = speed;
            for (int k = 0; k < 8; k++) yield return 0;
            for (int k = 0; k < 3; k++) { Take(footage.Calibration,true); yield return 0; }
        }
        FilmHooks.Mark = false;
        tm.Pause();
        RecoveryClock(Logistics.Duplex);
        map = Find.CurrentMap;
        map.weatherManager.TransitionTo(DefDatabase<WeatherDef>.GetNamed("Clear"));
        map.Biome.constantOutdoorTemperature = 21;
        foreach (var c in CellRect.CenteredOn(map.Center,24)) map.snowGrid.SetDepth(c,0);
        Rand.PushState(FilmPlan.Seed);
        try { PrepareShot(); }
        finally { Rand.PopState(); }
        Find.Selector.ClearSelection();
        Find.CameraDriver.SetRootPosAndSize(At(Plan.X,Plan.Z).ToVector3Shifted(),Plan.Zoom);
        for (int i = 0; i < 45; i++) yield return 0;
        var center = At(Plan.X,Plan.Z).ToVector3Shifted().MapToUIPosition();
        footage.Camera = $"center={center} size={Find.CameraDriver.RootSize} cell={Find.CameraDriver.CellSizePixels}";
        footage.Hidden = Find.UIRoot.screenshotMode.Active;
        Check(footage.Hidden && Math.Abs(center.x - Screen.width/2f) < 3 && Math.Abs(center.y - Screen.height/2f) < 3 &&
            Math.Abs(Find.CameraDriver.RootSize - Plan.Zoom) < .05f,footage.Camera);
        Signal("ready","Camera settled");
        int start = FilmTick;
        int stage = -1;
        double next = wall.Elapsed.TotalSeconds;
        while (true)
        {
            if (wall.Elapsed.TotalSeconds < next) { yield return 0; continue; }
            if (Frames.Count == Plan.Lead)
            {
                StartAction();
                if (Plan.Scene != "belts") tm.CurTimeSpeed = TimeSpeed.Normal;
            }
            if (Plan.Scene == "belts")
            {
                int n = Frames.Count;
                int index = 0;
                while (n >= Plan.Timeline[index].Frames) n -= Plan.Timeline[index++].Frames;
                if (stage != index)
                {
                    stage = index;
                    var part = Plan.Timeline[index];
                    tm.CurTimeSpeed = Enum.Parse<TimeSpeed>(part.Speed);
                    Signal(part.Name,$"{part.Speed} x{tm.TickRateMultiplier}");
                    // Let the actual renderer publish the new phase before sampling it.
                    yield return 0;
                }
            }
            if (Frames.Count >= Plan.Limit)
                throw new TimeoutException($"Event {Plan.Focus} absent by frame {Frames.Count}");
            Take(Frames);
            next += 1d/Plan.Fps;
            if (Plan.Scene == "belts" ? Frames.Count == Plan.Limit : focusFrame >= 0 && Frames.Count > focusFrame + Plan.Tail)
                break;
            yield return 0;
        }
        if (Plan.Scene == "S02a")
        {
            while (!duplexDone && FilmTick - start < 600) yield return 0;
            Check(duplexDone,"All four deliveries completed");
        }
        FilmHooks.Tick = null;
        tm.Pause();
        FinishAction();
        var last = Path.Combine(FilmDir,Frames[^1].File);
        long length = -1;
        int stable = 0;
        double end = wall.Elapsed.TotalSeconds + 8;
        while (stable < 5 && wall.Elapsed.TotalSeconds < end)
        {
            yield return 0;
            if (!File.Exists(last)) continue;
            long now = new FileInfo(last).Length;
            stable = now == length && now > 0 ? stable + 1 : 0;
            length = now;
        }
        Check(stable == 5,"Last PNG written and stable");
        footage.Complete = true;
        footage.VerifySequence();
    }
}
