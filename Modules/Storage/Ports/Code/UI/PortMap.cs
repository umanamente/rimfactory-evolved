using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Port = ProjectRimFactory.Storage.UI.Ports.PortEndpoint;
using Store = Verse.Thing;
using Mode = ProjectRimFactory.Storage.StorageIOMode;

namespace ProjectRimFactory.Storage.UI.Ports;

internal sealed partial class PortWindow
{
    private const int Ink = 0x10171d, Paper = 0xf2f1e6, Sub = 0xb1c2cc, Line = 0x506573, Bg = 0x1a242c,
       Teal = 0x7bdeea, Gold = 0xffce69, Mint = 0x97e3c2, Muted = 0x8397a6;
    private static Color C(int n, float a = 1) => new((n >> 16) / 255f, ((n >> 8) & 255) / 255f, (n & 255) / 255f, a);

    private static void Fill(Rect r, int c, float opacity = 1) => Widgets.DrawBoxSolid(r, C(c, opacity));
    private static void Box(Rect r, int c, int bg, float t = 1)
    {
        Fill(r, c);
        Fill(r.ContractedBy(t), bg);
    }
    private static bool LabelAt(Rect r, string text, int color = Paper, TextAnchor align = TextAnchor.MiddleLeft,
        GameFont font = GameFont.Small)
    {
        Text.Font = font;
        Text.Anchor = align;
        GUI.color = C(color);
        string visible = text.Truncate(r.width);
        Widgets.Label(r, visible);
        GUI.color = Color.white;
        return visible != text;
    }
    private void PortNameAt(Rect r, string name, int color = Paper, TextAnchor align = TextAnchor.MiddleLeft,
        GameFont font = GameFont.Small, bool onMap = false)
    {
        if (!LabelAt(r, name, color, align, font) || !r.Contains(Cursor))
            return;
        // The port panel draws directly in screen coordinates, bypassing Window's
        // usual drawing context. Give the tip the owner of the hovered label.
        var stack = Find.WindowStack;
        var previous = stack.currentlyDrawnWindow;
        stack.currentlyDrawnWindow = onMap ? null : this;
        try { TooltipHandler.TipRegion(r, name); }
        finally { stack.currentlyDrawnWindow = previous; }
    }
    private static void Mid(Rect r, string s, int c = Paper, GameFont f = GameFont.Small) => LabelAt(r, s, c, TextAnchor.MiddleCenter, f);
    private static void Right(Rect r, string s, int c = Sub) => LabelAt(r, s, c, TextAnchor.MiddleRight);
    private static void Stroke(Vector2 a, Vector2 b, int color, float width = 2) => Widgets.DrawLine(a, b, C(color), width);
    private static void Chevron(Vector2 m, int c, bool down = false)
    {
        var a = down ? new Vector2(6, 0) : new Vector2(0, 6);
        var b = down ? new Vector2(0, 3) : new Vector2(3, 0);
        Stroke(m - a - b, m + b, c);
        Stroke(m + b, m + a - b, c);
    }
    private static void Outline(Rect r, int c, float t = 2)
    {
        Fill(new Rect(r.x, r.y, r.width, t), c);
        Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
        Fill(new Rect(r.x, r.y, t, r.height), c);
        Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
    }
    private void ButtonAt(string id, Rect r, string text, Action act, bool primary = false, int color = Paper)
    {
        bool over = r.Contains(Cursor);
        Box(r, over ? Paper : primary ? 0x9cdec8 : 0x516574, primary ? (over ? 0x37675f : 0x2e594e) : (over ? 0x405766 : 0x2b3944));
        Mid(r, text, primary ? 0xc6f9df : color);
        Hit(id, r, act);
    }
    private static void Pic(Rect r, Texture2D t)
    {
        GUI.color = Color.white;
        Widgets.DrawTextureFitted(r, t, 1);
    }
    private static string FlowName(Mode m) => T(m == Mode.Input ? "To" : "From");
    private static int FlowColor(Mode m) => m == Mode.Input ? Teal : Gold;
    private static void Arrow(Vector2 a, Vector2 b, int c)
    {
        Vector2 d = (b - a).normalized, perp = new(-d.y, d.x);
        void Draw(int color, float n)
        {
            Stroke(a, b, color, n);
            Stroke(b, b - d * 9 + perp * 6, color, n);
            Stroke(b, b - d * 9 - perp * 6, color, n);
        }
        Draw(Ink, 5);
        Draw(c, 2.5f);
    }

