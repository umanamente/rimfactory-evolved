using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

/// <summary>
/// The window of the construction wagons. A strip of pictures chooses one wagon. The wagon itself stands on the left.
/// Two tabs on the right switch between its upgrades and its settings. The first button of the strip shows all wagons
/// in a list and on a small map.
/// </summary>
internal sealed partial class WagonWindow : Window
{
    private const float Side = 16;
    private Wagon current, pointed;
    private bool fleet, settings;
    private Module module = Module.Engine;
    private Page page;
    private bool picking;
    private int first;
    private float paneHeight;
    private Vector2 paneScroll, fleetScroll;
    private readonly List<Wagon> wagons = [];
    private readonly WagonTurntable turntable = new();
    // The picture of this map, and whether it was on the screen in the last frame.
    private WagonMap map;
    private bool mapShown;
    private Texture stage;
    private Rect stageArea;
    private Vector3 plate;

    private WagonWindow()
    {
        doWindowBackground = preventCameraMotion = closeOnAccept = false;
        draggable = true;
        drawShadow = true;
        soundAppear = SoundDefOf.CommsWindow_Open;
        soundClose = SoundDefOf.CommsWindow_Close;
    }

    internal static void Open(Wagon wagon)
    {
        var window = Find.WindowStack.WindowOfType<WagonWindow>();
        if (window == null) Find.WindowStack.Add(window = new WagonWindow());
        window.fleet = false;
        window.Choose(wagon);
    }

    /// <summary>Shows all wagons. Closes the window if it already shows them.</summary>
    internal static void ToggleFleet()
    {
        var window = Find.WindowStack.WindowOfType<WagonWindow>();
        if (window is { fleet: true }) { window.Close(); return; }
        if (window == null) Find.WindowStack.Add(window = new WagonWindow());
        (window.fleet, window.pointed) = (true, null);
    }

    protected override float Margin => 0;
    public override Vector2 InitialSize => new(Mathf.Min(1020, UI.screenWidth - 16), Mathf.Min(740, UI.screenHeight - 43));
    protected override void SetInitialSizeAndPosition()
    {
        var size = InitialSize;
        // The bottom bar of the game stays free.
        windowRect = new Rect((UI.screenWidth - size.x) / 2, Mathf.Max(4, (UI.screenHeight - 35 - size.y) / 2), size.x, size.y).Rounded();
    }
    public override void Notify_ResolutionChanged() => SetInitialSizeAndPosition();
    private bool Low => windowRect.height < 620;

    private void Choose(Wagon wagon)
    {
        if (current != wagon)
        {
            picking = false;
            paneScroll = default;
            if (wagon != null && Price.Limit(module, wagon.Network) == 0) module = Module.Engine;
            if (wagon is { Network: false } && page == Page.Storages) page = Page.List;
        }
        current = wagon;
    }

    private void Refresh()
    {
        wagons.Clear();
        if (Find.CurrentMap is not { } place || !WorldRendererUtility.DrawingMap) return;
        wagons.AddRange(place.GetComponent<WagonFleet>().Wagons.OrderBy(w => w.Model == 1 ? 4 : w.Model).ThenBy(w => w.Number));
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        Refresh();
        if (wagons.Count == 0) { Close(false); return; }
        if (!wagons.Contains(current)) Choose(wagons[0]);
        map = Find.CurrentMap.GetComponent<WagonFleet>().Picture;
        if (fleet && !mapShown) map.Refresh();
        mapShown = fleet;
        // The first picture is painted before the player opens the map.
        if (fleet || !map.Complete) map.Update(Find.CurrentMap);
        if (fleet) return;
        turntable.Turn(Time.unscaledDeltaTime, turntable.Held && Input.GetMouseButton(0) ? UI.MousePositionOnUI.x : null);
        if (stageArea.width > 1) stage = turntable.Draw(current, stageArea.size, plate, current.TakesPower);
    }

    public override void PreOpen()
    {
        base.PreOpen();
        Refresh();
    }

    public override void PostClose()
    {
        if (typing != null) UI.UnfocusCurrentControl();
        turntable.Dispose();
        base.PostClose();
    }

