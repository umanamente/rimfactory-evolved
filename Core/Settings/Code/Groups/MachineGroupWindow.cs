using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Common.MachineSettings.GroupUi;

namespace ProjectRimFactory.Common.MachineSettings;

internal sealed class MachineGroupWindow : Window
{
    private enum Page { Jobs, Members, Free, Create, Add, Merge, Move, Manage }
    private readonly MachineGroups manager;
    private readonly HashSet<Building_ProgrammableAssembler> free = [];
    private readonly HashSet<Building_ProgrammableAssembler> members = [];
    private readonly HashSet<MachineGroup> merging = [];
    private readonly List<ThingDef> types;
    private ThingDef type;
    private MachineGroup group, mergeDestination;
    private Page page;
    private string name;
    private Vector2 scroll, sideScroll;

    internal MachineGroupWindow(Building_ProgrammableAssembler source, List<Building_ProgrammableAssembler> selected)
    {
        manager = MachineGroups.For(source);
        type = source.def;
        group = manager.Of(source);
        types = manager.Map.listerThings.AllThings.OfType<Building_ProgrammableAssembler>().Where(m => m.Faction == Faction.OfPlayer)
            .Select(m => m.def).Concat(manager.All.Select(g => g.Type)).Append(type).Distinct().OrderBy(d => d.label).ToList();
        foreach (var machine in selected.Where(m => m.def == type && m.Spawned && m.Map == manager.Map))
            if (manager.Of(machine) == null) free.Add(machine);
            else if (manager.Of(machine) == group) members.Add(machine);
        page = group == null ? Page.Free : Page.Jobs;
        name = DefaultName();
        doCloseX = true;
        forcePause = true;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => Size;

    private string DefaultName()
    {
        string prefix = type.LabelCap.ToString().Trim();
        string candidate = prefix[..Math.Min(prefix.Length, 30)];
        for (int i = 2; !manager.ValidName(type, candidate); i++)
        {
            string suffix = " " + i;
            candidate = prefix[..Math.Min(prefix.Length, 30 - suffix.Length)] + suffix;
        }
        return candidate;
    }

    private void Go(Page next) { page = next; scroll = Vector2.zero; }

    private void Choose(MachineGroup next)
    {
        group = next;
        members.Clear();
        Go(group == null ? Page.Free : Page.Jobs);
    }

    public override void DoWindowContents(Rect inRect)
    {
        Fill(inRect, Panel);
        Label(new Rect(12, 4, inRect.width - 70, 35), T("Title"), Paper, GameFont.Medium);
        Fill(new Rect(0, 43, inRect.width, 1), Border);
        float width = Math.Min(218f, inRect.width * .24f);
        DrawSidebar(new Rect(0, 50, width, inRect.height - 50));
        Fill(new Rect(width, 50, 1, inRect.height - 50), Border);
        var body = new Rect(width + 13, 58, inRect.width - width - 23, inRect.height - 66);
        if (group != null && !manager.Contains(group)) Choose(null);
        switch (page)
        {
            case Page.Jobs:
            case Page.Members: DrawGroup(body); break;
            case Page.Free:
            case Page.Create:
            case Page.Add: DrawDevices(body); break;
            case Page.Merge: DrawMerge(body); break;
            case Page.Move: DrawMove(body); break;
            case Page.Manage: DrawManage(body); break;
        }
    }

    private void DrawSidebar(Rect rect)
    {
        Fill(rect, Ink);
        float w = rect.width - 16, x = rect.x + 8, y = rect.y + 10;
        Label(new Rect(x, y, w, 22), T("Type"), Dim, GameFont.Tiny); y += 23;
        if (Button(new Rect(x, y, w, 32), type.LabelCap + " ▾"))
            Find.WindowStack.Add(new FloatMenu(types.Select(d => new FloatMenuOption(d.LabelCap, () =>
            { type = d; free.Clear(); Choose(null); name = DefaultName(); })).ToList()));
        y += 41;
        Label(new Rect(x, y, w, 22), T("Groups"), Dim, GameFont.Tiny); y += 25;
        var groups = manager.OfType(type).OrderBy(g => g.Name).ToList();
        var list = new Rect(x, y, w, Math.Max(70, rect.yMax - y - 110));
        var view = new Rect(0, 0, list.width - 16, Math.Max(list.height, groups.Count * 56));
        Widgets.BeginScrollView(list, ref sideScroll, view);
        for (int i = 0; i < groups.Count; i++)
        {
            var item = groups[i];
            var row = new Rect(0, i * 56, view.width, 52);
            Box(row, item == group ? Selected : Panel);
            Icon(new Rect(row.x + 5, row.y + 7, 35, 35), type.uiIcon);
            Label(new Rect(45, row.y + 3, row.width - 50, 24), item.Name, Paper);
            Label(new Rect(45, row.y + 27, row.width - 50, 19), T("GroupCounts", item.Members.Count, item.Orders.Count), Dim, GameFont.Tiny);
            if (Widgets.ButtonInvisible(row)) Choose(item);
        }
        Widgets.EndScrollView();
        if (Button(new Rect(x, rect.yMax - 98, w, 38), "+ " + T("NewGroup"))) { name = DefaultName(); Go(Page.Create); }
        if (Button(new Rect(x, rect.yMax - 52, w, 40), T("FreeCount", manager.Free(type).Count()))) Choose(null);
    }

    private void DrawGroup(Rect r)
    {
        if (group == null) { Go(Page.Free); return; }
        var selected = group;
        Icon(new Rect(r.x, r.y, 55, 55), type.uiIcon);
        Label(new Rect(r.x + 65, r.y, r.width - 65, 30), selected.Name, Paper, GameFont.Medium);
        Label(new Rect(r.x + 65, r.y + 29, r.width - 65, 24), type.LabelCap + " · " + T("DevicesCount", selected.Members.Count), Dim);
        float w = (r.width - 18) / 4f, y = r.y + 62;
        if (Button(new Rect(r.x, y, w, 33), "+ " + T("AddDevices"), true)) { free.RemoveWhere(m => manager.Of(m) != null); Go(Page.Add); }
        if (Button(new Rect(r.x + w + 6, y, w, 33), T("MergeGroups"))) { merging.Clear(); merging.Add(selected); mergeDestination = selected; name = selected.Name; Go(Page.Merge); }
        if (Button(new Rect(r.x + (w + 6) * 2, y, w, 33), selected.Paused ? T("Resume") : T("Pause"))) selected.Paused = !selected.Paused;
        if (Button(new Rect(r.x + (w + 6) * 3, y, w, 33), T("Manage"))) { name = selected.Name; Go(Page.Manage); }
        y += 42;
        w = (r.width - 12) / 3f;
        Metric(new Rect(r.x, y, w, 56), selected.Orders.Count.ToString(), T("Jobs"));
        Metric(new Rect(r.x + w + 6, y, w, 56), $"{selected.Members.Count(m => m.Machine.DisplayOrder != null)} / {selected.Members.Count}", T("WorkingDevices"));
        Metric(new Rect(r.x + 2 * (w + 6), y, w, 56), selected.Members.Count(m => m.Machine.DisplayOrder != null).ToString(), T("StartedCycles"));
        y += 66;
        float tab = Math.Min(190, r.width * .5f);
        if (Button(new Rect(r.x, y, tab, 33), T("Jobs"), page == Page.Jobs)) Go(Page.Jobs);
        if (Button(new Rect(r.x + tab + 4, y, tab, 33), T("DevicesCount", selected.Members.Count), page == Page.Members)) Go(Page.Members);
        y += 42;
        var content = new Rect(r.x, y, r.width, r.yMax - y);
        if (page == Page.Jobs) DrawJobs(content, selected); else DrawMembers(content, selected);
    }

    private void DrawJobs(Rect r, MachineGroup selected)
    {
        Box(new Rect(r.x, r.y, r.width, 38), Slate);
        Label(new Rect(r.x + 10, r.y, r.width * .46f, 38), T("Queue"), Paper);
        float modeWidth = r.width * .43f;
        if (Button(new Rect(r.xMax - modeWidth - 4, r.y + 3, modeWidth, 32), selected.SharedRepeats ? T("Shared") : T("Individual")))
            StartChange(selected, [], selected.Name, !selected.SharedRepeats);
        var area = new Rect(r.x, r.y + 42, r.width, Math.Max(50, r.height - 86));
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, selected.Orders.Count * 58));
        Widgets.BeginScrollView(area, ref scroll, view);
        var orders = selected.Orders.ToList();
        for (int i = 0; i < orders.Count; i++) DrawJob(new Rect(0, i * 58, view.width, 55), selected, orders[i], i, orders.Count);
        if (orders.Count == 0) Label(new Rect(6, 10, view.width - 12, 40), T("EmptyQueue"), Dim, GameFont.Small, TextAnchor.MiddleCenter);
        Widgets.EndScrollView();
        if (Button(new Rect(r.xMax - 200, r.yMax - 37, 200, 34), "+ " + T("AddJob"), true, selected.Members.Count > 0)) AddRecipe(selected);
        Label(new Rect(r.x + 5, r.yMax - 37, r.width - 212, 34), T("QueueTip"), Dim, GameFont.Tiny);
    }

    private void DrawJob(Rect r, MachineGroup selected, GroupOrder order, int index, int count)
    {
        Box(r, order.Template.suspended ? Ink : Panel);
        float actions = 150, product = Math.Max(135, (r.width - actions) * .53f), numbers = (r.width - actions - product) * .55f;
        Product(new Rect(r.x + 7, r.y + 3, product - 12, 48), order.Template, T("Position", index + 1));
        var bill = order.Template;
        int amount = bill is Bill_Production p ? p.repeatMode == BillRepeatModeDefOf.TargetCount ? p.targetCount : selected.SharedRepeats ? p.repeatCount :
            QueueInput.Sum(selected.Members.Select(m => m.Bills.Find(b => b.OrderId == order.Id)?.Local is Bill_Production local ? Math.Max(0, local.repeatCount) : 0)) : 0;
        Label(new Rect(r.x + product, r.y + 3, numbers, 24), Quantity(bill, amount), Accent);
        Label(new Rect(r.x + product, r.y + 27, numbers, 20), Mode(bill), Dim, GameFont.Tiny);
        int available = selected.Members.Count(m => BillConfiguration.RecipeAvailable(m.Machine, bill));
        var stat = new Rect(r.x + product + numbers, r.y + 3, r.width - product - numbers - actions - 4, 24);
        Label(stat, T("RunningCount", order.Running.Count), order.Template.suspended ? Dim : Accent, GameFont.Tiny);
        Label(new Rect(stat.x, r.y + 27, stat.width, 20), T("AvailableCount", available, selected.Members.Count), available < selected.Members.Count ? Amber : Dim, GameFont.Tiny);
        float x = r.xMax - actions + 1, y = r.y + 7;
        if (Button(new Rect(x, y, 33, 40), "↑", enabled: index > 0)) manager.MoveOrder(selected, order, -1);
        if (Button(new Rect(x + 36, y, 33, 40), "↓", enabled: index + 1 < count)) manager.MoveOrder(selected, order, 1);
        if (Button(new Rect(x + 72, y, 32, 40), order.Template.suspended ? "▶" : "Ⅱ")) manager.SuspendOrder(selected, order);
        if (Button(new Rect(x + 107, y, 37, 40), "…"))
        {
            var machine = selected.Members.FirstOrDefault(m => m.Machine.Spawned && m.Bills.Any(b => b.OrderId == order.Id && b.Local is Bill_Production));
            var options = new List<FloatMenuOption>();
            if (machine != null)
                options.Add(new FloatMenuOption(T("Configure"), () => Find.WindowStack.Add(new Dialog_BillConfig((Bill_Production)machine.Bills.Find(b => b.OrderId == order.Id).Local, machine.Machine.Position))));
            options.Add(new FloatMenuOption(T("DeleteJob"), () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(T("ConfirmDeleteJob"), () => manager.RemoveOrder(selected, order)))));
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }

    private void AddRecipe(MachineGroup selected)
    {
        var recipes = selected.Members.SelectMany(m => m.Machine.Recipes).Distinct().Where(d => d.AvailableNow && !d.mechResurrection && d.gestationCycles == 0)
            .OrderBy(d => d.label).ToList();
        Find.WindowStack.Add(new FloatMenu(recipes.Count == 0 ? [new FloatMenuOption(T("NoRecipes"), null)] :
            recipes.Select(d => new FloatMenuOption(d.LabelCap, () => manager.AddOrder(selected, d))).ToList()));
    }

    private void DrawMembers(Rect r, MachineGroup selected)
    {
        Box(new Rect(r.x, r.y, r.width, 37), Slate);
        Label(new Rect(r.x + 10, r.y, r.width - 220, 37), T("MemberList"), Paper);
        if (Button(new Rect(r.xMax - 198, r.y + 3, 194, 31), T("SelectMap")))
        {
            Find.Selector.ClearSelection();
            foreach (var member in selected.Members.Where(m => m.Machine.Spawned)) Find.Selector.Select(member.Machine);
            Close();
        }
        var area = new Rect(r.x, r.y + 42, r.width, Math.Max(50, r.height - 86));
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, selected.Members.Count * 62));
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < selected.Members.Count; i++) DrawMember(new Rect(0, i * 62, view.width, 58), selected.Members[i].Machine, members, true);
        Widgets.EndScrollView();
        Label(new Rect(r.x + 5, r.yMax - 36, r.width - 300, 34), T("Selected", members.Count), Dim);
        if (Button(new Rect(r.xMax - 286, r.yMax - 37, 140, 34), T("Transfer"), enabled: members.Count > 0)) Go(Page.Move);
        if (Button(new Rect(r.xMax - 140, r.yMax - 37, 140, 34), T("Leave"), enabled: members.Count > 0, danger: true))
            StartChange(null, members, selected.Name, false, independent: true);
    }

    private void DrawMember(Rect r, Building_ProgrammableAssembler machine, HashSet<Building_ProgrammableAssembler> selection, bool grouped)
    {
        Box(r, selection.Contains(machine) ? Selected : Panel);
        if (Check(new Rect(r.x + 8, r.y + 19, 20, 20), selection.Contains(machine)))
        { if (!selection.Add(machine)) selection.Remove(machine); }
        Icon(new Rect(r.x + 35, r.y + 5, 45, 45), machine.def.uiIcon);
        float description = r.width - 195;
        string location = machine.Spawned ? $"({machine.Position.x}, {machine.Position.z})" : T("Uninstalled");
        Label(new Rect(r.x + 88, r.y + 2, description, 24), $"{machine.LabelCap} {location}", Paper);
        var report = machine.DisplayOrder;
        string status = !machine.Spawned ? T("Uninstalled") : report != null ? T("Working") + " · " + report.Bill.LabelCap : machine.DisplayPowered ? T("Waiting") : T("Off");
        if (machine.Spawned)
        {
            if (machine.GetComp<CompBreakdownable>()?.BrokenDown == true) status = T("Broken");
            else
            {
                var signal = machine.Signal;
                if (signal.Input != MachineIssue.None) status += " · " + ("RFE.Signal.Name." + signal.Input).Translate();
                if (signal.Output != MachineIssue.None) status += " · " + ("RFE.Signal.Name." + signal.Output).Translate();
            }
        }
        if (!grouped) status += " · " + T("JobsCount", machine.BillStack.Count);
        Label(new Rect(r.x + 88, r.y + 26, description, 20), status, report != null ? Accent : Dim, GameFont.Tiny);
        if (report != null)
        {
            var bar = new Rect(r.x + 88, r.y + 47, Math.Min(105, description), 4);
            Fill(bar, Border); Fill(new Rect(bar.x, bar.y, bar.width * report.Progress, bar.height), Accent);
        }
        if (Button(new Rect(r.xMax - 102, r.y + 11, 94, 36), T("Locate"), enabled: machine.Spawned))
        { CameraJumper.TryJumpAndSelect(machine); Close(); }
    }

    private void DrawDevices(Rect r)
    {
        bool creating = page == Page.Create, adding = page == Page.Add;
        string title = creating ? T("NewGroup") : adding ? T("AddDevices") + " · " + group.Name : T("FreeDevices");
        Label(new Rect(r.x, r.y, r.width, 34), title, Paper, GameFont.Medium);
        var available = manager.Free(type).ToList();
        free.RemoveWhere(m => !available.Contains(m));
        var near = free.SelectMany(manager.AdjacentGroups).ToHashSet();
        float y = r.y + 42;
        if (creating)
        {
            Label(new Rect(r.x, y, 115, 32), T("Name"), Dim);
            name = Widgets.TextField(new Rect(r.x + 118, y, r.width - 118, 32), name);
            y += 42;
        }
        float choicesWidth = !creating && !adding && r.width >= 500 ? Math.Min(265, r.width * .38f) : 0;
        var list = new Rect(r.x, y, r.width - choicesWidth - (choicesWidth > 0 ? 8 : 0), r.yMax - y - 44);
        var ordered = available.OrderByDescending(m => adding ? manager.AdjacentGroups(m).Contains(group) : manager.AdjacentGroups(m).Count > 0).ToList();
        var view = new Rect(0, 0, list.width - 16, Math.Max(list.height, ordered.Count * 62));
        Widgets.BeginScrollView(list, ref scroll, view);
        for (int i = 0; i < ordered.Count; i++) DrawMember(new Rect(0, i * 62, view.width, 58), ordered[i], free, false);
        if (ordered.Count == 0) Label(new Rect(0, 0, view.width, 40), T("NoFree"), Dim, GameFont.Small, TextAnchor.MiddleCenter);
        Widgets.EndScrollView();
        if (choicesWidth > 0) DrawJoinChoices(new Rect(list.xMax + 8, y, choicesWidth, list.height), near);
        Label(new Rect(r.x, r.yMax - 37, r.width - 252, 34), T("Selected", free.Count), Dim);
        if (!creating && !adding)
        {
            if (Button(new Rect(r.xMax - 240, r.yMax - 37, 116, 34), T("NewGroup"), true, free.Count > 0)) { name = DefaultName(); Go(Page.Create); }
            if (Button(new Rect(r.xMax - 118, r.yMax - 37, 118, 34), T("Join"), enabled: free.Count > 0 && manager.OfType(type).Any()))
                Find.WindowStack.Add(new FloatMenu(manager.OfType(type).OrderByDescending(near.Contains).Select(g => new FloatMenuOption(g.Name, () => Join(g))).ToList()));
        }
        else
        {
            if (Button(new Rect(r.xMax - 240, r.yMax - 37, 100, 34), T("Back"))) Go(adding ? Page.Jobs : Page.Free);
            bool valid = free.Count > 0 && (!creating || manager.ValidName(type, name));
            if (Button(new Rect(r.xMax - 132, r.yMax - 37, 132, 34), T("Continue"), true, valid))
            { if (creating) StartChange(null, free, name, true); else Join(group); }
        }
    }

    private void DrawJoinChoices(Rect r, HashSet<MachineGroup> nearby)
    {
        var choices = manager.OfType(type).OrderByDescending(nearby.Contains).ThenBy(g => g.Name).ToList();
        Box(r, Ink);
        Label(new Rect(r.x + 8, r.y + 4, r.width - 16, 25), T("JoinExisting"), Paper);
        var area = new Rect(r.x + 5, r.y + 30, r.width - 10, r.height - 34);
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, choices.Count * 61));
        Vector2 position = joinScroll;
        Widgets.BeginScrollView(area, ref position, view);
        joinScroll = position;
        for (int i = 0; i < choices.Count; i++)
        {
            var candidate = choices[i];
            var row = new Rect(0, i * 61, view.width, 56);
            Box(row, nearby.Contains(candidate) ? Selected : Panel);
            Label(new Rect(row.x + 5, row.y + 2, row.width - 10, 22), candidate.Name, Paper);
            Label(new Rect(row.x + 5, row.y + 24, row.width - 10, 18), T("GroupCounts", candidate.Members.Count, candidate.Orders.Count), Dim, GameFont.Tiny);
            if (nearby.Contains(candidate)) Label(new Rect(row.x + 5, row.y + 40, row.width - 10, 13), T("Adjacent"), Accent, GameFont.Tiny);
            if (free.Count > 0 && Widgets.ButtonInvisible(row)) Join(candidate);
        }
        Widgets.EndScrollView();
    }
    private Vector2 joinScroll;

    private void Join(MachineGroup destination)
    {
        var joining = free.Where(m => manager.Of(m) == null && m.Spawned).ToList();
        if (joining.Count == 0) return;
        if (destination.SharedRepeats && joining.All(m => m.BillStack.Count == 0 && m.DisplayOrder == null))
        { manager.Join(destination, joining); free.Clear(); Choose(destination); }
        else StartChange(destination, joining, destination.Name, destination.SharedRepeats);
    }

    private void DrawMerge(Rect r)
    {
        Label(new Rect(r.x, r.y, r.width, 34), T("MergeGroups"), Paper, GameFont.Medium);
        Label(new Rect(r.x, r.y + 38, r.width, 28), T("MergeTip"), Dim, GameFont.Tiny, wrap: true);
        var choices = manager.OfType(type).ToList();
        var area = new Rect(r.x, r.y + 72, r.width, r.height - 195);
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, choices.Count * 56));
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < choices.Count; i++)
        {
            var item = choices[i]; var row = new Rect(0, i * 56, view.width, 52);
            Box(row, merging.Contains(item) ? Selected : Panel);
            if (Check(new Rect(row.x + 8, row.y + 16, 20, 20), merging.Contains(item)))
            { if (!merging.Add(item)) merging.Remove(item); if (mergeDestination != null && !merging.Contains(mergeDestination)) mergeDestination = null; }
            Label(new Rect(row.x + 38, row.y + 2, row.width - 46, 24), item.Name, Paper);
            Label(new Rect(row.x + 38, row.y + 27, row.width - 46, 20), T("GroupCounts", item.Members.Count, item.Orders.Count), Dim, GameFont.Tiny);
        }
        Widgets.EndScrollView();
        float y = r.yMax - 114;
        if (Button(new Rect(r.x, y, r.width, 32), T("Destination") + " · " + (mergeDestination?.Name ?? T("NewGroup"))))
            Find.WindowStack.Add(new FloatMenu(merging.Select(g => new FloatMenuOption(g.Name, () => { mergeDestination = g; name = g.Name; }))
                .Append(new FloatMenuOption(T("NewGroup"), () => { mergeDestination = null; name = DefaultName(); })).ToList()));
        Label(new Rect(r.x, y + 37, 115, 32), T("Name"), Dim);
        name = Widgets.TextField(new Rect(r.x + 118, y + 37, r.width - 118, 32), name);
        if (Button(new Rect(r.x, r.yMax - 37, 100, 34), T("Back"))) Go(Page.Jobs);
        if (Button(new Rect(r.xMax - 180, r.yMax - 37, 180, 34), T("Compare"), true, merging.Count >= 2))
            StartChange(mergeDestination, [], name, mergeDestination?.SharedRepeats ?? true, wholeGroups: merging);
    }

    private void DrawMove(Rect r)
    {
        Label(new Rect(r.x, r.y, r.width, 34), T("Transfer") + " · " + T("Selected", members.Count), Paper, GameFont.Medium);
        Label(new Rect(r.x, r.y + 37, r.width, 38), T("TransferTip"), Amber, GameFont.Tiny, wrap: true);
        var list = manager.OfType(type).Where(g => g != group).OrderBy(g => g.Name).ToList();
        var area = new Rect(r.x, r.y + 83, r.width, r.height - 130);
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, list.Count * 53));
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < list.Count; i++)
        {
            var target = list[i];
            if (Button(new Rect(0, i * 53, view.width, 48), SettingsText.T("GroupName", target.Name, target.Members.Count)))
                StartChange(target, members, target.Name, target.SharedRepeats);
        }
        Widgets.EndScrollView();
        if (Button(new Rect(r.x, r.yMax - 37, 100, 34), T("Back"))) Go(Page.Members);
        if (Button(new Rect(r.xMax - 210, r.yMax - 37, 210, 34), T("SplitNew"), true, members.Count > 0))
            StartChange(null, members, DefaultName(), group.SharedRepeats);
    }

    private void DrawManage(Rect r)
    {
        Label(new Rect(r.x, r.y, r.width, 34), T("Manage") + " · " + group.Name, Paper, GameFont.Medium);
        Label(new Rect(r.x, r.y + 44, 130, 34), T("Name"), Dim);
        name = Widgets.TextField(new Rect(r.x + 133, r.y + 44, r.width - 246, 34), name);
        if (Button(new Rect(r.xMax - 108, r.y + 44, 108, 34), T("Save"), enabled: manager.ValidName(type, name, group))) { group.Name = name.Trim(); Go(Page.Jobs); }
        Box(new Rect(r.x, r.y + 96, r.width, 70), Ink);
        Label(new Rect(r.x + 10, r.y + 99, r.width - 180, 28), T("Dissolve"), GroupUi.Danger);
        Label(new Rect(r.x + 10, r.y + 129, r.width - 180, 30), T("DissolveTip"), Dim, GameFont.Tiny, wrap: true);
        if (Button(new Rect(r.xMax - 156, r.y + 112, 146, 38), T("Dissolve"), danger: true))
        {
            if (group.Members.Count == 0) Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(T("ConfirmEmptyDissolve"), () => { manager.Dissolve(group); Choose(null); }));
            else StartChange(null, group.Members.Select(m => m.Machine), group.Name, false, independent: true);
        }
        if (Button(new Rect(r.x, r.yMax - 37, 100, 34), T("Back"))) Go(Page.Jobs);
    }

    private void StartChange(MachineGroup destination, IEnumerable<Building_ProgrammableAssembler> machines, string resultName,
        bool shared, bool independent = false, IEnumerable<MachineGroup> wholeGroups = null)
    {
        var plan = new GroupChangePlan(manager, destination, type, machines, resultName, shared, independent, wholeGroups);
        Find.WindowStack.Add(new GroupChangeWindow(plan, result =>
        {
            free.Clear(); members.Clear();
            if (result != null) Choose(result);
            else Choose(group != null && manager.Contains(group) ? group : null);
        }));
    }
}
