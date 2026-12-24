using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common.Output;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed class SplitterRouteCommand : Command
{
    private readonly SplitterTarget owner;
    private RouteBadge badge;
    private Rect anchor;

    internal SplitterRouteCommand(SplitterTarget table)
    {
        owner = table;
        int inputs = 0, outputs = 0;
        for (int direction = 0; table.Owner.Spawned && direction < 4; direction++)
        {
            var side = SplitterSide.Read(table, new Rot4(direction));
            if (side.Kind == SplitterSideKind.Input) inputs |= 1 << direction;
            else if (side.Open) outputs |= 1 << direction;
        }
        badge = new RouteBadge(inputs, outputs);
        defaultLabel = SplitterRouteWindow.T(Find.Selector?.SelectedObjects.Any(t => t is Building_ItemPuller { IsArm: true }) == true
            ? "MixedTitle" : "Title");
        defaultDesc = SplitterRouteWindow.T("Tip");
        icon = TexUI.RotRightTex;
        defaultIconColor = Color.green;
        iconDrawScale = .667f;
        iconOffset = new Vector2(-.017f, 0f);
    }

    public override bool GroupsWith(Gizmo other) => other is SplitterRouteCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;

    public override void MergeWith(Gizmo other)
    {
        if (other is SplitterRouteCommand command) badge = badge.Merge(command.badge);
    }

    public override void DrawIcon(Rect rect, Material buttonMat, GizmoRenderParms parms)
    {
        base.DrawIcon(rect, buttonMat, parms);
        if (Event.current.type == EventType.Repaint) badge.Draw(rect, parms.lowLight);
    }

    protected override GizmoResult GizmoOnGUIInt(Rect butRect, GizmoRenderParms parms)
    {
        anchor = butRect;
        return base.GizmoOnGUIInt(butRect, parms);
    }

    public override void ProcessInput(Event ev)
    {
        if (Find.WindowStack.WindowOfType<SplitterRouteWindow>() is { } open)
        {
            open.Close();
            return;
        }
        var tables = Find.Selector.SelectedObjects.OfType<Thing>()
            .Where(t => t.Spawned && t.Map == Find.CurrentMap && t.Faction == Faction.OfPlayer)
            .Select(SplitterTarget.For).Where(t => t != null)
            .OrderByDescending(t => t.Position.z).ThenBy(t => t.Position.x).ThenBy(t => t.Owner.thingIDNumber)
            .ToList();
        if (!tables.Any(t => t.Owner == owner.Owner)) return;
        base.ProcessInput(ev);
        Find.WindowStack.Add(new SplitterRouteWindow(tables, anchor));
    }
}

internal enum SplitterSideKind { Input, Belt, Floor, Unavailable }

internal readonly record struct SplitterSide(SplitterTarget Table, Rot4 Direction,
    SplitterSideKind Kind, Building_BeltSplitter.OutputLink Output)
{
    internal bool Editable => Kind is SplitterSideKind.Belt or SplitterSideKind.Floor;
    internal bool Open => Editable && Output?.Active == true;
    internal bool CanClose => Kind != SplitterSideKind.Input && Output?.Active == true;
    internal DirectionPriority Priority => Output?.Priority ?? DirectionPriority.Normal;
    internal Building_BeltSplitter.OutputLink Settings => Output ?? Table.EnsureOutputLink(Direction);

    internal static SplitterSide Read(SplitterTarget table, Rot4 direction)
    {
        table.OutputLinks.TryGetValue(direction, out var output);
        var cell = table.Position + direction.FacingCell;
        if (table.InputAt(direction))
            return new(table, direction, SplitterSideKind.Input, output);
        if (output?.link is { Spawned: true })
            return new(table, direction, SplitterSideKind.Belt, output);
        var map = table.Map;
        if (!cell.InBounds(map))
            return new(table, direction, SplitterSideKind.Unavailable, output);
        if (table.Owner is Blueprint_Build or Frame)
            return new(table, direction, table.IsUnderground || cell.GetThingList(map).Any(table.SameLevel)
                ? SplitterSideKind.Belt : SplitterSideKind.Floor, output);
        if (table.IsUnderground || cell.GetThingList(map).OfType<IBeltConveyorLinkable>().Any(b => !b.IsUnderground))
            return new(table, direction, SplitterSideKind.Unavailable, output);
        bool floor = cell.GetSlotGroup(map) != null || cell.Walkable(map);
        return new(table, direction, floor ? SplitterSideKind.Floor : SplitterSideKind.Unavailable, output);
    }
}

