using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using ProjectRimFactory.AutoMachineTool;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.Output;

internal sealed partial class OutputWindow
{
    private static Color Rgb(int r, int g, int b, float alpha = 1f) => new(r / 255f, g / 255f, b / 255f, alpha);
    private static readonly Color Green = Rgb(103, 255, 177), Blue = Rgb(111, 201, 255),
        Gold = Rgb(255, 213, 77), Ink = Rgb(13, 22, 28), Outline = Rgb(80, 100, 115),
        Dim = Rgb(178, 191, 201), Paper = Rgb(236, 242, 246), Red = Rgb(255, 132, 104);

    private static Rect Centered(Vector2 p, float w, float? h = null) =>
        new(p.x - w / 2, p.y - (h ?? w) / 2, w, h ?? w);

    private static void Fill(Rect r, Color color) => Widgets.DrawBoxSolid(r, color);
    private static void Frame(Rect r, Color color, Color border, int thickness = 1) =>
        Widgets.DrawBoxSolidWithOutline(r, color, border, thickness);

    private static void Label(Rect r, string text, Color color, TextAnchor align = TextAnchor.MiddleCenter)
    {
        Text.Anchor = align;
        GUI.color = color;
        if (Text.CalcSize(text).x > r.width)
        {
            TooltipHandler.TipRegion(r, text);
            text = text.Truncate(r.width);
        }
        Widgets.Label(r, text);
        GUI.color = Color.white;
    }

    private static void Arrow(Rect r, OutputEdge direction, Color fill)
    {
        Frame(r.ExpandedBy(1), Ink, Ink);
        Frame(r, fill, Color.white, r.width >= 24 ? 2 : 1);
        GUI.color = Ink;
        float rotation = Mathf.Atan2(direction.X, -direction.Y) * Mathf.Rad2Deg;
        Widgets.DrawTextureFitted(r, RouteGlyphs.Arrows[0], .65f, Vector2.one, new Rect(0, 0, 1, 1), rotation);
        GUI.color = Color.white;
    }

    private static void CurrentMark(Rect r)
    {
        Frame(r, Rgb(255, 185, 42, .33f), Gold, 2);
        Frame(Centered(r.center, Math.Min(11, r.width * .53f)), Gold, Ink);
    }

    private static void Rejected(Rect r)
    {
        Frame(r, Rgb(151, 49, 49, .35f), Red);
        var inner = r.ContractedBy(r.width * .18f);
        Widgets.DrawLine(new Vector2(inner.x, inner.yMax), new Vector2(inner.xMax, inner.y), Red, 2);
    }

    private static void Tag(Vector2 p, string label, Color color, float width = 110f)
    {
        float w = Math.Min(width, Math.Max(27f, Text.CalcSize(label).x + 20));
        var r = Centered(p, w, 24);
        Frame(r, Rgb(18, 30, 38), color);
        Label(r.ContractedBy(2), label, color);
    }

