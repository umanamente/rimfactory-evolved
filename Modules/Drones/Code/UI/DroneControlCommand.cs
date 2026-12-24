using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Drones;

[StaticConstructorOnStartup]
internal static class DroneControlIcons
{
    internal static readonly Texture2D Command = ContentFinder<Texture2D>.Get("Drones/Control");
    internal static readonly Texture2D Recall = ContentFinder<Texture2D>.Get("Drones/RecallControl");
    internal static readonly Texture2D Permit = ContentFinder<Texture2D>.Get("Drones/LaunchControl");
}

internal sealed class DroneControlCommand : Command
{
    private readonly Building_DroneStation owner;
    private Rect anchor;

    internal DroneControlCommand(Building_DroneStation station)
    {
        owner = station;
        icon = DroneControlIcons.Command;
        defaultLabel = DroneControlWindow.T("Title");
        defaultDesc = DroneControlWindow.T("Tip");
    }

    private static IEnumerable<Building_DroneStation> Selection() =>
        Find.Selector.SelectedObjects.OfType<Building_DroneStation>()
            .Where(station => station.Spawned && station.Map == Find.CurrentMap && station.Faction == Faction.OfPlayer);

    public override bool GroupsWith(Gizmo other) => other is DroneControlCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;

    protected override GizmoResult GizmoOnGUIInt(Rect butRect, GizmoRenderParms parms)
    {
        anchor = butRect;
        return base.GizmoOnGUIInt(butRect, parms);
    }

    public override GizmoResult GizmoOnGUI(Vector2 loc, float maxWidth, GizmoRenderParms parms)
    {
        var result = base.GizmoOnGUI(loc, maxWidth, parms);
        if (Event.current.type != EventType.Repaint) return result;

        int total = 0, blocked = 0;
        foreach (var station in Selection())
        {
            total++;
            if (station.RecallBlocked) blocked++;
        }
        if (total == 0) return result;

        var mark = new Rect(loc.x + GetWidth(maxWidth) - 24f, loc.y, 24f, 24f);
        if (blocked == 0 || blocked == total)
            GUI.DrawTexture(mark, blocked == 0 ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
        else
        {
            Widgets.DrawBoxSolid(new Rect(mark.x + 4, mark.y + 9, 16, 6), Color.black);
            Widgets.DrawBoxSolid(new Rect(mark.x + 5, mark.y + 10, 14, 4), new Color(1, .8f, .47f));
        }

        return result;
    }

    public override void ProcessInput(Event ev)
    {
        if (Find.WindowStack.WindowOfType<DroneControlWindow>() is { } existing)
        {
            existing.Close();
            return;
        }

        var stations = Selection().ToList();
        if (!stations.Contains(owner)) return;

        base.ProcessInput(ev);
        Find.WindowStack.Add(new DroneControlWindow(stations, anchor));
    }
}
