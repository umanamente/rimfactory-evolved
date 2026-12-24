using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common;

// Keep the original callout save key alongside the per-building overrides.
public sealed class CompSignalCallout : ThingComp
{
    private bool enabled;
    private bool muted;
    private int choices;
    internal bool Enabled => enabled;
    internal bool Muted { get => muted; set => muted = value; }
    internal bool ExtraCallout { get => enabled; set => enabled = value; }
    internal SignalGroup Group => SignalPolicy.For(parent.def.defName);
    internal bool HasNativePanel => SignalPanel.For(parent.def.defName, 0).Surface != SignalSurface.Callout;

    internal bool Supports(MachineIssue issue) =>
        (issue != MachineIssue.Fuel || parent.GetComp<CompRefuelable>() != null) &&
        (issue != MachineIssue.Link || Group != SignalGroup.Conveyors ||
            parent is AutoMachineTool.Building_BeltConveyorUGConnector);

    internal SignalMode Override(MachineIssue issue) => SignalPolicy.Override(choices, issue);
    internal SignalMode ModeFor(MachineIssue issue) => muted || issue == MachineIssue.None ? SignalMode.Off :
        SignalPolicy.Resolve(Group, issue, SignalDefaults.Choices(Group), choices);

    internal void SetMode(MachineIssue issue, SignalMode mode) =>
        choices = SignalPolicy.WithOverride(choices, issue, mode);

    internal void Reset()
    {
        choices = 0;
        muted = false;
        enabled = false;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref enabled, "rfeSignalCallout");
        Scribe_Values.Look(ref muted, "rfeSignalMuted");
        Scribe_Values.Look(ref choices, "rfeSignalModes");
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (Find.Selector.SingleSelectedThing != parent || parent.Faction != Faction.OfPlayer ||
            SignalPolicy.Rules(Group).Length == 0) yield break;
        yield return new Command_Action
        {
            defaultLabel = "RFE.Signal.Settings".Translate(),
            defaultDesc = "RFE.Signal.SettingsDesc".Translate(),
            icon = SignalArt.Toggle,
            groupable = false,
            action = () => Find.WindowStack.Add(new MachineSignalWindow(this))
        };
    }
}
