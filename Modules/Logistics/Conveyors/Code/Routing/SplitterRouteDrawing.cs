using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed partial class SplitterRouteWindow
{
    private static Color Tone(int rgb) => new((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    internal static readonly Color Blue = Tone(0x8FD8F2), Gold = Tone(0xF4C86D);
    private static readonly Color Paper = Tone(0xF0F5F7), Sub = Tone(0xBFD0D9), Mint = Tone(0x86E4BE),
        Red = Tone(0xF18B86), Line = Tone(0x536A76), Slate = Tone(0x2B3D47),
        Panel = Tone(0x263640), Ink = Tone(0x19262E), Hover = Tone(0x39515E),
        InputFill = Tone(0x284653), OutputFill = Tone(0x493E2A), Muted = Tone(0xA6B8C0);
    private static readonly Color[] PriorityColors = [Tone(0x91C9F2), Tone(0xE0E7EB), Tone(0xFFD26F), Tone(0xF18B86)];
    private static readonly DirectionPriority[] Priorities =
        [DirectionPriority.Low, DirectionPriority.Normal, DirectionPriority.High, DirectionPriority.VeryHigh];
    private string filterSummary;
    private int filterSummaryFrame;
    private int filterSummaryCount;

    private static string Name(int d) => new Rot4(d).ToStringHuman();
    private static Rect At(Vector2 p, float w, float h) => new(p.x - w / 2, p.y - h / 2, w, h);
    private static void Box(Rect r, Color fill, Color border, int thickness = 1) =>
        Widgets.DrawBoxSolidWithOutline(r, fill, border, thickness);

    private static void Label(Rect r, string text, Color color, GameFont font = GameFont.Small,
        TextAnchor align = TextAnchor.MiddleLeft)
    {
        var oldColor = GUI.color;
        var oldFont = Text.Font;
        var oldAnchor = Text.Anchor;
        GUI.color = color;
        Text.Font = font;
        Text.Anchor = align;
        Widgets.Label(r, text.Truncate(r.width));
        Text.Anchor = oldAnchor;
        Text.Font = oldFont;
        GUI.color = oldColor;
    }

    internal static void Stamp(Texture2D texture, Vector2 center, float size, Color color)
    {
        var old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(At(center, size, size), texture);
        GUI.color = old;
    }

    private static void Arrow(Vector2 center, int d, float size, Color color) =>
        Stamp(RouteGlyphs.Arrows[d & 3], center, size, color);

    // Native buttons keep the game window's input and scroll clipping intact.
    private bool Clicked(Rect rect, string key, bool enabled = true, int button = 0)
    {
        if (!enabled || !Find.WindowStack.GetsInput(this) ||
            (Widgets.mouseOverScrollViewStack.Count > 0 && !Widgets.mouseOverScrollViewStack.Peek()))
            return false;
        var ev = Event.current;
        if (button == 0) return ev.button == 0 && Widgets.ButtonInvisible(rect);
        if (ev.type != EventType.MouseUp || ev.button != button || !Mouse.IsOver(rect)) return false;
        ev.Use();
        return true;
    }

    private bool Button(Rect r, string key, string label, bool selected = false, bool enabled = true, Color? tint = null)
    {
        bool hover = enabled && Mouse.IsOver(r);
        Box(r, selected ? Tone(0x29463F) : hover ? Hover : Slate, selected ? Mint : hover ? Paper : Line, selected ? 2 : 1);
        Label(r.ContractedBy(3), label, !enabled ? Muted : tint ?? (selected ? Mint : Paper),
            GameFont.Small, TextAnchor.MiddleCenter);
        return Clicked(r, key, enabled);
    }

    private void DrawScope(Rect r)
    {
        Box(r, Panel, Line);
        Label(new Rect(r.x + 5, r.y, 88, 30), T("Scope"), Sub, GameFont.Tiny);
        var all = new Rect(r.x + 92, r.y + 4, 158, 29);
        if (Button(all, "all", T("All") + " (" + tables.Count + ")", focus < 0))
            SetScope(-1);
        var area = new Rect(all.xMax + 5, r.y + 4, r.xMax - all.xMax - 10, r.height - 8);
        const float chipWidth = 62;
        bool scroll = chipWidth * tables.Count > area.width;
        if (scroll) Widgets.BeginScrollView(area, ref scopeScroll, new Rect(0, 0, chipWidth * tables.Count, 29));
        var origin = scroll ? Vector2.zero : area.position;
        for (int i = 0; i < tables.Count; i++)
        {
            var chip = new Rect(origin.x + chipWidth * i, origin.y, chipWidth - 4, 29);
            TooltipHandler.TipRegion(chip, tables[i].LabelCap + " · " + tables[i].Position.ToString());
            if (Button(chip, "table" + i, "#" + (i + 1), focus == i))
                SetScope(i);
        }
        if (scroll) Widgets.EndScrollView();
    }

    private static void DrawPriority(Rect r, DirectionPriority priority, bool dim = false)
    {
        int n = (int)priority;
        var color = PriorityColors[n - 1];
        if (dim) color.a = .58f;
        float scale = Math.Min(1f, r.width / (n == 4 ? 38f : 29f));
        float digit = 14 * scale, arrow = 12 * scale, gap = 1 * scale;
        float marks = n == 4 ? 2 * arrow : n == 2 ? 5 * scale : arrow;
        float left = r.center.x - (digit + gap + marks) / 2;
        Label(new Rect(left - 1, r.y, digit + 3, r.height), n.ToString(), color,
            scale < .88f ? GameFont.Tiny : scale < .98f ? GameFont.Small : GameFont.Medium, TextAnchor.MiddleCenter);
        left += digit + gap;
        if (n == 2)
            Stamp(RouteGlyphs.Disk, new Vector2(left + 2.5f * scale, r.center.y), 5 * scale, color);
        else
        {
            Arrow(new Vector2(left + arrow / 2, r.center.y), n == 1 ? 2 : 0, arrow, color);
            if (n == 4) Arrow(new Vector2(left + arrow * 1.5f, r.center.y), 0, arrow, color);
        }
    }

    private static void DrawPriorities(Rect r, IEnumerable<SplitterSide> editable, bool dim = false)
    {
        var levels = editable.Select(s => s.Priority).Distinct().Order().ToArray();
        if (levels.Length == 0) return;
        float width = Math.Min(36, r.width / levels.Length);
        float x = r.center.x - width * levels.Length / 2;
        foreach (var level in levels)
        {
            DrawPriority(new Rect(x, r.y, width, r.height), level, dim);
            x += width;
        }
    }

    private void DrawLegend(Rect r)
    {
        var kinds = new[] { (T("Input"), Blue, 2), (T("Output"), Gold, 0), (T("Closed"), Muted, 0), (T("Unavailable"), Muted, -1) };
        float x = r.x;
        foreach (var (text, color, dir) in kinds)
        {
            if (dir < 0) Label(new Rect(x, r.y, 17, 20), "×", color, GameFont.Small, TextAnchor.MiddleCenter);
            else Arrow(new Vector2(x + 8, r.y + 10), dir, 14, color);
            float width = Text.CalcSize(text).x + 8;
            Label(new Rect(x + 17, r.y, width, 20), text, Sub, GameFont.Tiny);
            x += width + 21;
        }
        x = r.x;
        float itemWidth = Math.Min(140, (r.width - 58) / 4);
        Label(new Rect(x, r.y + 21, 58, 22), T("Priority"), Sub, GameFont.Tiny);
        x += 58;
        foreach (var priority in Priorities)
        {
            DrawPriority(new Rect(x, r.y + 21, 40, 22), priority);
            Label(new Rect(x + 41, r.y + 21, itemWidth - 42, 22), priority.ToText(), Sub, GameFont.Tiny);
            x += itemWidth;
        }
    }

    private void DrawTile(Rect tile, int d, SplitterSide[] sides)
    {
        var edits = sides.Where(s => s.Editable).ToArray();
        int incoming = sides.Count(s => s.Kind == SplitterSideKind.Input);
        int open = edits.Count(s => s.Open);
        int unavailable = sides.Count(s => s.Kind == SplitterSideKind.Unavailable);
        bool picked = direction == d;
        bool mixed = incoming > 0 && edits.Length > 0;
        bool enabled = edits.Length > 0;
        Color fill = incoming > 0 ? InputFill : open > 0 ? OutputFill : Slate;
        var border = picked ? Mint : incoming > 0 ? Blue : open > 0 ? Gold : Line;
        Box(tile, fill, border, picked ? 2 : 1);
        if (mixed)
            Widgets.DrawBoxSolid(new Rect(tile.center.x, tile.y + 2, tile.width / 2 - 2, tile.height - 4),
                open > 0 ? OutputFill : Slate);
        if (picked)
        {
            var original = GUI.color;
            GUI.color = Mint;
            Widgets.DrawBox(tile, 2);
            GUI.color = original;
        }
        Label(new Rect(tile.x + 2, tile.y + 2, tile.width - 4, 17), Name(d), Paper,
            GameFont.Tiny, TextAnchor.MiddleCenter);
        float midY = tile.y + 30;
        if (incoming > 0) Arrow(new Vector2(tile.center.x - (mixed ? 11 : 0), midY), d + 2, 21, Blue);
        if (enabled) Arrow(new Vector2(tile.center.x + (mixed ? 11 : 0), midY), d, 21, open > 0 ? Gold : Muted);
        if (!enabled && incoming == 0)
            Label(new Rect(tile.x, midY - 12, tile.width, 25), "×", Muted, GameFont.Medium, TextAnchor.MiddleCenter);

        string state = incoming > 0
            ? sides.Length == 1 ? T("Input") : T("Input") + " " + incoming
            : enabled ? sides.Length == 1 ? T(open > 0 ? "Open" : "Closed") : open + "/" + edits.Length + " " + T("Output")
            : T("Unavailable");
        if (mixed) state += " · " + open + "/" + edits.Length;
        Label(new Rect(tile.x + 2, tile.y + 42, tile.width - 4, 17), state, Paper,
            GameFont.Tiny, TextAnchor.MiddleCenter);
        string extra = unavailable > 0 && enabled ? T("Unavailable") + " " + unavailable
            : sides.Length == 1 && edits.FirstOrDefault().Kind == SplitterSideKind.Floor ? T("Floor") : "";
        if (extra.Length > 0)
            Label(new Rect(tile.x + 2, tile.y + 57, tile.width - 4, 14), extra, Sub, GameFont.Tiny, TextAnchor.MiddleCenter);
        DrawPriorities(new Rect(tile.x + 4, tile.yMax - 23, tile.width - 8, 22), edits, open == 0);
        TooltipHandler.TipRegion(tile, Name(d) + " · " + T("Input") + " " + incoming + " · " +
            T("Output") + " " + open + "/" + edits.Length + " · " + T("Unavailable") + " " + unavailable);
        if (Clicked(tile, "dir" + d)) PickDirection(d);
        if (Clicked(tile, "dir" + d, true, 1)) ToggleDirection(d);
    }

    private void DrawBoard(Rect r)
    {
        Box(r, Ink, Line);
        float size = Math.Min(r.width - 12, r.height - 12) / 3f;
        var center = r.center;
        var middle = At(center, size - 4, size - 4);
        var table = focus < 0 ? tables[0] : tables[focus];
        Box(middle, Ink, Line);
        var texture = string.IsNullOrEmpty(table.def.uiIconPath) ? table.def.uiIcon :
            ContentFinder<Texture2D>.Get(table.def.uiIconPath, false) ?? table.def.uiIcon;
        var color = GUI.color;
        GUI.color = Color.white;
        if (texture != null) GUI.DrawTexture(middle.ContractedBy(3), texture);
        GUI.color = color;
        if (Multiple)
        {
            var caption = new Rect(middle.x + 1, middle.yMax - 18, middle.width - 2, 17);
            Widgets.DrawBoxSolid(caption, Ink);
            Label(caption, focus < 0 ? "×" + tables.Count : "#" + (focus + 1), Paper,
                GameFont.Tiny, TextAnchor.MiddleCenter);
        }
        Vector2[] offsets = [Vector2.down, Vector2.right, Vector2.up, Vector2.left];
        for (int d = 0; d < 4; d++)
            DrawTile(At(center + offsets[d] * size, size - 4, size - 4), d, Sides(d));
    }

    private void DrawDetails(Rect r)
    {
        Box(r, Panel, Line);
        var body = r.ContractedBy(8);
        var sides = Sides(direction);
        var edits = sides.Where(s => s.Editable).ToArray();
        int input = sides.Count(s => s.Kind == SplitterSideKind.Input);
        int open = edits.Count(s => s.Open);
        int unavailable = sides.Count(s => s.Kind == SplitterSideKind.Unavailable);
        float y = body.y;
        Arrow(new Vector2(body.x + 9, y + 12), direction, 16, Paper);
        Label(new Rect(body.x + 20, y, body.width - 22, 25), Name(direction), Paper);
        y += 26;
        if (input > 0)
        {
            Label(new Rect(body.x, y, body.width, 20), T("AutomaticInput") + (sides.Length > 1 ? " · " + input + "/" + sides.Length : ""), Blue, GameFont.Tiny);
            y += 20;
        }
        if (unavailable > 0)
        {
            Label(new Rect(body.x, y, body.width, 20), T("Unavailable") + (sides.Length > 1 ? " · " + unavailable + "/" + sides.Length : ""), Red, GameFont.Tiny);
            y += 20;
        }
        if (edits.Length == 0 && !sides.Any(s => s.CanClose))
        {
            Label(new Rect(body.x, y + 4, body.width, 26), T("NoEditable"), Sub, GameFont.Tiny);
            return;
        }

        Label(new Rect(body.x, y, body.width / 2, 21), T("Output"), Paper);
        Label(new Rect(body.center.x, y, body.width / 2, 21), F("OpenCount", open, edits.Length),
            Sub, GameFont.Tiny, TextAnchor.MiddleRight);
        y += 22;
        float half = (body.width - 6) / 2;
        if (Button(new Rect(body.x, y, half, 32), "on", T("OpenAction"), edits.Length > 0 && open == edits.Length,
            edits.Length > 0, Mint)) SetOpen(direction, true);
        if (Button(new Rect(body.x + half + 6, y, half, 32), "off", T("CloseAction"), open == 0,
            edits.Length > 0 || sides.Any(s => s.CanClose), Red)) SetOpen(direction, false);
        if (edits.Length == 0) return;
        y += 39;

        Label(new Rect(body.x, y, body.width, 19), T("Priority"), Paper);
        y += 21;
        float width = (body.width - 12) / 4;
        foreach (var level in Priorities)
        {
            int n = (int)level;
            var rect = new Rect(body.x + (n - 1) * (width + 4), y, width, 36);
            int count = edits.Count(s => s.Priority == level);
            var outline = count == edits.Length ? Mint : count > 0 ? PriorityColors[n - 1] : Line;
            Box(rect, Mouse.IsOver(rect) ? Hover : Slate, outline, count > 0 ? 2 : 1);
            DrawPriority(rect, level);
            TooltipHandler.TipRegion(rect, level.ToText() + " · " + count + "/" + edits.Length);
            if (Clicked(rect, "priority" + n)) SetPriority(level);
        }
        y += 42;
        Label(new Rect(body.x, y, body.width, 19), T("Filter"), Paper);
        y += 20;
        if (Button(new Rect(body.x, y, body.width, 31), "filter", FilterSummary(edits)))
            OpenFilter();
        y += 36;
        if (Button(new Rect(body.x, y, body.width, 29), "copy", T("Copy"), enabled: map.haulDestinationManager.AllGroups.Any()))
            CopyFilter();
    }

    internal void InvalidateFilterSummary() => filterSummary = null;

    private string FilterSummary(SplitterSide[] sides)
    {
        if (filterSummary == null || filterSummaryCount != sides.Length || Time.frameCount - filterSummaryFrame >= 30)
        {
            filterSummary = SplitterFilterWindow.Summary(sides);
            filterSummaryFrame = Time.frameCount;
            filterSummaryCount = sides.Length;
        }
        return filterSummary;
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!SelectionValid) return;
        var font = Text.Font;
        var align = Text.Anchor;
        var wrap = Text.WordWrap;
        var color = GUI.color;
        try
        {
            Text.WordWrap = false;
            Text.Font = GameFont.Small;
            float y = inRect.y;
            string title = T("Title") + " · " + (Multiple ? F("SelectedCount", tables.Count) : tables[0].LabelCap.ToString());
            Label(new Rect(inRect.x, y, inRect.width - 34, 29), title, Paper, GameFont.Medium);
            if (Button(new Rect(inRect.xMax - 28, y, 28, 27), "close", "×")) { Close(); return; }
            y += 34;
            if (Multiple)
            {
                DrawScope(new Rect(inRect.x, y, inRect.width, 49));
                y += 53;
            }
            DrawLegend(new Rect(inRect.x, y, inRect.width, 43));
            y += 46;
            float boardWidth = Math.Min(292, inRect.width * .45f);
            float height = inRect.yMax - y;
            DrawBoard(new Rect(inRect.x, y, boardWidth, Math.Min(boardWidth, height - 19)));
            Label(new Rect(inRect.x, y + Math.Min(boardWidth, height - 19) + 1, boardWidth, 18), T("MouseTip"), Sub, GameFont.Tiny);
            DrawDetails(new Rect(inRect.x + boardWidth + 8, y, inRect.width - boardWidth - 8, height));
        }
        finally
        {
            Text.Font = font;
            Text.Anchor = align;
            Text.WordWrap = wrap;
            GUI.color = color;
        }
    }

    public override void ExtraOnGUI()
    {
        if (Event.current.type != EventType.Repaint || !Multiple || !SelectionValid) return;
        for (int i = 0; i < tables.Count; i++)
        {
            var position = tables[i].Position.ToVector3Shifted().MapToUIPosition() +
                Vector2.down * (UI.CurUICellSize() * .4f);
            var box = At(position, 34, 21);
            Box(box, Ink, focus < 0 || focus == i ? Mint : Line);
            Label(box, "#" + (i + 1), Paper, GameFont.Tiny, TextAnchor.MiddleCenter);
        }
    }
}
