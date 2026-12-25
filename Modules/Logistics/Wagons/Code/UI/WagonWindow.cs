using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

/// <summary>
/// The window of the construction wagons. A strip of pictures chooses one wagon. Below it are the upgrades
/// and the settings of that wagon. The first tile shows all wagons in one table.
/// </summary>
internal sealed partial class WagonWindow : Window
{
    private const float Side = 16, FleetTile = 128, TileGap = 6;
    private Wagon current;
    private bool fleet, settings;
    private Module module = Module.Engine;
    private Section section = Section.Supplies;
    private object opened;
    private bool picking;
    private int first;
    private float paneHeight;
    private Vector2 paneScroll, fleetScroll;
    private readonly List<Wagon> wagons = [];
    private readonly WagonTurntable turntable = new();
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

    protected override float Margin => 0;
    public override Vector2 InitialSize => new(Mathf.Min(1040, UI.screenWidth - 16), Mathf.Min(704, UI.screenHeight - 43));
    protected override void SetInitialSizeAndPosition()
    {
        var size = InitialSize;
        // The bottom bar of the game stays free.
        windowRect = new Rect((UI.screenWidth - size.x) / 2, Mathf.Max(4, (UI.screenHeight - 35 - size.y) / 2), size.x, size.y).Rounded();
    }
    public override void Notify_ResolutionChanged() => SetInitialSizeAndPosition();
    private bool Low => windowRect.height < 660;

    private void Choose(Wagon wagon)
    {
        if (current != wagon)
        {
            opened = null;
            picking = false;
            paneScroll = default;
            if (wagon != null && Price.Limit(module, wagon.Network) == 0) module = Module.Engine;
            if (wagon != null && !Sections(wagon).Contains(section)) section = Section.Supplies;
        }
        current = wagon;
    }

