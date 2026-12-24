using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectRimFactory.AutoMachineTool;

// Map clicks reach this hook after the game windows and before the selector
// starts a selection box. Leave every unrelated designator and event alone.
[HarmonyPatch(typeof(DesignatorManager), nameof(DesignatorManager.ProcessInputEvents))]
internal static class BeltMapInput
{
    private static void Prefix()
    {
        var ev = Event.current;
        if (ev.type is EventType.MouseDown or EventType.MouseDrag or EventType.MouseUp or EventType.KeyDown ||
            ev.rawType == EventType.MouseUp)
            Find.CurrentMap?.GetComponent<BeltControls>()?.InputEvent(ev);
    }
}

[HarmonyPatch]
internal static class BeltDragPreview
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Designator_Build), nameof(Designator_Build.SelectedUpdate));
        yield return AccessTools.Method(typeof(Designator_Build), nameof(Designator_Build.DrawMouseAttachments));
    }

    private static bool Prefix(Designator_Build __instance) =>
        Find.CurrentMap?.GetComponent<BeltControls>()?.DraggingTool != __instance;
}

public sealed partial class BeltControls(Map owner) : MapComponent(owner)
{
    private BeltConstruction drag;
    private TunnelConstruction tunnel;
    private readonly List<Blueprint_Build> placed = [];
    private Designator_Build lastTool;
    internal Designator_Build DraggingTool => drag?.Tool;

    private static bool Available => !Find.Targeter.IsTargeting && !TutorSystem.TutorialMode &&
        !Find.UIRoot.screenshotMode.FiltersCurrentEvent && !Find.WindowStack.AnyWindowAbsorbingAllInput &&
        Find.WindowStack.FloatMenu == null;

    private Thing Selected()
    {
        if (Find.DesignatorManager.SelectedDesignator != null) return null;
        var t = Find.Selector.SingleSelectedThing;
        return t is { Spawned: true } && t.Map == map &&
            t.Faction == Faction.OfPlayer && BeltConstruction.Supports(BeltConstruction.BeltDef(t)) ? t : null;
    }

    internal void ContinueDrag(Thing previous, Thing next)
    {
        if (drag?.Source == previous) drag.Source = next;
    }

    public override void MapComponentUpdate()
    {
        if (drag != null && (!drag.Current || !WorldRendererUtility.DrawingMap)) drag = null;
        if (tunnel != null && (!tunnel.Current || !WorldRendererUtility.DrawingMap)) tunnel = null;
    }

    public override void MapComponentOnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (tunnel != null)
        {
            if (Available && tunnel.Current && !Find.WindowStack.MouseObscuredNow) tunnel.Draw();
        }
        else if (drag != null)
        {
            if (!Available || !drag.Current || !Input.GetMouseButton(0)) { drag = null; return; }
            drag.Sample();
            DrawPath(drag);
        }
        else if (Selected() is { } t && Available && Find.CameraDriver.CurrentViewRect.Contains(t.Position))
            Handles(t, null);
    }

    internal void InputEvent(Event ev)
    {
        if (!Available || drag != null && !drag.Current) { drag = null; return; }
        if (tunnel != null && !tunnel.Current) tunnel = null;
        if (tunnel != null)
        {
            if (ev.type == EventType.MouseDown && ev.button == 1 || KeyBindingDefOf.Cancel.KeyDownEvent)
            {
                tunnel = null;
                return; // The ordinary designator cancels and keeps the entrance.
            }
            if (ev.type == EventType.MouseDown && ev.button == 0 && !Find.WindowStack.MouseObscuredNow)
            {
                var plan = tunnel;
                ev.Use();
                if (!plan.Place(UI.MouseCell(), placed))
                    Messages.Message(plan.Rejection.NullOrEmpty() ? "RFE_Tunnel_Blocked".Translate() : plan.Rejection,
                        MessageTypeDefOf.RejectInput, historical: false);
                else
                {
                    tunnel = null;
                    lastTool = plan.Entrance;
                    Find.DesignatorManager.Select(lastTool);
                }
            }
            return;
        }
        if (drag != null)
        {
            if (ev.type == EventType.MouseDown && ev.button == 1 || KeyBindingDefOf.Cancel.KeyDownEvent)
            {
                drag = null;
                ev.Use();
                SoundDefOf.CancelMode.PlayOneShotOnCamera();
            }
            else if (ev.type == EventType.MouseDrag && ev.button == 0)
            {
                drag.Sample();
                ev.Use();
            }
            else if ((ev.type == EventType.MouseUp || ev.rawType == EventType.MouseUp) && ev.button == 0)
            {
                var plan = drag;
                drag = null;
                if (ev.type != EventType.MouseUp || Find.WindowStack.MouseObscuredNow) return;
                plan.Sample();
                ev.Use();
                if (!plan.Place(placed)) Reject(plan);
                else
                {
                    lastTool = plan.Source == null ? plan.Tool : null;
                    if (plan.Source != null && placed.Count > 0)
                    {
                        Find.Selector.ClearSelection();
                        Find.Selector.Select(placed[^1], playSound: false);
                    }
                }
            }
            return;
        }
        if (ev.type == EventType.KeyDown && ev.control && ev.keyCode == KeyCode.Z &&
            !Find.WindowStack.AnySearchWidgetFocused && CanUndo(Find.Selector.SingleSelectedThing))
        {
            Undo();
            ev.Use();
            return;
        }
        if (ev.type != EventType.MouseDown || ev.button != 0 || Find.WindowStack.MouseObscuredNow) return;
        var manager = Find.DesignatorManager;
        if (manager.SelectedDesignator is Designator_Build entrance &&
            entrance.PlacingDef.defName == TunnelConstruction.EntranceDef && !manager.Dragger.Dragging)
        {
            tunnel = TunnelConstruction.Start(map, entrance, UI.MouseCell());
            if (tunnel != null) ev.Use();
            return;
        }
        if (manager.SelectedDesignator is Designator_Build { PlacingDef: ThingDef def } build &&
            BeltConstruction.Supports(def) && BeltConstruction.IsLine(manager) && !manager.Dragger.Dragging)
            Begin(build, null, ev);
        else if (Selected() is { } t && Find.CameraDriver.CurrentViewRect.Contains(t.Position))
            Handles(t, ev);
    }

    private void Begin(Designator_Build tool, Thing source, Event ev)
    {
        var plan = new BeltConstruction(map, tool, source);
        if (plan.CanStart()) drag = plan;
        else Reject(plan);
        ev.Use();
    }

    private static void Reject(BeltConstruction plan) =>
        Messages.Message(plan.Rejection.NullOrEmpty() ? "RFE_Belt_Blocked".Translate() : plan.Rejection,
            MessageTypeDefOf.RejectInput, historical: false);

    private void Turn(Thing thing, Rot4 facing)
    {
        if (BeltConstruction.Turn(thing, facing)) SoundDefOf.DragSlider.PlayOneShotOnCamera();
    }

    private bool CanUndo(Thing selected)
    {
        if (placed.Count == 0 || selected != placed[^1] &&
            (lastTool == null || Find.DesignatorManager.SelectedDesignator != lastTool)) return false;
        foreach (var plan in placed)
            if (!plan.Spawned || plan.Map != map || plan.Faction != Faction.OfPlayer) return false;
        return true;
    }

    private void Undo()
    {
        foreach (var plan in placed) plan.Destroy(DestroyMode.Cancel);
        placed.Clear();
        lastTool = null;
        SoundDefOf.Designate_Cancel.PlayOneShotOnCamera();
    }
}
