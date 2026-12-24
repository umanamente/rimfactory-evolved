using HarmonyLib;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

// Run in a disposable graphical profile with -quicktest -rfe-port-names.
// The same test can be run in each supported language. Read port-names.txt.
public sealed class PortNameTests : GameComponent
{
    private static Vector2 cursor = new(20, 160);
    private static string fullName, lastTip;
    private static readonly Dictionary<int, (Rect Area, float Width)> labels = [];
    private readonly List<string> results = [];
    private IEnumerator<int> steps;
    private int delay;
    private bool running, failed;

    public PortNameTests(Game game) { }

    public override void StartedNewGame()
    {
        if (!GenCommandLine.CommandLineArgPassed("rfe-port-names") ||
            !GenCommandLine.CommandLineArgPassed("quicktest") ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) ||
            path != GenFilePaths.SaveDataFolderPath) return;
        var harmony = new Harmony("umanamente.rfe.portnametests");
        HarmonyMethod Hook(string name) => new(typeof(PortNameTests), name);
        var panel = AccessTools.TypeByName("ProjectRimFactory.Storage.UI.Ports.PortWindow");
        harmony.Patch(AccessTools.Method(panel, "LabelAt"), prefix: Hook(nameof(ObserveLabel)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(Input), "mousePosition"), postfix: Hook(nameof(MousePosition)));
        harmony.Patch(AccessTools.Method(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI)), prefix: Hook(nameof(SyncMouse)));
        harmony.Patch(AccessTools.Method(typeof(ActiveTip), nameof(ActiveTip.DrawTooltip)), postfix: Hook(nameof(ObserveTip)));
        running = true;
    }

    public override void GameComponentUpdate()
    {
        if (!running || LongEventHandler.AnyEventNowOrWaiting || Find.CurrentMap == null) return;
        try
        {
            Find.TickManager.Pause();
            if (delay-- > 0) return;
            steps ??= Scenario().GetEnumerator();
            if (steps.MoveNext()) { delay = steps.Current; return; }
        }
        catch (Exception ex) { failed = true; results.Add(ex.ToString()); }
        running = false;
        File.WriteAllLines(Path.Combine(GenFilePaths.SaveDataFolderPath, "port-names.txt"),
            new[] { failed ? "FAIL" : "PASS" }.Concat(results));
        Application.Quit();
    }

    private IEnumerable<int> Scenario()
    {
        var map = Find.CurrentMap;
        results.Add($"{LanguageDatabase.activeLanguage.folderName} {UI.screenWidth}x{UI.screenHeight} @{Prefs.UIScale}");
        var store = (Building_MassStorageUnit)Place("PRF_DigitalStorageUnit_I", -8);
        var port = (Building_StorageUnitIOBase)Place("PRF_IOPort_I", 3);
        port.BoundStorageUnit = store;
        // The concurrent port editor uses a short default name. Exercise a real user-defined name.
        port.RenamableLabel = port.BaseLabel + " 0123456789";
        fullName = port.RenamableLabel;
        // Keep the map tag visible even at the compact profile's smaller window size.
        Find.CameraDriver.SetRootPosAndSize(map.Center.ToVector3Shifted(), 8);
        Open(port);
        yield return 12;
        foreach (int width in new[] { 158, 96 })
            foreach (int wait in CheckName(width, width == 158 ? "header" : "map"))
                yield return wait;
        Window().Close();
        Open(store);
        labels.Clear();
        yield return 12;
        foreach (int wait in CheckName(190, "selection"))
            yield return wait;
        var hit = Hits()["port" + port.thingIDNumber];
        hit.action();
        yield return 6;
        bool selected = Find.Selector.SingleSelectedThing == port && Window() != null;
        results.Add($"selection action {(selected ? "PASS" : "FAIL")}");
        failed |= !selected;

        Thing Place(string def, int x)
        {
            var thing = ThingMaker.MakeThing(ThingDef.Named(def));
            thing.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(thing, map.Center + new IntVec3(x, 0, 0), map, Rot4.North);
            thing.PostMapInit();
            return thing;
        }
    }

    private IEnumerable<int> CheckName(int width, string surface)
    {
        var label = width == 96 ? labels.Single(x => x.Key < 158).Value : labels[width];
        cursor = new Vector2(UI.screenWidth / 2f, UI.screenHeight / 4f);
        yield return 5;
        cursor = label.Area.center;
        lastTip = null;
        var end = Time.realtimeSinceStartup + 2.5f;
        while (Time.realtimeSinceStartup < end && lastTip != fullName)
            yield return 1;
        bool truncated = label.Width > label.Area.width + 1;
        bool success = !truncated || lastTip == fullName;
        failed |= !success;
        results.Add($"{surface} {(success ? "PASS" : "FAIL")} {label.Width:F0}/{label.Area.width:F0} {label.Area} " +
            $"name={fullName}; tooltip={lastTip ?? "(none)"}");
        ScreenCapture.CaptureScreenshot(Path.Combine(GenFilePaths.SaveDataFolderPath, surface + ".png"));
        yield return 4;
    }

    private static void Open(Thing owner)
    {
        Find.Selector.ClearSelection();
        Find.Selector.Select(owner, false, false);
        owner.GetGizmos().Single(g => g.GetType().Name == "PortCommand")
            .ProcessInput(new Event { type = EventType.MouseDown });
    }

    private static Window Window() => Find.WindowStack.Windows.SingleOrDefault(w => w.GetType().Name == "PortWindow");

    private static Dictionary<string, (Rect area, Action action)> Hits() =>
        (Dictionary<string, (Rect, Action)>)AccessTools.Field(Window().GetType(), "hits").GetValue(Window());

    private static void ObserveLabel(Rect r, string text, GameFont font)
    {
        if (Event.current.type != EventType.Repaint || text != fullName) return;
        var old = Text.Font;
        Text.Font = font;
        try { labels[(int)r.width] = (r, Text.CalcSize(text).x); }
        finally { Text.Font = old; }
    }

    private static void ObserveTip(ActiveTip __instance)
    {
        if (Event.current.type == EventType.Repaint)
            lastTip = (string)AccessTools.Property(typeof(ActiveTip), "FinalText").GetValue(__instance);
    }

    private static void MousePosition(ref Vector3 __result) =>
        __result = new Vector3(cursor.x * Prefs.UIScale, (UI.screenHeight - cursor.y) * Prefs.UIScale, 0);

    private static void SyncMouse()
    {
        if (Event.current.type != EventType.Repaint) return;
        var backend = UnityStubs.Gui.GuiBackend.Current;
        var type = backend.GetType();
        var physical = AccessTools.Method(type, "ToScreen").Invoke(backend, [cursor.x, cursor.y]);
        AccessTools.Field(type, "physMouse").SetValue(backend, physical);
        var over = AccessTools.Method(type, "ComputePhysMouseOverWindow").Invoke(backend, null);
        AccessTools.Field(type, "physMouseOverWindow").SetValue(backend, over);
        AccessTools.Method(type, "UpdateEventMouse").Invoke(backend, null);
    }
}
