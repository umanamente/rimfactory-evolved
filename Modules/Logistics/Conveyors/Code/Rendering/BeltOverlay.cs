using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

public sealed partial class BeltControls
{
    private static readonly Color Dark = new Color32(18, 33, 43, 250);
    private static readonly Color Light = new Color32(226, 240, 244, 255);
    private static readonly Color Mint = new Color32(115, 232, 202, 255);
    private static readonly Color Warning = new Color32(255, 145, 127, 255);
    private static readonly Color SelectedEdge = new Color32(255, 205, 104, 255);

    private static Rect Centered(Vector2 p, float side) => new(p.x - side * .5f, p.y - side * .5f, side, side);

    internal static Rect HandleRect(IntVec3 cell, Rot4 side, bool extend)
    {
        float unit = UI.CurUICellSize();
        float size = Mathf.Clamp(unit * (extend ? .72f : .6f), extend ? 22 : 19, extend ? 39 : 34);
        float radius = Mathf.Max(size + 2, unit * (extend ? 1 : .64f));
        var center = cell.ToVector3Shifted().MapToUIPosition();
        var dir = side.FacingCell;
        return Centered(center + new Vector2(dir.x, -dir.z) * radius, size);
    }

    private void Handles(Thing t, Event click)
    {
        var def = BeltConstruction.BeltDef(t);
        bool paint = click == null;
        if (paint)
            Widgets.DrawBoxSolidWithOutline(Centered(t.Position.ToVector3Shifted().MapToUIPosition(),
                UI.CurUICellSize()), Color.clear, SelectedEdge, 2);
        for (int i = 0; i < 4; i++)
        {
            var side = new Rot4(i);
            bool extend = t.Rotation == side;
            var bounds = HandleRect(t.Position, side, extend);
            var cell = t.Position + side.FacingCell;
            if (!cell.InBounds(map) || !paint && !bounds.Contains(click.mousePosition)) continue;
            var tool = extend ? BeltConstruction.Extension(t, def) : null;
            if (extend && tool == null) continue;
            if (!paint)
            {
                if (extend) Begin(tool, t, click);
                else { Turn(t, side); click.Use(); }
                return;
            }
            bool clash = !extend && !cell.Fogged(map) &&
                BeltConstruction.BeltAt(map, cell, def) is { } neighbor &&
                BeltConstruction.Supports(BeltConstruction.BeltDef(neighbor)) && neighbor.Rotation == side.Opposite;
            DrawHandle(bounds, side, extend, clash);
            if (Mouse.IsOver(bounds))
                DrawHint(t.Position, extend ? "RFE_Belt_Drag".Translate() :
                    clash ? "RFE_Belt_Clash".Translate() : "RFE_Belt_Turn".Translate());
        }
        if (!CanUndo(t)) return;
        var bottom = HandleRect(t.Position, Rot4.South, true);
        var undo = new Rect(bottom.center.x - 59, bottom.yMax + 4, 118, 25);
        if (paint)
        {
            Widgets.DrawBoxSolidWithOutline(undo, Dark, Mouse.IsOver(undo) ? Mint : Light);
            using var text = new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Light);
            Widgets.Label(undo, "RFE_Belt_Undo".Translate());
            if (Mouse.IsOver(undo)) DrawHint(t.Position, "RFE_Belt_UndoTip".Translate(placed.Count));
        }
        else if (undo.Contains(click.mousePosition))
        {
            click.Use();
            Undo();
        }
    }

    // A cursor-following tooltip creates a window over the next arrow and
    // can consume a quick second click. Keep the hint outside the controls.
    private static void DrawHint(IntVec3 cell, string hint)
    {
        using var text = new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Light);
        var center = cell.ToVector3Shifted().MapToUIPosition();
        float gap = Mathf.Max(66, HandleRect(cell, Rot4.East, true).xMax - center.x + 6);
        float width = Mathf.Min(282, Text.CalcSize(hint).x + 18);
        float height = Text.CalcHeight(hint, width - 16) + 12;
        float x = center.x + gap;
        if (x + width > UI.screenWidth) x = center.x - gap - width;
        var area = new Rect(x, Mathf.Clamp(center.y - height * .5f, 0, UI.screenHeight - height), width, height);
        Widgets.DrawBoxSolidWithOutline(area, Dark, Light);
        Widgets.Label(area.ContractedBy(8, 4), hint);
    }

    private static void DrawHandle(Rect r, Rot4 side, bool extend, bool clash)
    {
        bool hover = Mouse.IsOver(r);
        var line = clash ? Warning : Light;
        var old = GUI.color;
        try
        {
            GUI.color = hover ? Color.white : extend ? Dark : line;
            GUI.DrawTexture(r, RouteGlyphs.Disk);
            GUI.color = extend ? Mint : Dark;
            GUI.DrawTexture(r.ContractedBy(hover ? 2 : 1), RouteGlyphs.Disk);
            if (extend)
            {
                var p = r.center;
                float u = r.width * .27f;
                GUI.color = Color.white;
                Widgets.DrawBoxSolid(new Rect(p.x - u, p.y - 1.5f, u * 2, 3), Dark);
                Widgets.DrawBoxSolid(new Rect(p.x - 1.5f, p.y - u, 3, u * 2), Dark);
            }
            else
            {
                GUI.color = hover ? Mint : line;
                GUI.DrawTexture(Centered(r.center, r.width * .66f), RouteGlyphs.Arrows[side.AsInt]);
            }
        }
        finally { GUI.color = old; }
    }

    private static void DrawPath(BeltConstruction plan)
    {
        var path = plan.Path;
        float unit = UI.CurUICellSize();
        var view = Find.CameraDriver.CurrentViewRect;
        var old = GUI.color;
        try
        {
            for (int i = 0; i < path.Length; i++)
            {
                var pos = plan.Position(i);
                if (!view.Contains(pos)) continue;
                var area = Centered(pos.ToVector3Shifted().MapToUIPosition(), unit - 1);
                GUI.color = Color.white;
                if (i >= path.Count)
                {
                    if (path.Unfinished) Widgets.DrawBoxSolidWithOutline(area, new Color(.58f, .3f, .03f, .3f), SelectedEdge);
                    continue;
                }
                var part = path.Part(i);
                // The obstacle above a tunnel stays visible. A wall belt has a light edge.
                var fill = part == BeltPart.Tunnel ? new Color(.04f, .19f, .19f, .35f) : new Color(.04f, .19f, .19f, .8f);
                Widgets.DrawBoxSolidWithOutline(area, fill, part == BeltPart.Wall ? Light : Mint);
                if (part is BeltPart.Entrance or BeltPart.Exit)
                {
                    Widgets.DrawTextureRotated(Centered(area.center, unit * .85f), plan.Icon(part), new Rot4(path.Direction(i)).AsAngle);
                    continue;
                }
                GUI.color = part == BeltPart.Wall ? Light : Mint;
                GUI.DrawTexture(Centered(area.center, unit * .62f), RouteGlyphs.Arrows[path.Direction(i)]);
            }
        }
        finally { GUI.color = old; }
        if (path.Blocked is { } blocked)
        {
            var center = BeltConstruction.Position(blocked).ToVector3Shifted().MapToUIPosition();
            Widgets.DrawBoxSolidWithOutline(Centered(center, unit), new Color(.58f, .08f, .03f, .52f), Warning, 2);
        }
        using var text = new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Light);
        string label = path.Blocked.HasValue ? "RFE_Belt_Blocked".Translate() :
            path.Unfinished ? "RFE_Belt_Unfinished".Translate() : "RFE_Belt_Count".Translate(path.Count) + plan.CostText();
        var cursor = UI.MousePositionOnUIInverted;
        float width = Text.CalcSize(label).x + 20;
        var rect = new Rect(Mathf.Clamp(cursor.x + 20, 0, UI.screenWidth - width),
            Mathf.Clamp(cursor.y + 22, 0, UI.screenHeight - 32), width, 30);
        Widgets.DrawBoxSolidWithOutline(rect, Dark, path.Blocked.HasValue ? Warning : path.Unfinished ? SelectedEdge : Mint);
        Widgets.Label(rect.ContractedBy(4, 0), label);
    }

    internal static void DrawTunnelPreview(List<(IntVec3 Cell, Rot4 Direction, bool Existing)> sections,
        IntVec3 destination, bool valid, string rejection)
    {
        float unit = UI.CurUICellSize();
        var view = Find.CameraDriver.CurrentViewRect;
        var old = GUI.color;
        try
        {
            foreach (var section in sections)
            {
                if (!view.Contains(section.Cell)) continue;
                var center = section.Cell.ToVector3Shifted().MapToUIPosition();
                GUI.color = Color.white;
                Widgets.DrawBoxSolidWithOutline(Centered(center, unit - 1),
                    new Color(.04f, .19f, .19f, section.Existing ? .35f : .8f), Mint);
                GUI.color = Mint;
                GUI.DrawTexture(Centered(center, unit * .62f), RouteGlyphs.Arrows[section.Direction.AsInt]);
            }
            GUI.color = Color.white;
            if (!valid && view.Contains(destination))
                Widgets.DrawBoxSolidWithOutline(Centered(destination.ToVector3Shifted().MapToUIPosition(), unit),
                    new Color(.58f, .08f, .03f, .5f), Warning, 2);
            string label = valid ? "RFE_Tunnel_ChooseExit".Translate(sections.Count) :
                rejection.NullOrEmpty() ? "RFE_Tunnel_Blocked".Translate() : rejection;
            DrawHint(destination, label);
        }
        finally { GUI.color = old; }
    }
}