    private static Vector2 Pos(Thing thing) => thing.DrawPos.MapToUIPosition();
    private static Rect Cell(Thing t)
    {
        var r = t.OccupiedRect();
        float cell = Math.Abs((t.Position + IntVec3.East).ToVector3Shifted().MapToUIPosition().x
            - t.Position.ToVector3Shifted().MapToUIPosition().x);
        var size = new Vector2(r.Width * cell, r.Height * cell);
        return new Rect(Pos(t) - size * .5f, size);
    }

    private Store MapTarget() => page != Page.Overview && !panel.Contains(Cursor)
        ? stores.FirstOrDefault(s => Available(s) && Cell(s).Contains(Cursor)) : null;

    private static Vector2 Edge(Rect r, Vector2 towards)
    {
        var d = towards - r.center;
        float scale = Mathf.Max(Math.Abs(d.x) / r.width, Math.Abs(d.y) / r.height);
        return scale < .01f ? r.center : r.center + d * (.5f / scale);
    }

    private static void Link(Vector2 a, Vector2 b, int color, bool pending)
    {
        var d = (b - a).normalized;
        float length = (b - a).magnitude;
        if (length < 12)
            return;
        if (!pending || length < 21)
        {
            Arrow(a, b, color);
            return;
        }
        // Cap the number of dashes for long links at high zoom.
        float step = Mathf.Max(16, length / 80f);
        for (float i = 0; i < length - 20; i += step)
        {
            var u = a + d * i;
            var v = a + d * Math.Min(i + step * .62f, length - 17);
            Stroke(u, v, Ink, 5);
            Stroke(u, v, color, 2.4f);
        }
        Arrow(b - 16 * d, b, color);
    }

    private void MapOverlay(Store hover, Port focus)
    {
        var screen = new Rect(0, 0, Verse.UI.screenWidth, Verse.UI.screenHeight);
        var linked = new HashSet<Store>();
        foreach (var port in batch)
        {
            var target = hover != null && port.Accepts(hover) ? hover : port.Target;
            if (target == null || !Available(target))
                continue;
            linked.Add(target);
            var pr = Cell(port.Owner);
            var sr = Cell(target);
            var from = Edge(pr, sr.center);
            var to = Edge(sr, pr.center);
            if (port.IOMode == Mode.Output)
                (from, to) = (to, from);
            int color = focus == null || focus == port ? FlowColor(port.IOMode) : Muted;
            Link(from, to, color, target != port.Target || target is Blueprint_Build or Frame || port.Owner is Blueprint_Build or Frame);
        }
        foreach (var store in stores)
        {
            if (!Available(store))
                continue;
            var r = Cell(store).ExpandedBy(3);
            if (!screen.Overlaps(r))
                continue;
            int c = store == hover ? Mint : linked.Contains(store) ? Paper : Teal;
            if (store == hover)
                Fill(r, Mint, .14f);
            Outline(r, c, store == hover ? 3 : 1.5f);
            if (store != hover && (r.width < 38 || stores.Count > 12))
                continue;
            var name = Name(store);
            Text.Font = GameFont.Small;
            float width = Mathf.Clamp(Text.CalcSize(name).x + 14, 158, 284);
            var title = new Rect(r.center.x - width / 2, r.y - 34, width, 28);
            Box(title, c, Ink);
            Mid(title.ContractedBy(3), name, c);
            if (store != hover)
                continue;
            int changes = Changes(store);
            string text = changes == 0 ? T("Unchanged") : batch.Count > 1
                ? T("Switch") + "  " + CountOf(changes) : T("MapOver");
            var bubble = new Rect(r.center.x - 102, r.yMax + 7, 204, 29);
            Box(bubble, Mint, 0x17352f);
            Mid(bubble, text, Mint);
        }
        foreach (var port in batch)
        {
            var r = Cell(port.Owner).ExpandedBy(2);
            if (!screen.Overlaps(r))
                continue;
            int c = focus == null || focus == port ? FlowColor(port.IOMode) : Muted;
            Outline(r, c, focus == port ? 4 : 2);
            // Adjacent ports share very little space. Show the name of the
            // hovered port or list entry without covering its neighbours.
            if (focus != port && (r.width < 30 || batch.Count > 1 && !r.Contains(Cursor)))
                continue;
            var target = hover != null && port.Accepts(hover) ? hover : port.Target;
            bool left = target != null && Available(target) && Pos(target).x > r.center.x;
            var label = port.RenamableLabel;
            Text.Font = GameFont.Small;
            float width = Mathf.Clamp(Text.CalcSize(label).x + 14, 66, 152);
            var tag = new Rect(left ? r.x - width - 8 : r.xMax + 8, r.center.y - 14, width, 28);
            Box(tag, c, Ink);
            PortNameAt(tag.ContractedBy(3), label, c, TextAnchor.MiddleCenter, onMap: true);
        }
    }
}
