using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.Common;
using ProjectRimFactory.Common.Output;
using ProjectRimFactory.Storage;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Arm = ProjectRimFactory.AutoMachineTool.Building_ItemPuller;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed class RouteCommand : Command
{
    private readonly Thing owner;
    private RouteBadge badge;
    private Rect anchor;
    private int count = 1;
    public RouteCommand(Thing arm, ArmRoute route)
    {
        owner = arm;
        badge = new RouteBadge(1 << route.Input, 1 << route.Output);
        defaultLabel = RouteWindow.T(Find.Selector?.SelectedObjects.Any(t => t is Building_BeltSplitter) == true
            ? "MixedTitle" : "Title");
        defaultDesc = RouteWindow.T("Tip");
        icon = TexUI.RotRightTex;
        defaultIconColor = Color.green;
        iconDrawScale = .667f;
        iconOffset = new Vector2(-.017f, 0f);
    }
    public override string TopRightLabel => count > 1 ? "×" + count : null;
    public override bool GroupsWith(Gizmo other) => other is RouteCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;
    public override void MergeWith(Gizmo other)
    {
        if (other is RouteCommand command)
        {
            count++;
            badge = badge.Merge(command.badge);
        }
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
        if (Find.WindowStack.WindowOfType<RouteWindow>() is { } old) { old.Close(); return; }
        var list = Find.Selector.SelectedObjects.OfType<Thing>()
            .Where(a => a.Spawned && a.Map == Find.CurrentMap && a.Faction == Faction.OfPlayer)
            .Select(ArmTarget.For).Where(a => a != null)
            .OrderByDescending(a => a.Owner.Position.z).ThenBy(a => a.Owner.Position.x).ToList();
        if (!list.Any(a => a.Owner == owner)) return;
        Find.WindowStack.WindowOfType<ArmSettingsWindow>()?.Close(false);
        base.ProcessInput(ev);
        Find.WindowStack.Add(new RouteWindow(list, anchor));
    }
}

// New alerts slide under the panel and get mouse input before the window stack.
// Let the visible route controls handle that press first.
[HarmonyPatch(typeof(AlertsReadout), nameof(AlertsReadout.AlertsReadoutOnGUI))]
internal static class RoutePanelInput
{
    private static void Prefix()
    {
        if (Event.current.type == EventType.MouseDown &&
            Find.WindowStack.WindowOfType<RouteWindow>() is { } panel &&
            panel.windowRect.Contains(Event.current.mousePosition))
            panel.ExtraOnGUI();
    }
}

internal sealed partial class RouteWindow : Window
{
    internal static string T(string key) => ("RFE_Route_" + key).Translate().ToString();
    private enum CellType { Floor, Belt, Storage, Source, Sink, Wall, Offline, Pusher, Edge }
    private sealed class Plan(ArmTarget target)
    {
        public Thing Arm => target.Owner;
        public ArmRoute Route => target.Route;
        public void Set(ArmRoute ends) => target.Route = ends;
        public readonly CellType[] Tiles = new CellType[4];
        public IntVec3 Cell(int dir) => Arm.Position + new Rot4(dir).FacingCell;
        public void Refresh()
        {
            for (int i = 0; i < 4; i++) Tiles[i] = Read(Arm.Map, Cell(i), Arm is Blueprint_Build or Frame);
        }
        public bool Valid(ArmRoute ends) => ends.Input != ends.Output && Allows(Tiles[ends.Input], true) && Allows(Tiles[ends.Output], false);
        public bool CanPick(int dir, bool take) => Allows(Tiles[dir], take) &&
            (dir != (take ? Route.Output : Route.Input) || Valid(Route.Swap()));
        public ArmRoute Recommended()
        {
            int source = -1, sink = -1;
            for (int i = 0; i < 4; i++)
            {
                if (Tiles[i] == CellType.Source) source = source == -1 ? i : -2;
                if (Tiles[i] == CellType.Sink) sink = sink == -1 ? i : -2;
            }
            if (source == -2 || sink == -2) return Route;
            var next = Route;
            if (source >= 0) next = next.At(true, source);
            if (sink >= 0) next = next.At(false, sink);
            return Valid(next) ? next : Route;
        }
    }
    private static bool Allows(CellType kind, bool take) => kind switch
    {
        CellType.Source => take,
        CellType.Sink => !take,
        CellType.Floor or CellType.Storage or CellType.Belt => true,
        _ => false
    };
    private static CellType Read(Map map, IntVec3 c, bool planning)
    {
        if (!c.InBounds(map)) return CellType.Edge;
        bool solid = false;
        foreach (var thing in c.GetThingList(map))
        {
            if (thing is Blueprint_Build or Frame)
            {
                if (thing.TryGetComp<CompPortConstruction>()?.Port is { } planned)
                {
                    if (!planned.CanChangeDirection && !planned.Advanced) return CellType.Pusher;
                    if (planned.Advanced && !planned.MachineAccess) return CellType.Offline;
                    return planned.IOMode == StorageIOMode.Output ? CellType.Source : CellType.Sink;
                }
                if (PortConstruction.IsStore(thing)) return CellType.Storage;
                if (ConstructionTransition.Definition(thing)?.passability == Traversability.Impassable ||
                    thing.TryGetComp<CompArmConstruction>() != null) solid = true;
                continue;
            }
            if (thing is Building_IOPusher) return CellType.Pusher;
            if (thing is Building_StorageUnitIOBase port)
            {
                if (!planning && (port.BoundStorageUnit is not { CanReceiveIO: true } storage || storage.Map != map ||
                    port.GetComp<CompPowerTrader>()?.PowerOn == false)) return CellType.Offline;
                return port.IOMode == StorageIOMode.Output ? CellType.Source : CellType.Sink;
            }
            if (thing is Building_BeltConveyor { IsUnderground: false }) return CellType.Belt;
            if (thing is Arm { IsArm: true }) return CellType.Wall;
            if (thing.def.passability == Traversability.Impassable) solid = true;
        }
        if (c.GetSlotGroup(map) != null) return CellType.Storage;
        return solid || !c.Walkable(map) ? CellType.Wall : CellType.Floor;
    }

