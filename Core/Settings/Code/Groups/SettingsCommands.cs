using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

public sealed class MachineSettingsClipboard : GameComponent
{
    internal MachineSettingsSnapshot Snapshot;
    public MachineSettingsClipboard(Game game) { }
    internal static MachineSettingsClipboard CurrentBuffer => Current.Game.GetComponent<MachineSettingsClipboard>();
}

internal enum MachineSettingsAction { Copy, Paste, Group }

internal static class SettingsText
{
    internal static string T(string key, params NamedArgument[] args) => ("RFE_MachineSettings_" + key).Translate(args);
}

internal sealed class MachineSettingsCommand : Command
{
    private readonly Building owner;
    private readonly MachineSettingsAction mode;
    private readonly bool joinSuggested;
    private static IEnumerable<Building> Selection => Find.Selector.SelectedObjects.OfType<Building>()
        .Where(b => b.Spawned && b.Faction == Faction.OfPlayer && MachineSettingsSnapshot.Supports(b));
    internal MachineSettingsCommand(Building owner, MachineSettingsAction mode)
    {
        this.owner = owner;
        this.mode = mode;
        defaultLabel = SettingsText.T(mode.ToString());
        defaultDesc = SettingsText.T(mode + "Tip");
        icon = mode switch
        {
            MachineSettingsAction.Copy => ContentFinder<Texture2D>.Get("UI/Commands/CopySettings"),
            MachineSettingsAction.Paste => ContentFinder<Texture2D>.Get("UI/Commands/PasteSettings"),
            _ => ContentFinder<Texture2D>.Get("PRFUi/MachineGroup")
        };
        if (mode == MachineSettingsAction.Paste)
        {
            if (MachineSettingsClipboard.CurrentBuffer.Snapshot is { } saved)
                defaultDesc += "\n" + SettingsText.T("Buffer", saved.Label, string.Join(", ", saved.Sections.Select(s => SettingsText.T(s.ToString()))));
            else Disable(SettingsText.T("Empty"));
        }
        if (mode == MachineSettingsAction.Group)
        {
            iconDrawScale = .85f;
            iconOffset = new Vector2(0, -.09f);
            if (owner is Building_ProgrammableAssembler machine && MachineGroups.For(machine) is { } manager)
            {
                if (manager.Of(machine) is { } group)
                {
                    defaultLabel = SettingsText.T("GroupName", group.Name, group.Members.Count);
                    defaultDesc += "\n" + SettingsText.T(group.SharedRepeats ? "Shared" : "Individual");
                }
                else if (manager.AdjacentGroups(machine).Count > 0)
                {
                    joinSuggested = true;
                    defaultLabel = SettingsText.T("JoinNearby");
                    defaultDesc += "\n" + SettingsText.T("NearbyTip");
                }
            }
        }
    }

    public override bool GroupsWith(Gizmo other) => other is MachineSettingsCommand command && command.mode == mode;
    public override bool InheritInteractionsFrom(Gizmo other) => false;
    public override bool InheritFloatMenuInteractionsFrom(Gizmo other) => false;

    protected override GizmoResult GizmoOnGUIInt(Rect butRect, GizmoRenderParms parms)
    {
        var result = base.GizmoOnGUIInt(butRect, parms);
        if (!joinSuggested || Event.current.type != EventType.Repaint) return result;
        MachineGroupOverlay.DrawJoinBadge(butRect);
        return result;
    }

    public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
    {
        get
        {
            if (mode == MachineSettingsAction.Group)
            {
                yield return new FloatMenuOption(SettingsText.T("Manage"), OpenGroup);
                if (owner is Building_ProgrammableAssembler machine && MachineGroups.For(machine)?.Of(machine) is { } group)
                {
                    yield return new FloatMenuOption(SettingsText.T("SelectMembers"), () =>
                    {
                        Find.Selector.ClearSelection();
                        foreach (var member in group.Members.Where(m => m.Machine.Spawned && m.Machine.Map == owner.Map))
                            Find.Selector.Select(member.Machine);
                    });
                }
            }
            else
            {
                yield return new FloatMenuOption(SettingsText.T("Advanced"), () => Execute(true));
                var snapshot = mode == MachineSettingsAction.Copy ? new MachineSettingsSnapshot(owner) : MachineSettingsClipboard.CurrentBuffer.Snapshot;
                if (snapshot == null) yield break;
                foreach (var section in snapshot.Sections)
                {
                    var chosen = section;
                    yield return new FloatMenuOption(SettingsText.T("Only", SettingsText.T(chosen.ToString())), () =>
                    {
                        if (mode == MachineSettingsAction.Copy) SelectSource(false, chosen);
                        else Paste(false, chosen);
                    });
                }
            }
        }
    }

    public override void ProcessInput(Event ev)
    {
        base.ProcessInput(ev);
        Execute(false);
    }

    private void Execute(bool advanced)
    {
        switch (mode)
        {
            case MachineSettingsAction.Copy: SelectSource(advanced); break;
            case MachineSettingsAction.Paste: Paste(advanced); break;
            default: OpenGroup(); break;
        }
    }

    private void SelectSource(bool advanced, SettingsSection? section = null)
    {
        var sources = Selection.ToList();
        if (sources.Count <= 1) Copy(owner, advanced, section);
        else Find.WindowStack.Add(new FloatMenu(sources.Select(source => new FloatMenuOption(
            $"{source.LabelCap} ({source.Position.x}, {source.Position.z})", () => Copy(source, advanced, section))).ToList()));
    }

