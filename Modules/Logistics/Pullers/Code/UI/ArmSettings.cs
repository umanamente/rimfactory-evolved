using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

[StaticConstructorOnStartup]
internal static class ArmIcons
{
    internal static readonly Texture2D Command = ContentFinder<Texture2D>.Get("Transit/ExtractionCommand");
    internal static readonly Texture2D Work = ContentFinder<Texture2D>.Get("Transit/ExtractionWork");
    internal static readonly Texture2D Everything = ContentFinder<Texture2D>.Get("Transit/JobEverything");
    internal static readonly Texture2D Keep = ContentFinder<Texture2D>.Get("Transit/JobKeep");
    internal static readonly Texture2D Batches = ContentFinder<Texture2D>.Get("Transit/JobBatches");
    internal static readonly Texture2D Off = ContentFinder<Texture2D>.Get("Drones/RecallControl");
    internal static readonly Texture2D On = ContentFinder<Texture2D>.Get("Drones/LaunchControl");
}

internal sealed class ArmSettingsCommand : Command
{
    private readonly Building_ItemPuller owner;
    private Rect anchor;

    internal ArmSettingsCommand(Building_ItemPuller puller)
    {
        owner = puller;
        defaultLabel = ArmSettingsWindow.T("Title");
        defaultDesc = ArmSettingsWindow.T("Tip");
        icon = ArmIcons.Command;
    }

    public override bool GroupsWith(Gizmo other) => other is ArmSettingsCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;

    private static IEnumerable<Building_ItemPuller> SelectedPullers() =>
        Find.Selector.SelectedObjects.OfType<Building_ItemPuller>()
            .Where(p => p.Spawned && p.Map == Find.CurrentMap && p.Faction == Faction.OfPlayer);

    protected override GizmoResult GizmoOnGUIInt(Rect butRect, GizmoRenderParms parms)
    {
        anchor = butRect;
        return base.GizmoOnGUIInt(butRect, parms);
    }

    public override GizmoResult GizmoOnGUI(Vector2 loc, float maxWidth, GizmoRenderParms parms)
    {
        var result = base.GizmoOnGUI(loc, maxWidth, parms);
        if (Event.current.type != EventType.Repaint) return result;

        int active = 0, total = 0;
        foreach (var puller in SelectedPullers())
        {
            total++;
            if (puller.ExtractionEnabled) active++;
        }
        if (total == 0)
        {
            total = 1;
            active = owner.ExtractionEnabled ? 1 : 0;
        }
        var mark = new Rect(loc.x + GetWidth(maxWidth) - 24f, loc.y, 24f, 24f);
        if (active == 0 || active == total)
            GUI.DrawTexture(mark, active == 0 ? Widgets.CheckboxOffTex : Widgets.CheckboxOnTex);
        else
        {
            Widgets.DrawBoxSolid(new Rect(mark.x + 4, mark.y + 9, 16, 6), Color.black);
            Widgets.DrawBoxSolid(new Rect(mark.x + 5, mark.y + 10, 14, 4), new Color(1, .8f, .47f));
        }
        return result;
    }

    public override void ProcessInput(Event ev)
    {
        if (Find.WindowStack.WindowOfType<ArmSettingsWindow>() is { } current)
        {
            current.Close();
            return;
        }
        var machines = SelectedPullers().ToList();
        if (!machines.Contains(owner)) return;
        Find.WindowStack.WindowOfType<RouteWindow>()?.Close(false);
        base.ProcessInput(ev);
        Find.WindowStack.Add(new ArmSettingsWindow(machines, anchor));
    }
}

internal sealed class ArmSettingsWindow(List<Building_ItemPuller> arms, Rect command) : DevicePanel(arms, command)
{
    internal static string T(string name) => ("RFE_ArmSettings_" + name).Translate().ToString();
    private static readonly Color OffFill = new(.29f, .165f, .17f), OnFill = new(.14f, .286f, .184f);
    private static readonly int[] KeepChips = [10, 20, 40, 75], BatchChips = [1, 10, 20, 75];