    private readonly List<Plan> plans;
    private readonly Map map;
    private readonly Rect anchor;
    private readonly int selectionSize;
    private int focus = -1;
    private bool leftTakes, stepping;
    // Step two remembers its recipients only. The first click already moved the intake.
    private readonly List<Plan> stepTargets = [];
    private IEnumerable<Plan> Editing => stepTargets.Count > 0 ? stepTargets : Targets;
    private void Restart()
    {
        stepTargets.Clear();
        leftTakes = stepping;
    }
    private string notice;
    private Vector2 lastClick;
    private bool Multi => plans.Count > 1;
    private bool Active => map == Find.CurrentMap && WorldRendererUtility.DrawingMap &&
        selectionSize == Find.Selector.SelectedObjects.Count &&
        plans.All(p => p.Arm.Spawned && p.Arm.Map == map && p.Arm.Faction == Faction.OfPlayer &&
            Find.Selector.IsSelected(p.Arm));
    private IEnumerable<Plan> Targets => focus < 0 ? plans : plans.GetRange(focus, 1);

    internal RouteWindow(List<ArmTarget> arms, Rect button)
    {
        map = arms[0].Owner.Map;
        plans = arms.Select(a => new Plan(a)).ToList();
        anchor = button;
        selectionSize = Find.Selector.SelectedObjects.Count;
        doWindowBackground = drawShadow = preventCameraMotion = closeOnAccept = false;
        soundAppear = null;
        foreach (var p in plans) p.Refresh();
    }
    protected override void SetInitialSizeAndPosition() => Layout();
    public override void Notify_ResolutionChanged() { base.Notify_ResolutionChanged(); Layout(); }
    public override void WindowUpdate()
    {
        base.WindowUpdate();
        if (!Active) Close(false);
    }
    public override void OnCancelKeyPressed() { Event.current.Use(); Close(); }

    private void SetSide(IEnumerable<Plan> targets, int dir, bool take)
    {
        bool second = stepTargets.Count > 0;
        var batch = targets.ToArray();
        if (second && batch.Length != stepTargets.Count) { notice = T("UseDiagram"); return; }
        int accepted = 0, changed = 0;
        foreach (var p in batch)
        {
            if (!p.CanPick(dir, take) || (second && dir == p.Route.Input)) continue;
            var ends = p.Route.At(take, dir);
            if (ends != p.Route)
            {
                p.Set(ends);
                changed++;
            }
            if (stepping && take) stepTargets.Add(p);
            accepted++;
        }
        if (accepted == 0) { notice = T("Unavailable"); return; }
        if (second) Restart();
        else leftTakes = false;
        notice = batch.Length > 1 ? T("Updated") + "  ·  " + Total(changed, batch.Length) :
            stepping && take ? T("Finish") : null;
    }
    private void Batch(bool auto)
    {
        int changed = 0;
        foreach (var p in Targets)
        {
            var next = auto ? p.Recommended() : p.Route.Swap();
            if (next == p.Route || !p.Valid(next)) continue;
            p.Set(next);
            changed++;
        }
        notice = changed > 0 ? (auto ? T("Matched") : T("Reversed")) + "  ·  " + changed : T("NoChange");
    }
    private static Vector2 Point(IntVec3 c) => c.ToVector3Shifted().MapToUIPosition();
    private const float Width = 414, Height = 402;
    private void Layout()
    {
        float right = Mathf.Max(6, UI.screenWidth - Width - 160);
        float y = Mathf.Clamp(Mathf.Min(anchor.y - 10, UI.screenHeight - 222) - Height, 7, UI.screenHeight - Height - 6);
        float x = Mathf.Clamp(anchor.center.x - 94, 6, right);
        var choices = new[] { x, right, 12f };
        float cost = float.PositiveInfinity;
        foreach (float left in choices)
        {
            var box = new Rect(left, y, Width, Height);
            var expanded = box.ExpandedBy(UI.CurUICellSize() * 1.65f + 4);
            float score = plans.Count(p => expanded.Contains(Point(p.Arm.Position))) * 10000f + Mathf.Abs(left - right);
            if (score >= cost) continue;
            windowRect = box;
            cost = score;
        }
    }
    public override void ExtraOnGUI()
    {
        if (Active && Event.current.type == EventType.MouseDown && Find.WindowStack.GetsInput(this)) DoWindowContents(windowRect);
    }
    public override void WindowOnGUI()
    {
        if (Active && Event.current.type == EventType.Repaint) DoWindowContents(windowRect);
    }
}