    public override void DoWindowContents(Rect inRect)
    {
        // The wagon can disappear between WindowUpdate and this event.
        if (wagons.Count == 0 || !fleet && (current == null || current.Destroyed || current.MapHeld == null)) return;
        var (font, anchor, wrap, color) = (Text.Font, Text.Anchor, Text.WordWrap, GUI.color);
        try
        {
            Text.Font = GameFont.Small;
            Box(inRect, Deep, Tone(0x52666F), 4);
            var r = inRect.ContractedBy(1);
            var close = new Rect(r.xMax - 46, r.y + (Low ? 11 : 17), 38, 38);
            Cross(close.center, 5, Mouse.IsOver(close) ? Paper : Soft);
            if (Press(close)) { Close(); return; }
            float top = Low ? 62 : 74;
            Strip(new Rect(r.x + Side, r.y + 8, r.width - Side - 54, top - 16));
            Widgets.DrawBoxSolid(new Rect(r.x, r.y + top - 1, r.width, 1), Tone(0x2B3B44));
            var body = new Rect(r.x, r.y + top, r.width, r.height - top);
            if (fleet) FleetView(body);
            else WagonView(body, current);
        }
        finally
        {
            (Text.Font, Text.Anchor, Text.WordWrap, GUI.color) = (font, anchor, wrap, color);
        }
    }

    // The chosen button of the strip is a pill. The tabs below look different on purpose.
    private bool Pick(Rect rect, bool chosen)
    {
        if (chosen || Mouse.IsOver(rect)) Box(rect, chosen ? Tone(0x2B3E48) : Well, null, rect.height / 2);
        return Press(rect);
    }

    private void Strip(Rect area)
    {
        string text = T("Fleet");
        var all = new Rect(area.x, area.y, Width(text) + 66, area.height);
        if (Pick(all, fleet)) (fleet, pointed) = (true, null);
        var ink = fleet || Mouse.IsOver(all) ? Paper : Soft;
        for (int i = 0; i < 4; i++) Box(new Rect(all.x + 16 + i % 2 * 12, all.center.y - 9 + i / 2 * 10, 10, 8), ink, null, 2);
        Label(new Rect(all.x + 47, all.y, all.width - 54, all.height), text, ink);

        var rest = new Rect(all.xMax + 6, area.y, area.xMax - all.xMax - 6, area.height);
        const float picture = 56, gap = 4;
        float Long(Wagon w) => Mathf.Min(Width(w.Title), 130) + picture + 24 + (w.State.Mood == WagonMood.Warning ? 24 : 0);
        bool pages = wagons.Sum(w => Long(w) + gap) > rest.width + gap;
        if (pages)
        {
            // Arrows turn the pages when the wagons do not fit.
            if (Event.current.type == EventType.ScrollWheel && Mouse.IsOver(area))
            {
                first += Event.current.delta.y > 0 ? 1 : -1;
                Event.current.Use();
            }
            rest = new Rect(rest.x + 28, rest.y, rest.width - 56, rest.height);
        }
        else first = 0;
        first = Mathf.Clamp(first, 0, wagons.Count - 1);
        // The last page stays full.
        for (float used = wagons.Skip(first).Sum(w => Long(w) + gap); first > 0 && used + Long(wagons[first - 1]) <= rest.width; first--) used += Long(wagons[first - 1]) + gap;
        float x = rest.x;
        int last = first;
        for (; last < wagons.Count; last++)
        {
            var w = wagons[last];
            float width = Long(w);
            if (x + width > rest.xMax + 1) break;
            var tile = new Rect(x, rest.y, width, rest.height);
            x += width + gap;
            bool chosen = !fleet && w == current, hot = chosen || Mouse.IsOver(tile);
            if (Pick(tile, chosen))
            {
                fleet = false;
                Choose(w);
            }
            float height = picture * WagonTurntable.PortraitSize.y / WagonTurntable.PortraitSize.x;
            GUI.color = new Color(1, 1, 1, hot ? 1 : .75f);
            GUI.DrawTexture(new Rect(tile.x + 7, tile.center.y - height / 2, picture, height), WagonTurntable.Portrait(w.Model));
            GUI.color = Color.white;
            bool bad = w.State.Mood == WagonMood.Warning;
            Label(new Rect(tile.x + picture + 11, tile.y, width - picture - (bad ? 45 : 21), tile.height), w.Title, hot ? Paper : Soft);
            if (!bad) continue;
            Alarm(new Vector2(tile.xMax - 20, tile.center.y));
            TooltipHandler.TipRegion(tile, w.State.Text);
        }
        if (!pages) return;
        if (Turn(new Rect(rest.x - 28, rest.y + 6, 24, rest.height - 12), false, first > 0)) first--;
        if (Turn(new Rect(rest.xMax + 4, rest.y + 6, 24, rest.height - 12), true, last < wagons.Count)) first++;
    }

    private static void Alarm(Vector2 center)
    {
        Box(new Rect(center.x - 9, center.y - 9, 18, 18), Amber, null, 9);
        Label(new Rect(center.x - 9, center.y - 10, 19, 20), "!", Ink, TextAnchor.MiddleCenter);
    }