    private static void Copy(Building source, bool advanced, SettingsSection? section)
    {
        if (!source.Spawned) return;
        var snapshot = new MachineSettingsSnapshot(source);
        if (section.HasValue && !snapshot.Sections.Contains(section.Value))
        {
            Messages.Message(SettingsText.T("NoSettings"), MessageTypeDefOf.RejectInput, false);
            return;
        }
        void Save(HashSet<SettingsSection> sections, bool _)
        {
            snapshot.Restrict(sections);
            MachineSettingsClipboard.CurrentBuffer.Snapshot = snapshot;
            Messages.Message(SettingsText.T("Copied", snapshot.Label), MessageTypeDefOf.NeutralEvent, false);
        }
        if (advanced) Find.WindowStack.Add(new SettingsSectionsWindow(snapshot, false, Save));
        else Save(section.HasValue ? [section.Value] : snapshot.Sections.ToHashSet(), false);
    }

    private static void Paste(bool advanced, SettingsSection? section = null)
    {
        if (MachineSettingsClipboard.CurrentBuffer.Snapshot is not { } snapshot) return;
        var targets = Selection.ToList();
        void Apply(HashSet<SettingsSection> sections, bool append)
        {
            var valid = targets.Where(t => t.Spawned && t.Faction == Faction.OfPlayer && snapshot.CanApply(t, sections)).ToList();
            if (valid.Count == 0) { Messages.Message(SettingsText.T("NoTargets"), MessageTypeDefOf.RejectInput, false); return; }
            void Commit()
            {
                var groups = new HashSet<MachineGroup>();
                var benches = new HashSet<Building_WorkTable>();
                int skipped = targets.Count - valid.Count;
                foreach (var target in valid)
                    if (target.Spawned && target.Faction == Faction.OfPlayer) skipped += snapshot.Apply(target, sections, append, groups, benches);
                Messages.Message(SettingsText.T("Pasted", valid.Count, skipped), MessageTypeDefOf.NeutralEvent, false);
            }
            bool affectsOtherMembers = sections.Contains(SettingsSection.Bills) && valid.OfType<Building_ProgrammableAssembler>().Any(m =>
                MachineGroups.For(m)?.Of(m) is { } group && group.Members.Any(member => !valid.Contains(member.Machine)));
            bool preview = affectsOtherMembers || valid.Any(t => t.def != snapshot.Type || t.Map != snapshot.Map) ||
                valid.Count != targets.Count || (!append && sections.Contains(SettingsSection.Bills) &&
                (snapshot.Bills?.Count == 0 || valid.Any(t => MachineSettingsSnapshot.BenchOf(t) is { } table && table is not Building_ProgrammableAssembler && table.BillStack.Count > 0)));
            if (preview) Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(SettingsText.T("ConfirmPaste", valid.Count), Commit));
            else Commit();
        }
        if (advanced) Find.WindowStack.Add(new SettingsSectionsWindow(snapshot, true, Apply));
        else Apply(section.HasValue ? [section.Value] : snapshot.Sections.ToHashSet(), false);
    }

    private void OpenGroup()
    {
        if (owner is not Building_ProgrammableAssembler source || !source.Spawned) return;
        var machines = Selection.OfType<Building_ProgrammableAssembler>().Where(m => m.def == source.def).ToList();
        if (!machines.Contains(source)) machines.Add(source);
        Find.WindowStack.Add(new MachineGroupWindow(source, machines));
    }
}

internal sealed class SettingsSectionsWindow : Window
{
    private readonly MachineSettingsSnapshot snapshot;
    private readonly bool paste;
    private readonly Action<HashSet<SettingsSection>, bool> apply;
    private readonly HashSet<SettingsSection> selected;
    private bool append;
    public SettingsSectionsWindow(MachineSettingsSnapshot snapshot, bool paste, Action<HashSet<SettingsSection>, bool> apply)
    {
        this.snapshot = snapshot;
        this.paste = paste;
        this.apply = apply;
        selected = snapshot.Sections.ToHashSet();
        forcePause = true;
        doCloseX = true;
    }
    public override Vector2 InitialSize => new(480, 220 + snapshot.Sections.Count() * 29);
    public override void DoWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.Label(SettingsText.T(paste ? "Paste" : "Copy") + " — " + snapshot.Label);
        listing.GapLine();
        foreach (var section in snapshot.Sections)
        {
            bool enabled = selected.Contains(section);
            string label = SettingsText.T(section.ToString());
            if (section == SettingsSection.Bills) label += " (" + snapshot.Bills.Count + ")";
            listing.CheckboxLabeled(label, ref enabled);
            if (enabled) selected.Add(section); else selected.Remove(section);
        }
        if (paste && selected.Contains(SettingsSection.Bills)) listing.CheckboxLabeled(SettingsText.T("Append"), ref append);
        listing.Gap();
        if (listing.ButtonText(SettingsText.T("All"))) foreach (var section in snapshot.Sections) selected.Add(section);
        if (listing.ButtonText(SettingsText.T("None"))) selected.Clear();
        if (selected.Count > 0 && listing.ButtonText(SettingsText.T(paste ? "Paste" : "Copy")))
        {
            Close();
            apply(selected, append);
        }
        listing.End();
    }
}