    private void Refresh()
    {
        wagons.Clear();
        if (Find.CurrentMap is not { } map || !WorldRendererUtility.DrawingMap) return;
        wagons.AddRange(map.GetComponent<WagonFleet>().Wagons.OrderBy(w => w.Model == 1 ? 4 : w.Model).ThenBy(w => w.Number));
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        Refresh();
        if (wagons.Count == 0) { Close(false); return; }
        if (!wagons.Contains(current)) Choose(wagons[0]);
        turntable.Turn(Time.unscaledDeltaTime, turntable.Held && Input.GetMouseButton(0) ? UI.MousePositionOnUI.x : null);
        if (!fleet && stageArea.width > 1) stage = turntable.Draw(current, stageArea.size, plate, current.TakesPower);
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
            Label(new Rect(r.x + Side, r.y + 2, r.width - 70, 32), T("Window"), Paper);
            var close = new Rect(r.xMax - 36, r.y + 4, 28, 28);
            Cross(close.center, 5, Mouse.IsOver(close) ? Paper : Soft);
            if (Press(close)) { Close(); return; }
            var strip = new Rect(r.x + Side, r.y + 36, r.width - 2 * Side, Low ? 74 : 94);
            Strip(strip);
            var body = new Rect(r.x, strip.yMax, r.width, r.yMax - strip.yMax);
            if (fleet) FleetView(body);
            else WagonView(body, current);
        }
        finally
        {
            (Text.Font, Text.Anchor, Text.WordWrap, GUI.color) = (font, anchor, wrap, color);
        }
    }

    private void Strip(Rect area)
    {
        var all = new Rect(area.x, area.y, FleetTile, area.height);
        if (Tile(all, fleet, Volt))
        {
            fleet = true;
            opened = null;
        }
        for (int i = 0; i < 4; i++) Box(new Rect(all.x + 12 + i % 2 * 20, all.y + (Low ? 9 : 14) + i / 2 * 13, 15, 9), Volt, radius: 2);
        Label(new Rect(all.x + 11, all.yMax - 46, all.width - 16, 22), T("Fleet"), Paper);
        Label(new Rect(all.x + 11, all.yMax - 26, all.width - 16, 20), T("FleetAll", wagons.Count), Soft, font: GameFont.Tiny);

        var rest = new Rect(all.xMax + 14, area.y, area.xMax - all.xMax - 14, area.height);
        int fit = Mathf.Max(1, Mathf.FloorToInt((rest.width + TileGap) / (150 + TileGap)));
        if (wagons.Count > fit)
        {
            // Arrows turn the pages when the wagons do not fit.
            rest = new Rect(rest.x + 28, rest.y, rest.width - 56, rest.height);
            fit = Mathf.Max(1, Mathf.FloorToInt((rest.width + TileGap) / (150 + TileGap)));
            if (Event.current.type == EventType.ScrollWheel && Mouse.IsOver(area))
            {
                first += Event.current.delta.y > 0 ? 1 : -1;
                Event.current.Use();
            }
            if (Page(new Rect(rest.x - 28, rest.y + 3, 24, rest.height - 6), false, first > 0)) first -= fit;
            if (Page(new Rect(rest.xMax + 4, rest.y + 3, 24, rest.height - 6), true, first < wagons.Count - fit)) first += fit;
        }
        first = Mathf.Clamp(first, 0, Mathf.Max(0, wagons.Count - fit));
        float width = Mathf.Min(176, (rest.width + TileGap) / Mathf.Min(fit, wagons.Count) - TileGap);
        for (int i = 0; i < fit && first + i < wagons.Count; i++)
        {
            var w = wagons[first + i];
            var tile = new Rect(rest.x + i * (width + TileGap), rest.y, width, rest.height);
            bool chosen = !fleet && w == current;
            if (Tile(tile, chosen, Amber))
            {
                fleet = false;
                Choose(w);
            }
            var size = WagonTurntable.PortraitSize * (Low ? .72f : 1);
            GUI.color = new Color(1, 1, 1, chosen || Mouse.IsOver(tile) ? 1 : .82f);
            GUI.DrawTexture(new Rect(tile.xMax - size.x - 1, tile.y + 2, size.x, size.y), WagonTurntable.Portrait(w.Model));
            GUI.color = Color.white;
            var (state, mood) = w.State;
            float text = tile.width - 20;
            Label(new Rect(tile.x + 10, tile.yMax - (Low ? 52 : 56), Low ? text - size.x + 14 : text, 24), w.Title, Paper);
            Label(new Rect(tile.x + 10, tile.yMax - 33, text, 20), state, mood == WagonMood.Warning ? Amber : Soft, font: GameFont.Tiny);
            Bar(new Rect(tile.x + 10, tile.yMax - 11, text, 4), Share(w), w.Network ? Volt : Fuel);
        }
    }

    private static float Share(Wagon w) => w.Network ? w.Charge / WagonPower.Capacity : w.Tank.FuelPercentOfMax;

    private bool Page(Rect rect, bool right, bool enabled)
    {
        bool hot = enabled && Mouse.IsOver(rect);
        Box(rect, hot ? KeyHot : Well);
        var c = rect.center;
        float d = right ? 3 : -3;
        var color = enabled ? Paper : Line;
        Widgets.DrawLine(new Vector2(c.x - d, c.y - 7), new Vector2(c.x + d, c.y), color, 2);
        Widgets.DrawLine(new Vector2(c.x + d, c.y), new Vector2(c.x - d, c.y + 7), color, 2);
        return enabled && Press(rect);
    }

    // The chosen tile has a bright top line and joins the panel below.
    private bool Tile(Rect rect, bool chosen, Color light)
    {
        Box(rect, chosen ? Pane : Mouse.IsOver(rect) ? Tone(0x1C2B33) : Well, null, 0);
        if (chosen) Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 3), light);
        return Press(rect);
    }

    private void WagonView(Rect area, Wagon w)
    {
        var head = new Rect(area.x, area.y, area.width, Low ? 54 : 66);
        Widgets.DrawBoxSolid(head, Pane);
        Head(new Rect(head.x + Side, head.y, head.width - 2 * Side, head.height), w);
        var foot = new Rect(area.x, area.yMax - 50, area.width, 50);
        var side = new Rect(area.xMax - 356, head.yMax, 356, foot.y - head.yMax);
        var left = new Rect(area.x, head.yMax, area.width - 356, side.height);
        Stage(left, w);
        Widgets.DrawBoxSolid(side, Pane);
        if (settings) SettingsPane(side.ContractedBy(Side, 12), w);
        else UpgradePane(side.ContractedBy(Side, 12), w);
        QueueBar(foot, w);
    }

    private void Head(Rect area, Wagon w)
    {
        float x = area.xMax, height = 34, y = area.center.y - height / 2;
        string move = w.Trip != null ? T("Retarget") : T("Move"), show = T("ShowOnMap");
        float width = Mathf.Clamp(Width(move) + 26, 76, 150);
        bool busy = w.Spawned && w.Queue.Count > 0;
        if (Button(new Rect(x -= width, y, width, height), move, !busy, tip: busy ? T("MoveQueue") : T(w.Trip != null ? "RetargetDesc" : "MoveDesc")))
        {
            Close();
            WagonCommands.ChooseDestination(w);
        }
        width = Mathf.Clamp(Width(show) + 26, 76, 160);
        if (Button(new Rect(x -= width + 10, y, width, height), show)) Show(w);
        x -= 22;
        Gauge(T("FuelName"), w.Tank.Fuel, w.Tank.Props.fuelCapacity, Fuel);
        if (w.Network) Gauge(T("BatteryName"), w.Charge, WagonPower.Capacity, Volt);

        var (state, mood) = w.State;
        var name = new Rect(area.x, area.y + (Low ? 3 : 7), x - area.x, 30);
        Text.Font = GameFont.Medium;
        float title = Mathf.Min(Text.CalcSize(w.Title).x + 4, name.width - 30);
        Text.Font = GameFont.Small;
        Label(new Rect(name.x, name.y, title, name.height), w.Title, Paper, font: GameFont.Medium);
        var pen = new Rect(name.x + title + 4, name.y + 4, 22, 22);
        GUI.color = Mouse.IsOver(pen) ? Paper : Soft;
        GUI.DrawTexture(pen, TexButton.Rename);
        GUI.color = Color.white;
        TooltipHandler.TipRegion(pen, "Rename".Translate());
        if (Press(pen)) Find.WindowStack.Add(new Dialog_RenameWagon(w));
        var under = new Rect(area.x, name.yMax - 2, name.width, 22);
        Label(under, state, Shade(mood));
        if (w.StateDetails is { } details) TooltipHandler.TipRegion(under, details);

        void Gauge(string label, float value, float capacity, Color color)
        {
            var rect = new Rect(x -= 126, area.center.y - 17, 126, 34);
            x -= 20;
            string number = Mathf.FloorToInt(value + .01f) + " / " + Mathf.RoundToInt(capacity);
            Label(new Rect(rect.x, rect.y, rect.width - Width(number) - 6, 22), label, Soft);
            Label(new Rect(rect.x, rect.y, rect.width, 22), number, Paper, TextAnchor.MiddleRight);
            Bar(new Rect(rect.x, rect.yMax - 9, rect.width, 7), value / capacity, color);
        }
    }

    private static void Show(Wagon w)
    {
        if (w.OnMap is { Spawned: true } thing) CameraJumper.TryJumpAndSelect(thing);
    }

    private void Stage(Rect area, Wagon w)
    {
        float card = area.width < 670 ? 158 : 170;
        float modes = 40, gap = Low ? 5 : 7;
        var ring = new Rect(area.x + Side, area.y + 8 + modes + 4, area.width - 2 * Side, area.height - modes - 24);
        stageArea = area;
        plate = new Vector3(area.width / 2, ring.center.y - area.y + 6, ring.width - 2 * card + (Low ? 0 : 8));
        if (stage != null) GUI.DrawTexture(area, stage);

        float x = ring.x;
        if (Mode(T("Upgrades"), w.Installed.Count + " / " + Total(w), !settings)) settings = false;
        if (Mode(T("SettingsTab"), null, settings)) settings = true;

        if (settings)
        {
            float height = Low ? 60 : 68;
            var parts = Sections(w);
            for (int i = 0, left = 0, right = 0; i < parts.Count; i++)
            {
                bool first = parts[i] is Section.Supplies or Section.Storages or Section.Power;
                int row = first ? left++ : right++;
                SectionCard(new Rect(first ? ring.x : ring.xMax - card, ring.y + row * (height + gap), card, height), parts[i], w, first);
            }
        }
        else
        {
            var (left, right) = Modules(w.Network);
            float height = Mathf.Min(54, (ring.height + gap) / Mathf.Max(left.Length, right.Length) - gap);
            for (int i = 0; i < left.Length; i++) ModuleCard(new Rect(ring.x, ring.y + i * (height + gap), card, height), left[i], w, true);
            for (int i = 0; i < right.Length; i++) ModuleCard(new Rect(ring.xMax - card, ring.y + i * (height + gap), card, height), right[i], w, false);
        }

        var middle = new Rect(ring.x + card, ring.y, ring.width - 2 * card, ring.height);
        Label(new Rect(middle.x + 6, middle.yMax - 24, middle.width - 12, 24),
            T("Share", w.Network ? T("BatteryName") : T("FuelName"), Share(w).ToStringPercent("F0")), w.Network ? Volt : Fuel, TextAnchor.MiddleCenter);
        var ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0 && Mouse.IsOver(middle))
        {
            turntable.Grab(UI.MousePositionOnUI.x);
            ev.Use();
        }

        bool Mode(string name, string count, bool chosen)
        {
            float text = Width(name), width = text + (count == null ? 0 : Width(count) + 7) + 32;
            var rect = new Rect(x, area.y + 6, width, modes);
            x += width + 4;
            var color = chosen || Mouse.IsOver(rect) ? Paper : Soft;
            Label(new Rect(rect.x + 16, rect.y, text + 1, rect.height), name, color);
            if (count != null) Label(new Rect(rect.x + 23 + text, rect.y, width - text - 23, rect.height), count, Soft);
            if (chosen) Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 3, rect.width, 3), Amber);
            if (!Press(rect)) return false;
            paneScroll = default;
            return true;
        }
    }

    private void Card(Rect rect, bool chosen, bool left)
    {
        Box(rect, chosen ? Tone(0x4B3A1D) : Mouse.IsOver(rect) ? Tone(0x243640) : Tone(0x1C2A32), chosen ? Amber : Line, 3, chosen ? 2 : 1);
        if (chosen) Widgets.DrawBoxSolid(new Rect(left ? rect.xMax : rect.x - 14, rect.center.y - 1, 14, 2), Amber);
    }

    /// <summary>A part of the pane that can be scrolled. Its height is known after the first frame.</summary>
    private void Scroll(Rect area, Action content)
    {
        bool long_ = paneHeight > area.height + 1;
        column = area.width - (long_ ? 18 : 0);
        Widgets.BeginScrollView(area, ref paneScroll, new Rect(0, 0, column, Mathf.Max(paneHeight, area.height)));
        line = 0;
        try { content(); }
        finally { Widgets.EndScrollView(); }
        if (Event.current.type == EventType.Repaint) paneHeight = line;
    }

    private void Heading(Texture icon, string title, string text, Color? color = null)
    {
        float size = Low ? 46 : 58;
        var row = Next(size, Low ? 6 : 10);
        GUI.DrawTexture(new Rect(row.x, row.y, size, size), icon, ScaleMode.ScaleToFit);
        var words = new Rect(row.x + size + 12, row.center.y - 25, row.width - size - 12, 28);
        Label(words, title, Paper, font: GameFont.Medium);
        Label(new Rect(words.x, words.yMax, words.width, 22), text, color ?? Soft);
    }
}

internal sealed class Dialog_RenameWagon(Wagon wagon) : Dialog_Rename<Wagon>(wagon);