    private bool Turn(Rect rect, bool right, bool enabled)
    {
        bool hot = enabled && Mouse.IsOver(rect);
        Box(rect, hot ? KeyHot : Well);
        Chevron(rect.center, right, enabled ? Paper : Line, 7);
        return enabled && Press(rect);
    }

    private static void Chevron(Vector2 c, bool right, Color color, float r)
    {
        r *= 1.7f;
        GUI.color = color;
        GUI.DrawTextureWithTexCoords(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), WagonTextures.Next, new Rect(right ? 0 : 1, 0, right ? 1 : -1, 1));
        GUI.color = Color.white;
    }

    private void WagonView(Rect area, Wagon w)
    {
        const float left = 352;
        WagonPane(new Rect(area.x, area.y, left, area.height), w);
        var work = new Rect(area.x + left, area.y + 12, area.width - left - Side, area.height - 12 - Side);
        const float tab = 54;
        var sheet = new Rect(work.x, work.y + tab, work.width, work.height - tab);
        float half = (work.width - 6) / 2;
        var upgrades = new Rect(work.x, work.y, half, tab);
        var options = new Rect(work.xMax - half, work.y, half, tab);
        // The other tab lies behind the sheet. The open one is a part of it.
        Tab(settings ? upgrades : options, !settings, false);
        Box(sheet, Pane, Tone(0x52666F), 5);
        Tab(settings ? options : upgrades, settings, true);
        var inner = sheet.ContractedBy(Side);
        if (settings) SettingsPane(inner, w);
        else UpgradePane(inner, w);

        void Tab(Rect rect, bool second, bool open)
        {
            bool hot = Mouse.IsOver(rect);
            if (open)
            {
                Box(new Rect(rect.x, rect.y, rect.width, rect.height + 8), Pane, Tone(0x52666F), 7);
                Fill(new Rect(rect.x, rect.y, rect.width, 14), Amber, 7);
                Widgets.DrawBoxSolid(new Rect(rect.x + 1, rect.y + 4, rect.width - 2, rect.height + 6), Pane);
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + 4, 1, 12), Tone(0x52666F));
                Widgets.DrawBoxSolid(new Rect(rect.xMax - 1, rect.y + 4, 1, 12), Tone(0x52666F));
            }
            else Box(new Rect(rect.x, rect.y + 4, rect.width, rect.height + 4), hot ? Tone(0x1E2D35) : Well, Tone(0x33454F), 7);
            string text = T(second ? "SettingsTab" : "Upgrades");
            Text.Font = GameFont.Medium;
            float width = Mathf.Min(Text.CalcSize(text).x + 2, rect.width - 60);
            Text.Font = GameFont.Small;
            var ink = open || hot ? Paper : Soft;
            float x = rect.center.x - (width + 33) / 2, y = rect.center.y + 2;
            GUI.color = open ? Amber : ink;
            GUI.DrawTexture(new Rect(x, y - 11, 22, 22), second ? WagonTextures.SettingsTab : WagonTextures.UpgradesTab);
            GUI.color = Color.white;
            Label(new Rect(x + 33, y - 16, width, 32), text, ink, font: GameFont.Medium);
            if (open || !Press(rect)) return;
            settings = second;
            page = Page.List;
            picking = false;
            paneScroll = default;
        }
    }

    // The wagon itself. This part is the same on both tabs.
    private void WagonPane(Rect area, Wagon w)
    {
        var r = new Rect(area.x + Side, area.y + 12, area.width - 2 * Side, area.height - 12 - Side);
        float y = r.yMax - 36;
        string move = w.Trip != null ? T("Retarget") : T("Move");
        bool busy = w.Spawned && w.Queue.Count > 0;
        float half = (r.width - 8) / 2;
        if (Button(new Rect(r.x, y, half, 36), T("ShowOnMap"))) Show(w);
        if (Button(new Rect(r.xMax - half, y, half, 36), move, !busy, tip: busy ? T("MoveQueue") : T(w.Trip != null ? "RetargetDesc" : "MoveDesc")))
        {
            Close();
            WagonCommands.ChooseDestination(w);
        }
        if (w.Queue.Count > 0) y = QueueList(new Rect(r.x, r.y, r.width, y - 12 - r.y), w);
        y -= 44;
        float width = w.Network ? (r.width - 16) / 2 : r.width;
        if (w.Network) Gauge(new Rect(r.x, y, width, 32), T("BatteryName"), w.Charge / w.BatteryCapacity, Volt, () => PowerText(w), 681400);
        Gauge(new Rect(r.xMax - width, y, width, 32), T("FuelName"), w.Tank.FuelPercentOfMax, Fuel, () => T("OnChemfuel") + ": " + Reach(w, w.Tank.Fuel), 681401);

        stageArea = new Rect(area.x, r.y + 50, area.width, y - r.y - 56);
        plate = new Vector3(stageArea.width / 2, stageArea.height / 2 + 8, stageArea.width - 14);
        if (stage != null) GUI.DrawTexture(stageArea, stage);
        var ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0 && Mouse.IsOver(stageArea))
        {
            turntable.Grab(UI.MousePositionOnUI.x);
            ev.Use();
        }

        Text.Font = GameFont.Medium;
        float title = Mathf.Min(Text.CalcSize(w.Title).x + 4, r.width - 30);
        Text.Font = GameFont.Small;
        Label(new Rect(r.x, r.y, title, 30), w.Title, Paper, font: GameFont.Medium);
        var pen = new Rect(r.x + title + 4, r.y + 4, 22, 22);
        GUI.color = Mouse.IsOver(pen) ? Paper : Soft;
        GUI.DrawTexture(pen, TexButton.Rename);
        GUI.color = Color.white;
        TooltipHandler.TipRegion(pen, "Rename".Translate());
        if (Press(pen)) Find.WindowStack.Add(new Dialog_RenameWagon(w));
        var (state, mood) = w.State;
        var under = new Rect(r.x, r.y + 28, r.width, 22);
        Label(under, state, mood == WagonMood.Warning ? Amber : Soft);
        // A trip explains itself on the map. A parked wagon has to say why it waits.
        if (w.Spawned && w.Explanation is { } reason) Label(new Rect(r.x, under.yMax, r.width, 44), reason, Soft, TextAnchor.UpperLeft);
        else if (w.StateDetails is { } details) TooltipHandler.TipRegion(under, details);

        static void Gauge(Rect rect, string label, float share, Color color, Func<string> tip, int id)
        {
            string number = share.ToStringPercent("F0");
            Label(new Rect(rect.x, rect.y, rect.width - Width(number) - 6, 22), label, Soft);
            Label(new Rect(rect.x, rect.y, rect.width, 22), number, Paper, TextAnchor.MiddleRight);
            Bar(new Rect(rect.x, rect.yMax - 8, rect.width, 7), share, color);
            TooltipHandler.TipRegion(rect, tip, id);
        }
    }

    // The game connects devices to conduits within this distance.

    private static string Reach(Wagon w, float energy) => T("Cells", Mathf.FloorToInt(energy * w.Range));

    // How far the battery lasts and what charges it.
    private static string PowerText(Wagon w)
    {
        bool full = w.Charge >= w.BatteryCapacity - .01f, wire = w.Trip?.Charging ?? w.ByWire;
        // The first battery takes a tenth of a day at full power.
        int ticks = Mathf.CeilToInt((w.BatteryCapacity - w.Charge) / WagonPower.Gain(WagonPower.Watts, 1));
        var lines = new List<string>
        {
            T("OnBattery") + ": " + Reach(w, w.Charge),
            full ? T("PowerFull") : w.TakesPower ? T("PowerIn", ticks.ToStringTicksToPeriod()) : T(w.Charge > 0 ? "NotCharging" : "Empty"),
            "",
            T("Conduits", w.WireReach) + ": " + T(wire ? "InUse" : w.Spawned && (w.Socket.connectParent != null || w.NearestWire().IsValid) ? "Ready" : "OutOfReach")
        };
        if (w.Level(Module.PowerLink) == 0) lines.Add(T("LinkedStorages") + ": " + T("NeedsUpgrade", T("ModulePowerLink")));
        else
            foreach (var link in w.Links.Where(l => l.Power && l.Store is { Destroyed: false }))
                lines.Add(Name(link.Store) + ": " + T(w.PowerSource == link.Store ? "InUse" : w.Reachable(link) ? "Ready" : "Offline"));
        lines.Add("");
        lines.Add(T("BatteryFirst"));
        return string.Join("\n", lines);
    }

    private static void Show(Wagon w)
    {
        if (w.OnMap is { Spawned: true } thing) CameraJumper.TryJumpAndSelect(thing);
    }

    /// <summary>A part of the pane that can be scrolled. Its height is known after the first frame.</summary>
    private void Scroll(Rect area, Action content)
    {
        bool tall = paneHeight > area.height + 1;
        column = area.width - (tall ? 18 : 0);
        Widgets.BeginScrollView(area, ref paneScroll, new Rect(0, 0, column, Mathf.Max(paneHeight, area.height)));
        line = 0;
        try { content(); }
        finally { Widgets.EndScrollView(); }
        if (Event.current.type == EventType.Repaint) paneHeight = line;
    }
}

internal sealed class Dialog_RenameWagon(Wagon wagon) : Dialog_Rename<Wagon>(wagon);
