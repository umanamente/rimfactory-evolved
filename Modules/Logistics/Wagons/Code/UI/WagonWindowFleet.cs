using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Wagons;

// All wagons in a list and on a small map.
internal sealed partial class WagonWindow
{
    // The colour shows the kind of a wagon. The number is the one in its usual name.
    private static readonly Color[] kinds = [default, Tone(0xFFD24D), Tone(0x54E0C4), Tone(0xFF8A4C)];

    private static void Badge(Vector2 center, Wagon w, float radius)
    {
        Box(new Rect(center.x - radius, center.y - radius, 2 * radius, 2 * radius), kinds[w.Model], null, radius);
        Label(new Rect(center.x - radius, center.y - radius, 2 * radius + 1, 2 * radius), w.Number.ToString(), Ink, TextAnchor.MiddleCenter);
    }

    private void FleetView(Rect area)
    {
        var r = area.ContractedBy(Side, 14);
        var size = Find.CurrentMap.Size;
        float scale = Mathf.Min(r.height / size.z, r.width * .55f / size.x);
        var land = new Rect(0, r.y, Mathf.Round(size.x * scale), Mathf.Round(size.z * scale)) { x = r.xMax - Mathf.Round(size.x * scale) };
        var list = new Rect(r.x, r.y, land.x - r.x - Side, r.height);
        Wagon over = null;
        WagonList(list, ref over);
        MapView(land, scale, ref over);
        if (Event.current.type == EventType.Repaint) pointed = over;
    }

    private void WagonList(Rect area, ref Wagon over)
    {
        Label(new Rect(area.x + 2, area.y, area.width - 140, 30), T("Fleet"), Paper, font: GameFont.Medium);
        if (wagons.Any(w => w.Network)) Label(new Rect(area.xMax - 150, area.y, 140, 30), T("DriveAuto"), Soft, TextAnchor.MiddleRight);
        const float step = 78;
        var list = new Rect(area.x, area.y + 38, area.width, area.height - 38);
        float width = list.width - (wagons.Count * step > list.height ? 18 : 0);
        Widgets.BeginScrollView(list, ref fleetScroll, new Rect(0, 0, width, wagons.Count * step));
        for (int i = 0; i < wagons.Count; i++)
        {
            var w = wagons[i];
            var row = new Rect(0, i * step, width, step - 6);
            if (row.yMax < fleetScroll.y || row.y > fleetScroll.y + list.height) continue;
            if (Mouse.IsOver(row)) over = w;
            Box(row, w == pointed ? Tone(0x2B3E48) : Card, null, 4);
            Badge(new Vector2(row.x + 24, row.center.y), w, 13);
            GUI.DrawTexture(new Rect(row.x + 42, row.center.y - 26, 62, 52), WagonTurntable.Portrait(w.Model));
            var auto = new Rect(row.xMax - 58, row.center.y - 12, 46, 24);
            float bars = auto.x - 84;
            var (state, mood) = w.State;
            Label(new Rect(row.x + 112, row.center.y - 23, bars - row.x - 120, 24), w.Title, Paper);
            Label(new Rect(row.x + 112, row.center.y + 1, bars - row.x - 120, 20), state, mood == WagonMood.Warning ? Amber : Soft, font: GameFont.Tiny);
            if (w.Network) Bar(new Rect(bars, row.center.y - 11, 70, 7), w.Charge / w.BatteryCapacity, Volt);
            Bar(new Rect(bars, row.center.y + (w.Network ? 4 : -3), 70, 7), w.Tank.FuelPercentOfMax, Fuel);
            TooltipHandler.TipRegion(new Rect(bars, row.y, 70, row.height), () => (w.Network ? T("Share", T("BatteryName"), (w.Charge / w.BatteryCapacity).ToStringPercent("F0")) + "\n" : "") +
                T("Share", T("FuelName"), w.Tank.FuelPercentOfMax.ToStringPercent("F0")), 681500 + i);
            if (w.Network)
            {
                Pill(auto, w.Drive, true);
                TooltipHandler.TipRegion(auto, T("DriveDesc"));
                if (Press(auto.ExpandedBy(6))) { w.SetAutomatic(!w.Drive); break; }
            }
            if (!Press(row)) continue;
            fleet = false;
            Choose(w);
            break;
        }
        Widgets.EndScrollView();
    }

