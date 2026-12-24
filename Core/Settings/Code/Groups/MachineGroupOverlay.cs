using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

internal static class MachineGroupOverlay
{
    private static readonly Color Blue = new(.44f, .84f, .93f);
    private static readonly Color Ink = new(.04f, .09f, .12f);
    private static readonly ConditionalWeakTable<MachineGroup, NetworkLayout> Networks = new();
    private static Material line;

    internal static void DrawJoinBadge(Rect button)
    {
        var previous = GUI.color;
        GUI.color = Blue;
        Widgets.DrawBox(button.ContractedBy(1f), 2);
        GUI.color = Color.white;
        var badge = new Rect(button.xMax - 19f, button.y + 3f, 16f, 16f);
        Widgets.DrawBoxSolidWithOutline(badge, Ink, Blue);
        Widgets.DrawBoxSolid(new Rect(badge.center.x - 5f, badge.center.y - 1f, 10f, 2f), Blue);
        Widgets.DrawBoxSolid(new Rect(badge.center.x - 1f, badge.center.y - 5f, 2f, 10f), Blue);
        GUI.color = previous;
    }

    internal static void DrawSelected(Building_ProgrammableAssembler machine)
    {
        var manager = MachineGroups.For(machine);
        if (machine.Faction != Faction.OfPlayer || manager?.Of(machine) is not { } group) return;
        // Draw the network once even when several of its members are selected.
        foreach (var selected in Find.Selector.SelectedObjects)
            if (selected is Building_ProgrammableAssembler member && manager.Of(member) == group)
            {
                if (member != machine) return;
                break;
            }

        var layout = Networks.GetValue(group, _ => new NetworkLayout());
        layout.Refresh(group, machine.Map);
        line ??= MaterialPool.MatFrom(BaseContent.WhiteTex, ShaderDatabase.Transparent, Blue);
        layout.Draw(line);
    }

    private sealed class NetworkLayout
    {
        private const float Inset = .12f;
        private readonly List<CellRect> bounds = [];
        private readonly List<(Vector3 A, Vector3 B)> links = [];

        internal void Refresh(MachineGroup group, Map map)
        {
            int count = 0;
            bool changed = false;
            foreach (var member in group.Members)
            {
                if (!member.Machine.Spawned || member.Machine.Map != map) continue;
                if (count >= bounds.Count || !bounds[count].Equals(member.Machine.OccupiedRect())) changed = true;
                count++;
            }
            if (!changed && count == bounds.Count) return;

            bounds.Clear();
            foreach (var member in group.Members)
                if (member.Machine.Spawned && member.Machine.Map == map)
                    bounds.Add(member.Machine.OccupiedRect());
            BuildLinks();
        }

        // A minimum spanning tree connects every member using the shortest total link length.
        // Rebuild only after membership or occupied cells change.
        private void BuildLinks()
        {
            links.Clear();
            if (bounds.Count < 2) return;
            var added = new bool[bounds.Count];
            var distance = new float[bounds.Count];
            var parent = new int[bounds.Count];
            Array.Fill(distance, float.PositiveInfinity);
            Array.Fill(parent, -1);
            distance[0] = 0f;
            for (int n = 0; n < bounds.Count; n++)
            {
                int next = -1;
                for (int i = 0; i < bounds.Count; i++)
                    if (!added[i] && (next < 0 || distance[i] < distance[next])) next = i;
                added[next] = true;
                var center = bounds[next].CenterVector3;
                if (parent[next] >= 0)
                {
                    var other = bounds[parent[next]];
                    links.Add((Edge(bounds[next], other.CenterVector3), Edge(other, center)));
                }
                for (int i = 0; i < bounds.Count; i++)
                {
                    var squared = (bounds[i].CenterVector3 - center).sqrMagnitude;
                    if (added[i] || squared >= distance[i]) continue;
                    distance[i] = squared;
                    parent[i] = next;
                }
            }
        }

        private static Vector3 Edge(CellRect rect, Vector3 target)
        {
            var center = rect.CenterVector3;
            var delta = target - center;
            if (delta.sqrMagnitude < .001f) return center;
            float x = (rect.Width * .5f - Inset) / Mathf.Abs(delta.x);
            float z = (rect.Height * .5f - Inset) / Mathf.Abs(delta.z);
            return center + delta * Mathf.Min(x, z);
        }

        internal void Draw(Material material)
        {
            var view = Find.CameraDriver.CurrentViewRect;
            float altitude = AltitudeLayer.MetaOverlays.AltitudeFor();
            foreach (var (a, b) in links)
                if (Mathf.Max(a.x, b.x) >= view.minX && Mathf.Min(a.x, b.x) <= view.maxX + 1 &&
                    Mathf.Max(a.z, b.z) >= view.minZ && Mathf.Min(a.z, b.z) <= view.maxZ + 1)
                    GenDraw.DrawLineBetween(a, b, altitude, material, .13f);
            foreach (var rect in bounds)
            {
                if (!view.Overlaps(rect)) continue;
                var a = new Vector3(rect.minX + Inset, 0f, rect.minZ + Inset);
                var b = new Vector3(rect.maxX + 1 - Inset, 0f, rect.minZ + Inset);
                var c = new Vector3(b.x, 0f, rect.maxZ + 1 - Inset);
                var d = new Vector3(a.x, 0f, c.z);
                GenDraw.DrawLineBetween(a, b, altitude, material, .09f);
                GenDraw.DrawLineBetween(b, c, altitude, material, .09f);
                GenDraw.DrawLineBetween(c, d, altitude, material, .09f);
                GenDraw.DrawLineBetween(d, a, altitude, material, .09f);
            }
        }
    }
}
