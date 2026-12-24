using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.AutoMachineTool;

[StaticConstructorOnStartup]
internal static class BatchIcons
{
    internal static readonly Texture2D Command = ContentFinder<Texture2D>.Get("Transit/BatchCommand");
    internal static readonly Texture2D Pass = ContentFinder<Texture2D>.Get("Transit/BatchPass");
    internal static readonly Texture2D Collect = ContentFinder<Texture2D>.Get("Transit/BatchCollect");
    internal static readonly Texture2D Fill = ContentFinder<Texture2D>.Get("Transit/BatchFill");
}

internal sealed class BatchCommand : Command
{
    private readonly Building_BeltConveyor owner;
    private Rect anchor;

    internal BatchCommand(Building_BeltConveyor belt)
    {
        owner = belt;
        defaultLabel = BatchWindow.T("Title");
        defaultDesc = BatchWindow.T("Tip");
        icon = BatchIcons.Command;
    }

    public override bool GroupsWith(Gizmo other) => other is BatchCommand;
    public override bool InheritInteractionsFrom(Gizmo other) => false;
    // A belt that collects items looks like any other belt until something arrives.
    public override string TopRightLabel => owner.Batch.Mode switch
    {
        BatchMode.CollectAmount => owner.Batch.Amount.ToStringCached(),
        BatchMode.FillStack => "✓",
        _ => null
    };

    protected override GizmoResult GizmoOnGUIInt(Rect butRect, GizmoRenderParms parms)
    {
        anchor = butRect;
        return base.GizmoOnGUIInt(butRect, parms);
    }

    public override void ProcessInput(Event ev)
    {
        if (Find.WindowStack.WindowOfType<BatchWindow>() is { } current)
        {
            current.Close();
            return;
        }
        var belts = Find.Selector.SelectedObjects.OfType<Building_BeltConveyor>()
            .Where(b => b.Spawned && b.Map == Find.CurrentMap && b.Faction == Faction.OfPlayer && b.SupportsBatch).ToList();
        if (!belts.Contains(owner)) return;
        base.ProcessInput(ev);
        Find.WindowStack.Add(new BatchWindow(belts, anchor));
    }
}

internal sealed class BatchWindow : DevicePanel
{
    internal static string T(string name) => ("RFE_Batch_" + name).Translate().ToString();
    private static readonly int[] AmountChips = [10, 20, 40];
    private readonly List<Building_BeltConveyor> belts;
    // Whether one of the belts leads to another one, so that the same items would stop more than once.
    private readonly bool sameLine;

    internal BatchWindow(List<Building_BeltConveyor> selected, Rect command) : base(selected, command)
    {
        belts = selected;
        var set = new HashSet<Building_BeltConveyor>(selected);
        sameLine = selected.Any(b => b.NextBelt is { } next && set.Contains(next));
    }

    protected override string Title => T("Title");

    private void Change(Func<BeltBatch, BeltBatch> edit)
    {
        foreach (var belt in belts) belt.Batch = edit(belt.Batch);
    }

    protected override void DrawTiles(Rect rect)
    {
        var mode = Common(belts, b => b.Batch.Mode);
        Mode(0, BatchMode.PassThrough, BatchIcons.Pass, "Pass");
        Mode(1, BatchMode.CollectAmount, BatchIcons.Collect, "Collect", T("CollectTip"));
        Mode(2, BatchMode.FillStack, BatchIcons.Fill, "Fill");

        void Mode(int index, BatchMode kind, Texture2D picture, string name, string tip = null)
        {
            int count = mode == null ? belts.Count(b => b.Batch.Mode == kind) : 0;
            if (Tile(rect, index, picture, T(name), mode == kind, count, tip)) Change(batch => batch with { Mode = kind });
        }
    }

    protected override void DrawBody(Rect rect)
    {
        var mode = Common(belts, b => b.Batch.Mode);
        if (mode is null or BatchMode.PassThrough)
        {
            Note(rect, mode == null ? "RFE_Batch_Mixed".Translate(belts.Count).ToString() : T("PassNote"));
            return;
        }
        var line = new Rect(rect.x, rect.y, rect.width, RowHeight);
        if (mode == BatchMode.CollectAmount)
        {
            float chips = ChipsWidth(AmountChips);
            var amount = Sentence("rfeAmount", new Rect(line.x, line.y, line.width - chips - 8, line.height), T("SendAt"),
                Common(belts, b => b.Batch.Amount));
            if (Chips(line.xMax - chips, line.y + 3, AmountChips) is { } chip) amount = chip;
            if (amount is { } value) Change(batch => batch.WithAmount(value));
        }
        else Label(line, T("FillNote"), Paper);

        var timed = Common(belts, b => b.Batch.Timed);
        var row = new Rect(rect.x, line.yMax + 9, rect.width, 28);
        if (Check(new Rect(row.x, row.y, 22, row.height), "", timed)) Toggle();
        if (Sentence("rfeSeconds", new Rect(row.x + 26, row.y, row.width - 26, row.height), T("Timer"),
                Common(belts, b => b.Batch.Seconds), small: true, Toggle) is { } seconds)
            Change(batch => batch.WithSeconds(seconds));

        void Toggle() => Change(batch => batch with { Timed = timed != true });
    }

    protected override (string Text, Color Dot, bool Warning) Status
    {
        get
        {
            var mode = Common(belts, b => b.Batch.Mode);
            int collecting = belts.Count(b => b.Collecting);
            if (belts.Count == 1) return (belts[0].BatchStatus(), collecting > 0 ? Gold : Green, false);
            if (mode == BatchMode.PassThrough) return (T("Passing"), Green, false);
            if (mode != null && sameLine) return ("RFE_Batch_SameLine".Translate(belts.Count), Gold, true);
            return ("RFE_Batch_SomeCollect".Translate(collecting, belts.Count), collecting > 0 ? Gold : Green, false);
        }
    }
}