internal sealed partial class SplitterRouteWindow : Window
{
    internal static string T(string key) => ("RFE_SplitterRoute_" + key).Translate().ToString();
    internal static string F(string key, params NamedArgument[] args) => ("RFE_SplitterRoute_" + key).Translate(args).ToString();
    private readonly List<SplitterTarget> tables;
    private readonly Map map;
    private readonly Rect anchor;
    private readonly int selectionSize;
    private int focus = -1;
    private int direction;
    private Vector2 scopeScroll;
    private SplitterFilterWindow filterWindow;

    internal SplitterRouteWindow(List<SplitterTarget> selected, Rect button)
    {
        tables = selected;
        map = selected[0].Map;
        anchor = button;
        selectionSize = Find.Selector.SelectedObjects.Count;
        closeOnAccept = false;
        preventCameraMotion = false;
        soundAppear = null;
        int best = Enumerable.Range(0, 4)
            .OrderByDescending(d => Sides(d).Count(s => s.Open))
            .ThenByDescending(d => Sides(d).Count(s => s.Editable)).First();
        direction = best;
    }

    private bool Multiple => tables.Count > 1;
    internal bool SelectionValid => map == Find.CurrentMap && WorldRendererUtility.DrawingMap &&
        selectionSize == Find.Selector.SelectedObjects.Count &&
        tables.All(t => t.Owner.Spawned && t.Map == map && t.Owner.Faction == Faction.OfPlayer && Find.Selector.IsSelected(t.Owner));

    private IEnumerable<SplitterTarget> Targets => focus < 0 ? tables : [tables[focus]];
    private SplitterSide[] Sides(int d) => Targets.Select(t => SplitterSide.Read(t, new Rot4(d))).ToArray();

    public override Vector2 InitialSize => new(Math.Min(700, UI.screenWidth - 10),
        Math.Min(Multiple ? 485 : 435, UI.screenHeight - 10));

    protected override void SetInitialSizeAndPosition()
    {
        var size = InitialSize;
        windowRect = new Rect(
            Mathf.Clamp(anchor.center.x - size.x * .52f, 5, Mathf.Max(5, UI.screenWidth - 5 - size.x)),
            Mathf.Clamp(anchor.y - size.y - 7, 5, Mathf.Max(5, UI.screenHeight - 5 - size.y)), size.x, size.y);
    }

    public override void Notify_ResolutionChanged()
    {
        base.Notify_ResolutionChanged();
        SetInitialSizeAndPosition();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!SelectionValid) Close(false);
    }

    public override void PostClose()
    {
        base.PostClose();
        if (filterWindow?.IsOpen == true) filterWindow.Close(false);
    }

    private void SetScope(int table)
    {
        focus = table;
        InvalidateFilterSummary();
    }

    private void PickDirection(int d)
    {
        direction = d;
        InvalidateFilterSummary();
    }

    private void SetOpen(int d, bool open)
    {
        if (!SelectionValid) return;
        PickDirection(d);
        foreach (var side in Sides(d))
        {
            if (open && side.Editable) side.Table.AddOutgoingLink(side.Direction);
            else if (!open && (side.Editable || side.CanClose)) side.Settings.Active = false;
        }
    }

    private void ToggleDirection(int d)
    {
        var sides = Sides(d);
        bool open = sides.Any(s => s.Editable && !s.Open);
        SetOpen(d, open);
    }

    private void SetPriority(DirectionPriority priority)
    {
        if (!SelectionValid) return;
        foreach (var side in Sides(direction).Where(s => s.Editable))
            side.Settings.Priority = priority;
    }

    private void OpenFilter()
    {
        if (!SelectionValid) return;
        var recipients = Sides(direction).Where(s => s.Editable).ToArray();
        if (recipients.Length == 0) return;
        filterWindow = new SplitterFilterWindow(this, recipients);
        Find.WindowStack.Add(filterWindow);
    }

    private void CopyFilter()
    {
        if (!SelectionValid) return;
        int d = direction;
        var recipients = Targets.ToArray();
        var options = map.haulDestinationManager.AllGroups
            .Where(group => group.Settings?.filter != null)
            .Select(group => new FloatMenuOption(group.parent.SlotYielderLabel(), () =>
            {
                if (!SelectionValid) return;
                foreach (var table in recipients)
                {
                    var side = SplitterSide.Read(table, new Rot4(d));
                    if (side.Editable) side.Settings.CopyAllowancesFrom(group.Settings.filter);
                }
                InvalidateFilterSummary();
            })).ToList();
        if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
    }
}
