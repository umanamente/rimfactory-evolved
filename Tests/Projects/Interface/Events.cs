using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Input = UnityEngine.Input;

namespace RimFactory.MachineTests;

[StaticConstructorOnStartup]
internal static class Events
{
    internal static readonly Dictionary<string,(Command Command,Rect Area)> Buttons = [];
    internal static readonly List<(TimeSpeed Before,TimeSpeed After,bool Used)> Results = [];
    private static readonly List<Event> pending = [];
    private static bool dispatch, down;
    internal static Vector2 Cursor = new(20, 160);
    internal static bool Enabled;
    internal static UiResult Result;
    internal static bool Hover;
    internal static string LastTip;
    internal static readonly HashSet<string> Tips = [];
    internal static Window Panel(string name) => Find.WindowStack.Windows.FirstOrDefault(w => w.GetType().Name == name);

    static Events()
    {
        if (!GenCommandLine.TryGetCommandLineArg("rfe-interface", out var run) || !Guid.TryParseExact(run,"N",out _) ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out var path) || path != GenFilePaths.SaveDataFolderPath ||
            !File.Exists(Path.Combine(path, "ui-request.json"))) return;
        Enabled = true;
        var h = new Harmony("umanamente.rfe.interfacetests");
        HarmonyMethod Hook(string method) => new(typeof(Events), method);
        h.Patch(AccessTools.Method(typeof(Root_Play), nameof(Root_Play.SetupForQuickTestPlay)),
            prefix: Hook(nameof(Seed)), postfix: Hook(nameof(Resize)));
        h.Patch(AccessTools.Method(typeof(Command), "GizmoOnGUIInt"), postfix: Hook(nameof(Capture)));
        h.Patch(AccessTools.Method(typeof(ActiveTip), nameof(ActiveTip.DrawTooltip)), postfix: Hook(nameof(Tip)));
        h.Patch(AccessTools.Method(typeof(UIRoot_Play), nameof(UIRoot_Play.UIRootOnGUI)), prefix: Hook(nameof(Dispatch)));
        h.Patch(AccessTools.PropertyGetter(typeof(Input), "mousePosition"), postfix: Hook(nameof(Mouse)));
        h.Patch(AccessTools.Method(typeof(Input), nameof(Input.GetMouseButton)), postfix: Hook(nameof(MouseButton)));
        h.Patch(AccessTools.Method(typeof(LearningReadout), nameof(LearningReadout.LearningReadoutOnGUI)), prefix: Hook(nameof(HideTutorial)));
        var panel = AccessTools.TypeByName("ProjectRimFactory.Storage.UI.Ports.PortWindow");
        h.Patch(AccessTools.Method(panel, "LabelAt"), prefix: Hook(nameof(Label)));
        var device = AccessTools.TypeByName("ProjectRimFactory.AutoMachineTool.DevicePanel");
        h.Patch(AccessTools.Method(device, "Label"), prefix: Hook(nameof(DeviceLabel)));
        var wagons = AccessTools.TypeByName("ProjectRimFactory.Wagons.WagonWindow");
        h.Patch(AccessTools.Method(wagons, "Label"), prefix: Hook(nameof(DeviceLabel)), postfix: Hook(nameof(Place)));
    }

    private static void Seed() => Rand.PushState(172031);
    private static void Resize() { Find.GameInitData.mapSize = 101; Rand.PopState(); }
    private static bool HideTutorial() => false;
    private static void Tip(ActiveTip __instance)
    {
        if (Hover && Event.current.type == EventType.Repaint)
            Tips.Add(LastTip = (string)AccessTools.Property(typeof(ActiveTip), "FinalText").GetValue(__instance));
    }
    private static void Label(Rect r, string text, GameFont font)
    {
        if (Event.current.type != EventType.Repaint || Result == null || string.IsNullOrEmpty(text)) return;
        var old = Text.Font;
        Text.Font = font;
        try
        {
            var width = Text.CalcSize(text).x;
            string detail = $"{text} {width:F0}/{r.width:F0}px {r}";
            if (!Result.Labels.Contains(detail)) Result.Labels.Add(detail);
            string warning = $"Truncated: {text} ({width:F0}/{r.width:F0})";
            if (width > r.width + 1 && !Result.Warnings.Contains(warning)) Result.Warnings.Add(warning);
        }
        finally { Text.Font = old; }
    }

    // Where the wagon window drew its texts in the last frame. A test clicks a control by its name.
    internal static readonly Dictionary<string, Rect> Places = [];
    private static void Place(Rect rect, string text)
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
        var place = UI.GUIToScreenRect(rect);
        // The cards on the left win over the same words in the right pane.
        if (!Places.TryGetValue(text, out var old) || place.x <= old.x) Places[text] = place;
    }

    // This label turns to the tiny font and then to a second line before it is cut off.
    private static void DeviceLabel(Rect rect, string text)
    {
        if (Event.current.type != EventType.Repaint || Result == null || string.IsNullOrEmpty(text)) return;
        var (font, wrap) = (Text.Font, Text.WordWrap);
        try
        {
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            if (Text.CalcSize(text).x <= rect.width) return;
            Text.Font = GameFont.Tiny;
            float width = Text.CalcSize(text).x;
            Text.WordWrap = true;
            float height = Text.CalcHeight(text, rect.width);
            string detail = $"{text} {width:F0}/{rect.width:F0}px {height:F0}/{rect.height:F0}px tiny";
            if (!Result.Labels.Contains(detail)) Result.Labels.Add(detail);
            string warning = $"Truncated: {text} ({height:F0}/{rect.height:F0} high)";
            if (width > rect.width && height > rect.height + 1 && !Result.Warnings.Contains(warning)) Result.Warnings.Add(warning);
        }
        finally { (Text.Font, Text.WordWrap) = (font, wrap); }
    }

    private static void Capture(Command __instance, Rect butRect)
    {
        if (Event.current.type != EventType.Repaint || Result == null) return;
        var key = __instance.GetType().Name;
        if (key == "MachineSettingsCommand") key += AccessTools.Field(__instance.GetType(), "mode").GetValue(__instance);
        Buttons[key] = (__instance, butRect);
    }

    private static void Mouse(ref Vector3 __result) =>
        __result = new Vector3(Cursor.x * Prefs.UIScale, (UI.screenHeight - Cursor.y) * Prefs.UIScale, 0);

    private static void MouseButton(int button, ref bool __result)
    {
        if (dispatch && button == 0) __result = down;
    }

    internal static void Click(Vector2 p, int button = 0)
    {
        foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
            pending.Add(new Event { type = type, rawType = type, mousePosition = p, button = button, clickCount = 1 });
    }

    internal static void Wheel(Vector2 p, float delta) => pending.Add(new Event { type = EventType.ScrollWheel,
        rawType = EventType.ScrollWheel, mousePosition = p, delta = new Vector2(0, delta) });

    internal static void Key(KeyCode key, char ch = '\0') => pending.Add(new Event { type = EventType.KeyDown,
        rawType = EventType.KeyDown, mousePosition = Cursor, keyCode = key, character = ch });

    // Match the game's logical-to-physical conversion without moving the desktop pointer.
    private static void Synchronize()
    {
        var backend = UnityStubs.Gui.GuiBackend.Current;
        var type = backend.GetType();
        var physical = AccessTools.Method(type, "ToScreen").Invoke(backend, [Cursor.x, Cursor.y]);
        AccessTools.Field(type, "physMouse").SetValue(backend, physical);
        var over = AccessTools.Method(type, "ComputePhysMouseOverWindow").Invoke(backend, null);
        AccessTools.Field(type, "physMouseOverWindow").SetValue(backend, over);
        AccessTools.Method(type, "UpdateEventMouse").Invoke(backend, null);
    }

    private static void Dispatch(UIRoot_Play __instance)
    {
        if (dispatch || Result == null || Event.current.type != EventType.Repaint) return;
        if (Hover) Synchronize();
        if (pending.Count == 0) return;
        var original = Event.current;
        var reset = AccessTools.Method(typeof(GUI), "ResetNamedControlOccurrences");
        try
        {
            dispatch = true;
            foreach (var ev in pending)
            {
                Cursor = ev.mousePosition;
                var type = ev.type;
                if (type == EventType.MouseDown) down = true;
                if (type == EventType.MouseUp) down = false;
                var speed = Find.TickManager.CurTimeSpeed;
                Event.current = ev;
                reset.Invoke(null, null);
                Synchronize();
                GUI.DispatchInputToWindows();
                __instance.UIRootOnGUI();
                if (type == EventType.ScrollWheel) Find.CameraDriver.CameraDriverOnGUI();
                GUI.ProcessPendingWindows();
                Results.Add((speed, Find.TickManager.CurTimeSpeed, ev.type == EventType.Used));
                Result.Events.Add($"{Time.frameCount} {type} {Cursor} {ev.keyCode} => {ev.type} {speed} -> {Find.TickManager.CurTimeSpeed}");
            }
        }
        catch (Exception ex) { Result.Failures.Add(ex.ToString()); }
        finally
        {
            pending.Clear();
            dispatch = down = false;
            Event.current = original;
            reset.Invoke(null, null);
            original.mousePosition = Cursor;
        }
    }
}