    private void MapView(Rect area, float scale, ref Wagon over)
    {
        Box(area.ExpandedBy(1), Fog, Tone(0x52666F));
        if (map?.Picture is { } picture)
        {
            GUI.color = new Color(.86f, .86f, .86f, map.Opacity);
            GUI.DrawTexture(area, picture);
            GUI.color = Color.white;
        }
        GUI.BeginGroup(area);
        var frame = new Rect(0, 0, area.width, area.height);
        Vector2 At(float x, float z) => new(x * scale, area.height - z * scale);

        // What the camera shows now.
        var view = Find.CameraDriver.CurrentViewRect;
        var (low, high) = (At(view.minX, view.minZ), At(view.maxX + 1, view.maxZ + 1));
        var box = Rect.MinMaxRect(Mathf.Max(0, low.x), Mathf.Max(0, high.y), Mathf.Min(frame.width, high.x), Mathf.Min(frame.height, low.y));
        if (box.width > 2 && box.height > 2)
        {
            var white = new Color(1, 1, 1, .75f);
            Widgets.DrawBoxSolid(new Rect(box.x, box.y, box.width, 1), white);
            Widgets.DrawBoxSolid(new Rect(box.x, box.yMax - 1, box.width, 1), white);
            Widgets.DrawBoxSolid(new Rect(box.x, box.y, 1, box.height), white);
            Widgets.DrawBoxSolid(new Rect(box.xMax - 1, box.y, 1, box.height), white);
        }

        foreach (var w in wagons)
        {
            if (w.Trip is not { Trip: { } legs } trip) continue;
            // The rest of the way, as dots.
            var before = trip.DrawPos;
            float far = 0;
            for (int i = trip.RenderLeg + 1; i < legs.Length; i++)
            {
                var pose = legs[i].From;
                far += Mathf.Abs(pose.X - before.x) + Mathf.Abs(pose.Z - before.z);
                before = new Vector3(pose.X, 0, pose.Z);
                if (far < 2.4f) continue;
                far = 0;
                var dot = At(pose.X + .5f, pose.Z + .5f);
                Widgets.DrawBoxSolid(new Rect(dot.x - 1.5f, dot.y - 1.5f, 3, 3), kinds[w.Model]);
            }
        }
        Wagon chosen = null;
        for (int i = 0; i < wagons.Count; i++)
        {
            var w = wagons[i];
            if (w.OnMap is not { Spawned: true } thing) continue;
            var at = At(thing.DrawPos.x, thing.DrawPos.z);
            at = new Vector2(Mathf.Clamp(at.x, 15, frame.width - 15), Mathf.Clamp(at.y, 15, frame.height - 15));
            var spot = new Rect(at.x - 15, at.y - 15, 30, 30);
            if (Mouse.IsOver(spot)) over = w;
            Box(spot, w == pointed ? Amber : Color.white, null, 15);
            Box(spot.ContractedBy(w == pointed ? 3 : 2), Ink, null, 13);
            Badge(at, w, 11);
            if (w.State.Mood == WagonMood.Warning) Alarm(new Vector2(at.x + 13, at.y - 11));
            TooltipHandler.TipRegion(spot, () => w.Title + "\n" + w.State.Text, 681600 + i);
            if (Press(spot)) chosen = w;
        }
        if (chosen == null && Press(frame))
        {
            var p = Event.current.mousePosition;
            Find.CameraDriver.JumpToCurrentMapLoc(new IntVec3(Mathf.FloorToInt(p.x / scale), 0, Mathf.FloorToInt((frame.height - p.y) / scale)));
        }
        GUI.EndGroup();
        if (chosen == null) return;
        fleet = false;
        Choose(chosen);
    }
}
