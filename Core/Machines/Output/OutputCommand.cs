using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.Output;

internal sealed class OutputCommand : Command
{
    private readonly CompOutputAdjustable owner;
    private OutputBadge badge;
    private Rect anchor;

    public OutputCommand(CompOutputAdjustable machine)
    {
        owner = machine;
        defaultLabel = OutputText.Get("Button");
        defaultDesc = OutputText.Get("Description");
        badge = OutputBadge.For(machine);
        icon = TexUI.RotRightTex;
        defaultIconColor = Color.green;
        iconDrawScale = .667f;
        iconOffset = new Vector2(-.017f, 0f);
    }

    public override bool GroupsWith(Gizmo other) => other is OutputCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;

    public override void MergeWith(Gizmo other)
    {
        if (other is OutputCommand command) badge = badge.Merge(command.badge);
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
        // The command bar can receive a second click before the open picker.
        if (Find.WindowStack.WindowOfType<OutputWindow>() is { } picker)
        {
            if (ev.button == 1) picker.OnCancelKeyPressed();
            else picker.Close();
            return;
        }
        var machines = Find.Selector.SelectedObjects.OfType<ThingWithComps>()
            .Where(t => t.Spawned && t.Map == Find.CurrentMap)
            .Select(t => t.GetComp<CompOutputAdjustable>())
            .Where(c => c is { Visible: true, OutputCells.Count: > 0 })
            .OrderBy(c => c.parent.Position.x).ThenByDescending(c => c.parent.Position.z).ToList();
        if (!machines.Contains(owner)) return;
        base.ProcessInput(ev);
        Find.WindowStack.Add(new OutputWindow(anchor, new OutputSelection(machines)));
    }
}

// Avoid drawing the competing ingredient and power fields underneath the
// cell picker. Returning to normal selection restores the original overlays.
[HarmonyPatch]
internal static class OutputSelectionOverlays
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Building_ProgrammableAssembler), nameof(Building_ProgrammableAssembler.DrawExtraSelectionOverlays));
        yield return AccessTools.Method(typeof(CompPowerWorkSetting), nameof(CompPowerWorkSetting.PostDrawExtraSelectionOverlays));
    }

    private static bool Prefix() => !Find.WindowStack.IsOpen<OutputWindow>();
}