    protected override string Title => T("Title");
    protected override float FooterHeight => 40f;

    private void Change(Func<ArmRule, ArmRule> edit)
    {
        foreach (var arm in arms) arm.Rule = edit(arm.Rule);
    }

    protected override void DrawSwitches(Rect rect)
    {
        var active = Common(arms, a => a.ExtractionEnabled);
        if (Switch(ref rect, ArmIcons.On, T("On"), active == true, Green, OnFill)) Turn(true);
        if (Switch(ref rect, ArmIcons.Off, T("Off"), active == false, Red, OffFill)) Turn(false);

        void Turn(bool on)
        {
            foreach (var arm in arms) arm.ExtractionEnabled = on;
        }
    }

    protected override void DrawTiles(Rect rect)
    {
        var job = Common(arms, a => a.Rule.Job);
        Job(0, ArmJob.MoveEverything, ArmIcons.Everything, "Everything");
        Job(1, ArmJob.KeepStocked, ArmIcons.Keep, "Keep", T("KeepTip"));
        Job(2, ArmJob.Batches, ArmIcons.Batches, "Batches", T("BatchesTip"));

        void Job(int index, ArmJob kind, Texture2D picture, string name, string tip = null)
        {
            int count = job == null ? arms.Count(a => a.Rule.Job == kind) : 0;
            if (Tile(rect, index, picture, T(name), job == kind, count, tip)) Change(rule => rule with { Job = kind });
        }
    }

    protected override void DrawBody(Rect rect)
    {
        var job = Common(arms, a => a.Rule.Job);
        if (job is null or ArmJob.MoveEverything)
        {
            Note(rect, job == null ? "RFE_ArmSettings_Mixed".Translate(arms.Count).ToString() : T("EverythingNote"));
            return;
        }
        bool batches = job == ArmJob.Batches;
        var smaller = Common(arms, a => a.Rule.Smaller);
        var line = new Rect(rect.x, rect.y, rect.width, RowHeight);
        var amount = Sentence("rfeAmount", line, T(!batches ? "KeepText" : smaller == true ? "UpToText" : "ExactText"),
            Common(arms, a => a.Rule.Amount));
        var chips = batches ? BatchChips : KeepChips;
        if (Chips(rect.x, line.yMax + 9, chips) is { } chip) amount = chip;
        if (amount is { } value) Change(rule => rule.WithAmount(value));
        if (!batches) return;
        float free = rect.width - ChipsWidth(chips) - 14, width = Mathf.Min(CheckWidth(T("Smaller")), free);
        if (Check(new Rect(rect.xMax - width, line.yMax + 9, width, 28), T("Smaller"), smaller))
            Change(rule => rule with { Smaller = smaller != true });
    }

    protected override (string Text, Color Dot, bool Warning) Status
    {
        get
        {
            if (arms.Count > 1)
            {
                int on = arms.Count(a => a.ExtractionEnabled);
                return ("RFE_ArmSettings_SomeOn".Translate(on, arms.Count), on == 0 ? Red : on == arms.Count ? Green : Gold, false);
            }
            var status = arms[0].Status();
            return (status.Text, status.Mood switch
            {
                Building_ItemPuller.ArmMood.Off => Red,
                Building_ItemPuller.ArmMood.Working => Green,
                _ => Gold
            }, status.Mood == Building_ItemPuller.ArmMood.Stuck);
        }
    }

    protected override void DrawFooter(Rect rect)
    {
        var forbidden = Common(arms, a => a.ExtractForbidden);
        float width = Mathf.Min(CheckWidth(T("Forbidden")), rect.width);
        if (Check(new Rect(rect.x, rect.y, width, rect.height), T("Forbidden"), forbidden))
            foreach (var arm in arms) arm.ExtractForbidden = forbidden != true;
        if (forbidden != false)
            Label(new Rect(rect.x + width + 14, rect.y, rect.width - width - 14, rect.height), T("Unforbid"), Muted, TextAnchor.MiddleRight);
    }
}
