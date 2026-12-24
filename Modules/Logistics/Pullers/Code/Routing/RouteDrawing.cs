using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed partial class RouteWindow
{
    private static Color Tone(int c, float a = 1f) => new((c >> 16) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);
    private static readonly Color Mint = Tone(0x73E8CA), Gold = Tone(0xFFCD68), Paper = Tone(0xF0F5F7),
        Sub = Tone(0xB3C9D6), Line = Tone(0x4C6474), Ink = Tone(0x101B23), Slate = Tone(0x273945),
        Muted = Tone(0x91A7B3), Red = Tone(0xFF9787), Mark = Tone(0xDDEFF9);
    private static Color Shade(bool take) => take ? Mint : Gold;
    private static void Box(Rect r, Color fill, Color edge, int n = 1) => Widgets.DrawBoxSolidWithOutline(r, fill, edge, n);
    private static void Fill(Rect r, Color c) => Widgets.DrawBoxSolid(r, c);
    private static Rect At(Vector2 p, float w, float h = -1) => new(p.x - w / 2, p.y - (h < 0 ? w : h) / 2, w, h < 0 ? w : h);
    private static Vector2 Vector(int d) => d switch { 0 => Vector2.down, 1 => Vector2.right, 2 => Vector2.up, _ => Vector2.left };
    private static void Label(Rect r, string s, Color c, bool mid = false)
    {
        Text.Anchor = mid ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        GUI.color = c;
        Widgets.Label(r, Text.CalcSize(s).x > r.width ? s.Truncate(r.width) : s);
        GUI.color = Color.white;
    }
    private static void Stamp(Texture2D glyph, Vector2 point, float size, Color color)
    {
        var original = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(At(point, size), glyph);
        GUI.color = original;
    }
    private static void Arrow(Vector2 pos, int direction, Color c, float length = 20)
        => Stamp(RouteGlyphs.Arrows[direction], pos, length, c);
    private static void Star(Vector2 p, Color color, float size) => Stamp(RouteGlyphs.Star, p, 2 * size, color);
    private static void Mouse(Vector2 p, bool right, Color c)
    {
        Box(At(p, 18, 25), Ink, Sub, 1);
        Fill(At(p + new Vector2(right ? 4 : -4, -6), 6, 9), c);
        Fill(At(p + new Vector2(0, 0), 16, 1), Sub);
        Fill(At(p + new Vector2(0, -6), 1, 11), Sub);
        Fill(At(p + new Vector2(0, 10), 14, 2), Tone(0x506978));
    }
    internal static void Badge(Rect r, int n)
    {
        var align = Text.Anchor;
        var old = GUI.color;
        var p = r.center + new Vector2(-1, -3);
        float side = Mathf.Min(16, r.width * .21f);
        var source = p + new Vector2(-side, side * .73f);
        var tip = p + new Vector2(side * .6f, -side * .8f);
        Fill(At(source + new Vector2(side / 2, 0), side, 4), Mint);
        Fill(At(p + new Vector2(0, side * .26f), 4, side), Mint);
        Fill(At(p + new Vector2(0, -side * .4f), 4, side), Gold);
        Arrow(tip, 1, Gold, side * 1.56f);
        Box(At(source, side), Ink, Mint, 3);
        Stamp(RouteGlyphs.Disk, p, side, Ink);
        Stamp(RouteGlyphs.Ring, p, side, Paper);
        if (n > 1) Label(new Rect(r.xMax - 20, r.y + 1, 22, 17), "×" + n, Paper, true);
        GUI.color = old;
        Text.Anchor = align;
    }
    private static void Ban(Rect r)
    {
        var a = r.center + new Vector2(-.27f, .27f) * r.width;
        var b = r.center - new Vector2(-.27f, .27f) * r.width;
        Widgets.DrawLine(a, b, Ink, 5);
        Widgets.DrawLine(a, b, Red, 3);
    }

    private readonly Dictionary<string, Rect> hits = [];
    private static Vector2 Cursor => UI.MousePositionOnUIInverted;
    private static string Name(int dir) => new Rot4(dir).ToStringHuman();
    private static string Total(int n, int total) => n + " / " + total;
    private string Hover;
    private bool Warning;
    private void Note(string s, bool error = false) { Hover = s; Warning = error; }
    private void MapDraw()
    {
        float step = UI.CurUICellSize();
        float w = Math.Max(7, step - 3);
        var drawn = new HashSet<IntVec3>();
        for (int i = 0; i < plans.Count; i++)
        {
            var p = plans[i];
            bool active = stepTargets.Count > 0 ? stepTargets.Contains(p) : focus < 0 || focus == i;
            if (!active) continue;
            var center = Point(p.Arm.Position);
            for (int d = 0; d < 4; d++)
            {
                var cell = p.Cell(d);
                var pos = Point(cell);
                bool take = p.Route.Input == d, put = p.Route.Output == d, chosen = take || put;
                var kind = p.Tiles[d];
                bool source = kind == CellType.Source, sink = kind == CellType.Sink;
                bool blocked = !Allows(kind, true) && !Allows(kind, false);
                bool bad = chosen && !Allows(kind, take);
                var color = bad || blocked ? Red : chosen ? Shade(take) : source || sink ? Shade(source) : Mark;
                var rect = At(pos, w);
                bool hot = rect.ExpandedBy(1).Contains(Cursor) && !windowRect.Contains(Cursor);
                if (drawn.Add(cell))
                {
                    Box(rect, Tone(0x0B1B23, chosen ? .28f : .16f), hot ? Paper : color, chosen || hot ? 2 : 1);
                    if (blocked || bad) Ban(rect);
                    else if (!chosen && !source && !sink) Box(At(pos, 7), Ink, Mark);
                    if ((source || sink) && w >= 20)
                    {
                        var edge = pos + new Vector2(w * .32f, -w * .32f);
                        Box(At(edge, 15), Ink, Shade(source));
                        Star(edge, Shade(source), 6.8f);
                        if (!Multi && w >= 28 && d % 2 == 1)
                        {
                            var tag = At(pos + Vector(d) * (step * .5f + 47), 87, 26);
                            if (!tag.Overlaps(windowRect))
                            {
                                Box(tag, Ink, Shade(source));
                                Label(tag, T(source ? "Grab" : "Drop"), Shade(source), true);
                            }
                        }
                    }
                }
                if (chosen && !bad)
                {
                    var mid = (center + pos) * .5f;
                    var s = Mathf.Clamp(w * .57f, 10, 25);
                    Box(At(mid, s + 2), Ink, Ink);
                    Box(At(mid, s), color, Paper);
                    Arrow(mid, take ? (d + 2) % 4 : d, Ink, s * .76f);
                }
                if (hot)
                {
                    if (blocked) Note(T(kind.ToString()), true);
                    else if (source || sink) Note(T(source ? "Source" : "Sink"));
                    else Note((Multi ? "№" + (i + 1) + "   ·   " : "") + Name(d) + "   ·   " + T(kind.ToString()));
                }
            }
            if (w >= 29 && (!Multi || plans.Count < 12))
            {
                var from = Name(p.Route.Input);
                var to = Name(p.Route.Output);
                float lw = Text.CalcSize(from).x + 12, rw = Text.CalcSize(to).x + 12;
                var label = At(center + new Vector2(0, step * 1.5f + 21), lw + rw + 20, 27);
                if (!label.Overlaps(windowRect) && !plans.Any(other => other != p && label.Overlaps(At(Point(other.Arm.Position), step * 3.1f))))
                {
                    Box(label, Ink, focus == i ? Mint : Line);
                    Label(new Rect(label.x, label.y, lw, 27), from, Mint, true);
                    Arrow(new Vector2(label.x + lw + 10, label.center.y), 1, Paper, 15);
                    Label(new Rect(label.xMax - rw, label.y, rw, 27), to, Gold, true);
                }
            }
            if (Multi && w >= 19)
            {
                var badge = At(center + new Vector2(0, -step * 1.5f - 14), 42, 21);
                Box(badge, Ink, focus == i ? Mint : Line);
                Label(badge, "№" + (i + 1), focus == i ? Mint : Paper, true);
            }
        }
    }

    private void Compass(Rect grid, Plan[] targets)
    {
        bool single = targets.Length == 1;
        for (int d = 0; d < 4; d++)
        {
            var rect = At(grid.center + Vector(d) * 54, 50);
            hits["dir" + d] = rect;
            int input = targets.Count(a => a.Route.Input == d), output = targets.Count(a => a.Route.Output == d);
            int take = targets.Count(a => a.CanPick(d, true));
            int put = targets.Count(a => a.CanPick(d, false) && (stepTargets.Count == 0 || d != a.Route.Input));
            bool blocked = take + put == 0;
            var rec = targets[0].Tiles[d];
            bool hint = rec is CellType.Source or CellType.Sink && targets.All(t => t.Tiles[d] == rec);
            bool selected = input + output > 0;
            bool hot = rect.Contains(Cursor);
            var col = blocked ? Red : input == targets.Length ? Mint : output == targets.Length ? Gold :
                hint ? Shade(rec == CellType.Source) : Sub;
            Box(rect, blocked ? Tone(0x3C2C32) : selected ? Tone(0x14242E) : Slate, hot ? Paper : col, hot || selected ? 2 : 1);
            if (blocked) Ban(rect);
            else if (single && hint)
            {
                bool source = rec == CellType.Source;
                var tile = rect.ContractedBy(4);
                Widgets.DrawTextureFitted(tile, RouteGlyphs.Base, 1);
                Widgets.DrawTextureFitted(tile, source ? RouteGlyphs.Outlet : RouteGlyphs.Intake, 1);
                Widgets.DrawTextureFitted(tile, source ? RouteGlyphs.OutMark : RouteGlyphs.InMark, 1);
                var edge = rect.center + new Vector2(16, -16);
                Box(At(edge, 15), Ink, col);
                Star(edge, col, 6.8f);
            }
            else if (single && rec == CellType.Belt)
            {
                Box(rect.ContractedBy(4), Ink, Line, 2);
                var belt = targets[0].Cell(d).GetThingList(map).OfType<Building_BeltConveyor>().FirstOrDefault();
                if (belt != null) Arrow(rect.center, belt.Rotation.AsInt, Sub, 19);
            }
            else if (input == targets.Length || output == targets.Length)
            {
                if (!single) Arrow(rect.center, input > 0 ? (d + 2) % 4 : d, col, 24);
                else Fill(rect.ContractedBy(3), Tone(input > 0 ? 0x214740 : 0x514027));
            }
            else if (selected)
            {
                if (input > 0) { Arrow(rect.center + new Vector2(-10, -10), (d + 2) % 4, Mint, 15); Label(At(rect.center + new Vector2(9, -10), 21, 20), input.ToString(), Mint, true); }
                if (output > 0) { Arrow(rect.center + new Vector2(-10, 10), d, Gold, 15); Label(At(rect.center + new Vector2(9, 10), 21, 20), output.ToString(), Gold, true); }
            }
            else Box(At(rect.center, 8), Ink, col);
            if (hot)
            {
                if (single) Note(Name(d) + "   ·   " + T(rec.ToString()), blocked);
                else Note(Name(d) + "   ·   " + T("Take") + " " + Total(take, targets.Length) + "    " + T("Put") + " " + Total(put, targets.Length));
            }
        }
        var body = At(grid.center, 50);
        Box(body, Ink, Line);
        Widgets.DrawTextureFitted(body.ContractedBy(3), ConstructionTransition.Definition(targets[0].Arm).uiIcon, 1);
        if (single)
        {
            foreach (bool take in new[] { true, false })
            {
                int d = take ? targets[0].Route.Input : targets[0].Route.Output;
                var node = grid.center + Vector(d) * 27;
                Box(At(node, 21), Shade(take), Ink, 2);
                Arrow(node, take ? (d + 2) % 4 : d, Ink, 14);
            }
        }
    }
    private void Button(string key, Rect r, string text, bool enable = true, bool primary = false)
    {
        if (enable) hits[key] = r;
        var hot = enable && r.Contains(Cursor);
        Box(r, primary && enable ? Tone(0x28594F) : hot ? Tone(0x395264) : enable ? Slate : Tone(0x1E2C35), hot ? Paper : primary && enable ? Mint : Line);
        Label(r, text, !enable ? Muted : primary ? Mint : Paper, true);
    }
    private void Show()
    {
        hits.Clear(); Hover = null; Warning = false;
        MapDraw();
        var r = windowRect;
        float x = r.x + 15, y = r.y, w = r.width - 30;
        var targets = Editing.ToArray();
        Box(r.ExpandedBy(2), Tone(0x071218, .76f), Ink);
        Box(r, Tone(0x19262F), Line);
        Fill(new Rect(r.x + 1, y + 1, r.width - 2, 45), Tone(0x243642));
        Badge(new Rect(x - 2, y + 7, 37, 36), 1);
        Text.Font = GameFont.Medium;
        Label(new Rect(x + 37, y + 2, 139, 41), T("Title") + (Multi ? "  × " + plans.Count : ""), Paper);
        Text.Font = GameFont.Small;
        if (Multi && plans.Count <= 3)
        {
            Button("all", new Rect(x + 176, y + 7, 52, 31), T("All"), true, focus < 0);
            for (int i = 0; i < plans.Count; i++)
                Button("arm" + i, new Rect(x + 231 + 38 * i, y + 7, 35, 31), (i + 1).ToString(), true, focus == i);
        }
        else if (Multi)
        {
            Button("prev", new Rect(x + 176, y + 7, 32, 31), "‹");
            Button("all", new Rect(x + 211, y + 7, 91, 31), focus < 0 ? T("All") : "№" + (focus + 1));
            Button("next", new Rect(x + 305, y + 7, 32, 31), "›");
        }
        Button("close", new Rect(x + w - 31, y + 7, 31, 31), "×");
        Button("dual", new Rect(x, y + 54, 188, 32), T("Dual"), true, !stepping);
        Button("steps", new Rect(x + 196, y + 54, 188, 32), T("Steps"), true, stepping);
        y += 40;
        for (int i = 0; i < 2; i++)
        {
            bool right = !stepping && i == 1, take = stepping ? i == 0 : right || leftTakes;
            float u = x + i * 197;
            var c = Shade(take);
            bool active = !stepping || leftTakes == take;
            if (stepping && active) Fill(new Rect(u, y + 90, 185, 2), c);
            Mouse(new Vector2(u + 12, y + 70), right, active ? c : Muted);
            string lead = stepping ? (i + 1).ToString() : T(right ? "RMB" : "LMB");
            Label(new Rect(u + 31, y + 51, 161, 37), lead + "  ·  " + T(take ? "Grab" : "Drop"), active ? c : Muted);
        }
        Fill(new Rect(x, y + 95, w, 1), Line);
        Compass(new Rect(x, y + 109, 158, 158), targets);
        float side = x + 177;
        Label(new Rect(side, y + 103, 208, 24), T("LeftAssign"), Sub);
        for (int i = 0; i < 2; i++)
        {
            bool take = stepping ? i == 0 : i == 1, active = leftTakes == take;
            var body = new Rect(side, y + 131 + i * 46, 207, 40);
            hits[take ? "take" : "put"] = body;
            var c = Shade(take);
            Box(body, active ? (take ? Tone(0x234840) : Tone(0x493B25)) : Slate, body.Contains(Cursor) ? Paper : active ? c : Line, active ? 2 : 1);
            var values = targets.Select(a => take ? a.Route.Input : a.Route.Output).Distinct().ToArray();
            Box(At(body.center + new Vector2(-87, 0), 11), active ? c : Ink, c);
            Label(new Rect(side + 30, body.y, 75, 40), T(take ? "Take" : "Put"), c);
            Label(new Rect(side + 96, body.y, 105, 40), values.Length == 1 ? Name(values[0]) : T("Mixed"), Paper, true);
        }
        Button("swap", new Rect(side, y + 223, 207, 40), T("Swap"), stepTargets.Count == 0 && targets.Any(a => a.Valid(a.Route.Swap())));
        if (new Rect(side, y + 223, 207, 40).Contains(Cursor)) Note(T("SwapHint"));
        Star(new Vector2(x + 10, y + 290), Gold, 8);
        Label(new Rect(x + 25, y + 271, 172, 39), T("Recommended"), Sub);
        Button("auto", new Rect(side, y + 272, 207, 36), T("Auto"), stepTargets.Count == 0 && targets.Any(a => a.Recommended() != a.Route));
        if (new Rect(side, y + 272, 207, 36).Contains(Cursor)) Note(T("AutoHint"));
        Fill(new Rect(x, y + 320, w, 1), Line);
        if ((Cursor - lastClick).sqrMagnitude > 225) notice = null;
        if (notice == T("Unavailable") || notice == T("Shared")) Warning = true;
        string tip = notice ?? Hover ?? (stepTargets.Count > 1 ? T("UseDiagram") : stepTargets.Count == 1 ? T("Finish") : Multi ? (focus < 0 ? T("Scope") : T("Focus")) : T("Hint"));
        Label(new Rect(x, y + 324, w, 30), tip, Warning ? Red : Sub);
    }

    private void Click(Vector2 point, bool right)
    {
        lastClick = point;
        notice = null;
        bool take = right || leftTakes;
        if (windowRect.Contains(point))
        {
            var key = hits.FirstOrDefault(k => k.Value.Contains(point)).Key;
            if (key == null) return;
            if (key.StartsWith("dir", StringComparison.Ordinal))
            {
                if (right && stepping) { notice = T("LeftOnly"); return; }
                SetSide(Editing, key[3] - '0', take);
                return;
            }
            if (right) return;
            switch (key)
            {
                case "close": Close(); break;
                case "steps":
                case "dual":
                    if (stepping != (key == "steps")) { stepping = !stepping; Restart(); }
                    break;
                case "arm0": case "arm1": case "arm2": Restart(); focus = key[3] - '0'; break;
                case "prev": Restart(); focus = focus < 0 ? plans.Count - 1 : (focus + plans.Count - 1) % plans.Count; break;
                case "next": Restart(); focus = (focus + 1) % plans.Count; break;
                case "all": Restart(); focus = -1; break;
                case "take": Restart(); leftTakes = true; break;
                case "put": leftTakes = false; break;
                case "auto": case "swap": Restart(); Batch(key == "auto"); break;
            }
            return;
        }
        if (anchor.Contains(point)) { Close(); return; }
        var cell = UI.UIToMapPosition(point.x, UI.screenHeight - point.y).ToIntVec3();
        int index = plans.FindIndex(p => p.Arm.Position == cell);
        if (index >= 0)
        {
            if (Multi && !right && stepTargets.Count == 0) focus = index == focus ? -1 : index;
            return;
        }
        if (stepping && right) { notice = T("LeftOnly"); return; }
        Plan match = null;
        int dir = -1;
        foreach (var p in Editing)
        {
            for (int d = 0; d < 4; d++)
            {
                if (p.Cell(d) != cell) continue;
                if (match != null) { notice = T("Shared"); return; }
                match = p;
                dir = d;
            }
        }
        if (match != null) SetSide(new[] { match }, dir, take);
        else if (stepTargets.Count > 0) notice = T("Stay");
        else if (plans.Any(p => p.Arm.Position.AdjacentToCardinal(cell))) notice = T("Focus");
        else Close();
    }
    public override void DoWindowContents(Rect inRect)
    {
        var ev = Event.current;
        foreach (var p in plans) p.Refresh();
        if (ev.type == EventType.MouseDown && ev.button is 0 or 1)
        {
            var pos = ev.mousePosition;
            var right = ev.button == 1;
            ev.Use();
            Click(pos, right);
            return;
        }
        if (ev.type != EventType.Repaint) return;
        var font = Text.Font;
        var align = Text.Anchor;
        var tint = GUI.color;
        bool wrap = Text.WordWrap;
        try
        {
            Text.Font = GameFont.Small;
            Text.WordWrap = false;
            GUI.color = Color.white;
            Show();
        }
        finally
        {
            Text.Font = font; Text.Anchor = align; GUI.color = tint; Text.WordWrap = wrap;
        }
    }
}