    private void DrawMap(OutputPlan plan, OutputEdge? edge, OutputSite focus, bool shared)
    {
        float size = UI.CurUICellSize();
        var selected = plan?.Sites.ToHashSet() ?? [];
        HashSet<OutputSite> candidates = [];
        if (plan != null)
            foreach (var pair in plan.Choices)
            {
                candidates.Add(pair.First);
                candidates.Add(pair.Second);
            }
        bool manualMode = page is Page.Manual or Page.Ports;
        bool numbers = manualMode || page == Page.Review;
        var names = new List<(OutputSite Site, Color Color)>();

        // Draw outlines first so a shared destination cannot be obscured by
        // a neighbouring machine's unused alternative.
        for (int i = 0; i < selection.Machines.Count; i++)
        {
            var machine = selection.Machines[i];
            if (numbers || Local)
            {
                var rc = machine.parent.OccupiedRect();
                var p = new IntVec3(rc.minX, 0, rc.maxZ).ToVector3Shifted().MapToUIPosition();
                p += new Vector2(size * (rc.Width - 1) * .5f, -size * 1.85f);
                if (numbers) Tag(p, (i + 1).ToString(), machine == editing ? Gold : Paper);
                else if (machine.parent.def.rotatable) Tag(p, "↑→↓←"[OutputSite.Turns(machine)].ToString(), Paper);
            }
            foreach (var site in selection.Rings[machine])
            {
                if (selected.Contains(site)) continue;
                var r = Centered(site.Point, Math.Max(7, size - 4));
                if (candidates.Contains(site))
                {
                    Frame(r, Rgb(65, 174, 238, .15f), Blue, 2);
                    if (site.Kind == OutputKind.Port && Pinned) names.Add((site, Blue));
                }
                else if (manualMode && site.Kind == OutputKind.Port && (page != Page.Ports || machine == editing))
                {
                    Frame(r, Rgb(18, 31, 43, .15f), Blue);
                    Tag(r.center, site.PortName, Blue, size + 8);
                }
                else if (site.Current && (plan == null || numbers && !selected.Any(s => s.Machine == machine)))
                    CurrentMark(r);
                else if (!Pinned && !numbers && (focus?.Machine == machine ||
                         edge.HasValue && site.Edge(Local).X == edge.Value.X && site.Edge(Local).Y == edge.Value.Y))
                {
                    if (!site.Valid) Rejected(r);
                    else
                    {
                        var line = focus != null && site.Receiver.IsReceiver ? Blue : Rgb(127, 198, 183);
                        Frame(r, Rgb(20, 43, 48, .40f), line, 2);
                        Fill(Centered(r.center, Math.Min(5, size * .16f)), line);
                    }
                }
            }
        }
        if (shared && !numbers && !Pinned)
            Frame(Centered(UI.MouseCell().ToVector3Shifted().MapToUIPosition(), size - 2), Color.clear, Gold, 2);

        foreach (var site in selected)
        {
            var p = site.Point;
            var r = Centered(p, Math.Max(7, size - 4));
            if (!site.Valid) Rejected(r);
            else if (site.Kind == OutputKind.Port)
            {
                Frame(r.ExpandedBy(1), Rgb(15, 45, 36, .13f), Green, 3);
                if (numbers) Tag(p, site.PortName, Green, size + 8);
                else
                {
                    var d = site.World;
                    Arrow(Centered(p - new Vector2(d.X, d.Y) * size * .55f, Math.Max(9, size * .62f)), d, Green);
                    names.Add((site, Green));
                }
            }
            else Arrow(r, site.World, site.Kind == OutputKind.Ground ? Rgb(236, 153, 36) : Green);
        }

        // Put labels outside the machine. Suppress overlaps in dense layouts.
        if (size < 20) return;
        var occupied = new List<Rect>();
        foreach (var (site, color) in names)
        {
            var d = site.World;
            int y = d.Y == 0 ? 1 : d.Y;
            var c = site.Point + new Vector2(0, y * (size * .5f + 20));
            var box = Centered(c, 115, 26);
            if (box.Overlaps(panel) || occupied.Any(b => box.Overlaps(b))) continue;
            occupied.Add(box);
            Fill(Centered(c - new Vector2(0, y * 16), 2, 10), color);
            Tag(c, site.Receiver.Name, color);
        }
    }

    private void DrawPanel(Control hot, OutputPlan plan, OutputEdge? edge, OutputSite focus, bool shared)
    {
        Frame(anchor, Rgb(115, 247, 200, .06f), Green);
        Fill(new Rect(panel.x + 4, panel.y + 4, panel.width, panel.height), Rgb(0, 0, 0, .35f));
        Frame(panel, Rgb(27, 34, 43), Outline);
        bool back = !Pinned && page != Page.Main;
        var title = new Rect(panel.x + 13, panel.y + 2, Width - 26, 31);
        if (back) title.xMin += 82;
        else if (!Pinned)
        {
            Label(title.RightPartPixels(122), OutputText.Format("Machines", selection.Machines.Count), Dim, TextAnchor.MiddleRight);
            title.xMax -= 122;
        }
        Label(title, heading, Paper, back ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
        Fill(new Rect(panel.x + Pad, panel.y + 33, Width - Pad * 2, 1), Outline);
        if (tiles.Count > 0)
        {
            Frame(body, Ink, Outline);
            if (Local)
            {
                GUI.color = Dim;
                Widgets.DrawTextureFitted(body.ContractedBy(5), RouteGlyphs.Arrows[0], .76f);
                GUI.color = Color.white;
            }
            else Widgets.DrawTextureFitted(body.ContractedBy(3), model, 1f);

            foreach (var tile in tiles)
            {
                var r = tile.Rect;
                bool highlight = edge.HasValue && tile.Edge == edge.Value || !Pinned && hot?.Preview == tile.Plan;
                if (highlight)
                {
                    if (tile.Plan.Blocked) Rejected(r);
                    else Arrow(r, tile.Edge, tile.Plan.NeedsChoice ? Blue : Green);
                }
                else if (Pinned || tile.Plan.Blocked) Frame(r, Rgb(37, 44, 54), Rgb(58, 72, 84));
                else if (tile.Plan.AllCurrent) CurrentMark(r);
                else
                {
                    Frame(r, Rgb(53, 76, 76), Rgb(114, 164, 153));
                    Fill(Centered(r.center, Math.Min(5, r.width * .27f)), Rgb(170, 221, 202));
                }
            }
            if (showAllCaption) Label(new Rect(panel.x + 184, panel.y + 41, Width - 196, 32), OutputText.Get("All"), Dim);
            Fill(new Rect(panel.x + Pad, panel.yMax - 34, Width - Pad * 2, 1), Outline);
            var (message, color) = Hint(plan, focus, shared, hot);
            Label(new Rect(panel.x + 9, panel.yMax - 33, Width - 18, 31), message, color);
        }
        foreach (var control in controls) DrawControl(control, control == hot && control.Run != null);
    }

    private static void DrawControl(Control control, bool hover)
    {
        Rect r = control.Rect;
        bool selected = hover || control.Selected;
        if (!control.Link) Frame(r, selected ? Rgb(42, 84, 77) : Rgb(48, 59, 70), selected ? Green : Outline);
        Color color = selected ? Green : control.Link ? Blue : control.Run == null ? Dim : Paper;
        if (control.Icon != null)
        {
            var icon = DefDatabase<ThingDef>.GetNamedSilentFail(control.Icon)?.uiIcon ?? TexUI.RotRightTex;
            Widgets.DrawTextureFitted(Centered(new Vector2(r.x + 23, r.center.y), 28), icon, 1);
            r.xMin += 43;
        }
        var alignment = control.Icon != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        if (control.Subtitle == null)
        {
            Label(r.ContractedBy(2), control.Label, color, alignment);
            return;
        }
        Label(new Rect(r.x, r.y + 1, r.width - 4, r.height / 2), control.Label, color, alignment);
        var old = Text.Font;
        Text.Font = GameFont.Tiny;
        Label(new Rect(r.x, r.center.y - 1, r.width - 4, r.height / 2), control.Subtitle, hover ? Paper : Dim, alignment);
        Text.Font = old;
    }

    private (string text, Color color) Hint(OutputPlan plan, OutputSite focus, bool shared, Control hot)
    {
        if (shared) return (OutputText.Get("Shared"), Gold);
        if (focus is { Valid: false }) return (focus.Description, Red);
        if (plan == null) return (OutputText.Get(Local ? "RelativeHint" : "Hint"), Dim);
        if (plan.Blocked) return (OutputText.Get("Blocked"), Gold);
        if (plan.NeedsChoice) return (OutputText.Get(Pinned ? "PickAction" : "PickCell"), Blue);
        if (hot != null && plan.Sites.Count < selection.Machines.Count)
            return (OutputText.Count(plan.Sites.Count, selection.Machines.Count), Gold);
        string text = OutputText.Summary(plan.Sites, true);
        if (Text.CalcSize(text).x > Width - 20) text = OutputText.Summary(plan.Sites, false);
        if (focus?.Kind == OutputKind.Port && selection.Machines.Count == 1) text = focus.Description;
        return (text, plan.Sites.Any(s => s.Kind == OutputKind.Ground) ? Gold : Green);
    }
}
