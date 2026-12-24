using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;
using static ProjectRimFactory.Common.MachineSettings.GroupUi;

namespace ProjectRimFactory.Common.MachineSettings;

internal sealed class GroupChangeWindow : Window
{
    private enum Step { Allocate, Reconcile, Review }
    private readonly GroupChangePlan plan;
    private readonly Action<MachineGroup> applied;
    private readonly Dictionary<object, string> buffers = [];
    private readonly Dictionary<QueueInput, Dictionary<string, string>> descriptions = [];
    private Step step;
    private QueueMatch match;
    private QueueResult result;
    private Vector2 scroll, detailScroll, sourceScroll;
    private bool allFields;

    internal GroupChangeWindow(GroupChangePlan plan, Action<MachineGroup> applied)
    {
        this.plan = plan;
        this.applied = applied;
        step = plan.Allocations.Any() ? Step.Allocate : Step.Reconcile;
        match = plan.Matches.FirstOrDefault();
        plan.BuildResults();
        doCloseX = true;
        forcePause = true;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => Size;

    private void Go(Step next)
    {
        step = next;
        scroll = detailScroll = Vector2.zero;
        if (step == Step.Review) result = plan.Results.FirstOrDefault();
    }

    private void Rebuild()
    {
        plan.BuildResults();
        result = plan.Results.FirstOrDefault();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Fill(inRect, Panel);
        Label(new Rect(12, 3, inRect.width - 55, 34), T(step == Step.Allocate ? "Allocation" : step == Step.Reconcile ? "Compare" : "Review"), Paper, GameFont.Medium);
        Label(new Rect(12, 38, inRect.width - 16, 22), T("PlanSummary", plan.Sources.Count, plan.Machines.Count), Dim, GameFont.Tiny);
        Fill(new Rect(0, 65, inRect.width, 1), Border);
        float leftWidth = Math.Min(195, inRect.width * .19f);
        DrawSources(new Rect(0, 70, leftWidth, inRect.height - 70));
        Fill(new Rect(leftWidth, 70, 1, inRect.height - 70), Border);
        var body = new Rect(leftWidth + 12, 75, inRect.width - leftWidth - 21, inRect.height - 80);
        DrawHeader(body);
        float header = plan.Independent ? 37 : 76;
        var content = new Rect(body.x, body.y + header, body.width, body.height - header - 47);
        switch (step)
        {
            case Step.Allocate: DrawAllocation(content); break;
            case Step.Reconcile: DrawMatches(content); break;
            case Step.Review: DrawReview(content); break;
        }
        DrawFooter(new Rect(body.x, body.yMax - 41, body.width, 39));
    }

    private void DrawSources(Rect rect)
    {
        Fill(rect, Ink);
        Label(new Rect(rect.x + 8, rect.y + 4, rect.width - 16, 25), T("Sources"), Dim, GameFont.Tiny);
        var area = new Rect(rect.x + 5, rect.y + 34, rect.width - 10, rect.height - 64);
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, plan.Sources.Count * 72));
        Widgets.BeginScrollView(area, ref sourceScroll, view);
        for (int i = 0; i < plan.Sources.Count; i++)
        {
            var source = plan.Sources[i];
            var row = new Rect(0, i * 72, view.width, 67);
            Box(row, Panel);
            Icon(new Rect(row.x + 5, row.y + 6, 30, 30), plan.Type.uiIcon);
            Label(new Rect(row.x + 40, row.y + 2, row.width - 44, 24), source.Name, Paper);
            Label(new Rect(row.x + 5, row.y + 31, row.width - 10, 16), T("GroupCounts", source.Machines.Count, source.Orders.Count), Dim, GameFont.Tiny);
            if (source.Partial) Label(new Rect(row.x + 5, row.y + 47, row.width - 10, 17), T("PartOfGroup", source.Machines.Count, source.OriginalMembers.Count), Amber, GameFont.Tiny);
        }
        Widgets.EndScrollView();
    }

    private void DrawHeader(Rect body)
    {
        string steps = (plan.Allocations.Any() ? T("Allocation") + "  ›  " : "") + T("Compare") + "  ›  " + T("Review");
        Label(new Rect(body.x, body.y, body.width, 26), steps, Accent, GameFont.Tiny);
        if (plan.Independent) return;
        float modeWidth = Math.Min(245, body.width * .42f);
        Label(new Rect(body.x, body.y + 31, 90, 34), T("Name"), Dim);
        plan.Name = Widgets.TextField(new Rect(body.x + 92, body.y + 32, body.width - modeWidth - 100, 32), plan.Name);
        if (Button(new Rect(body.xMax - modeWidth, body.y + 32, modeWidth, 32), plan.Shared ? T("Shared") : T("Individual")))
        {
            plan.Shared = !plan.Shared;
            Rebuild();
        }
    }

    private void DrawAllocation(Rect r)
    {
        var items = plan.Allocations.ToList();
        Box(new Rect(r.x, r.y, r.width, 50), Slate);
        Label(new Rect(r.x + 8, r.y + 3, r.width - 16, 44), T("AllocationTip"), Amber, GameFont.Small, wrap: true);
        var area = new Rect(r.x, r.y + 57, r.width, r.height - 57);
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, items.Count * 72));
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < items.Count; i++)
        {
            var input = items[i]; var row = new Rect(0, i * 72, view.width, 68);
            Box(row, Panel);
            Product(new Rect(row.x + 7, row.y + 9, row.width * .42f, 50), input.Template, input.Source.Name);
            float x = row.width * .47f;
            Label(new Rect(x, row.y + 3, row.width - x - 84, 25), T("FutureAvailable", input.AvailableFuture), Paper);
            Label(new Rect(x, row.y + 30, row.width - x - 84, 30), T("MovingRunning", input.Running.Count), Dim, GameFont.Tiny, wrap: true);
            int value = Numeric(new Rect(row.xMax - 76, row.y + 16, 68, 32), input, input.FutureMoved, input.AvailableFuture);
            input.FutureMoved = value;
        }
        Widgets.EndScrollView();
    }

    private void DrawMatches(Rect r)
    {
        int conflicts = plan.Matches.Count(m => !m.Equivalent);
        Box(new Rect(r.x, r.y, r.width, 34), Selected);
        Label(new Rect(r.x + 8, r.y, r.width - 16, 34), T("AnalysisSummary", plan.Results.Count, conflicts), Paper);
        r.y += 41; r.height -= 41;
        float details = r.width >= 560 ? Math.Min(275f, r.width * .34f) : 0;
        float stacked = details == 0 ? Math.Min(215f, r.height * .43f) : 0;
        var list = new Rect(r.x, r.y, r.width - (details > 0 ? details + 8 : 0), r.height - (stacked > 0 ? stacked + 8 : 0));
        var view = new Rect(0, 0, list.width - 16, Math.Max(list.height, plan.Matches.Sum(MatchHeight)));
        Widgets.BeginScrollView(list, ref scroll, view);
        float y = 0;
        foreach (var item in plan.Matches)
        {
            float height = MatchHeight(item);
            DrawMatch(new Rect(0, y, view.width, height - 5), item);
            y += height;
        }
        if (plan.Matches.Count == 0) Label(new Rect(0, 10, view.width, 36), T("EmptyQueue"), Dim, GameFont.Small, TextAnchor.MiddleCenter);
        Widgets.EndScrollView();
        if (details > 0) DrawDetails(new Rect(list.xMax + 8, r.y, details, r.height));
        else DrawDetails(new Rect(r.x, list.yMax + 8, r.width, stacked));
    }

    private static float MatchHeight(QueueMatch item) => 91 + item.Inputs.Count * 23;

    private void DrawMatch(Rect r, QueueMatch item)
    {
        Box(r, item == match ? Selected : Panel);
        var first = item.Inputs[0];
        var head = new Rect(r.x + 5, r.y + 3, r.width - 10, 43);
        Product(new Rect(head.x, head.y, head.width * .68f, 44), first.Template, Mode(first.Template));
        string status = item.Inputs.Count == 1 ? T("Unique") : item.Equivalent ? T("Equivalent") : T("Conflict");
        Label(new Rect(head.x + head.width * .69f, head.y + 2, head.width * .30f, 37), status, item.Equivalent ? Accent : Amber, GameFont.Tiny, TextAnchor.MiddleRight);
        if (Widgets.ButtonInvisible(head)) { match = item; detailScroll = Vector2.zero; }
        float y = r.y + 49;
        foreach (var input in item.Inputs)
        {
            Label(new Rect(r.x + 8, y, r.width * .57f, 21), input.Source.Name, Dim, GameFont.Tiny);
            Label(new Rect(r.x + r.width * .58f, y, r.width * .40f, 21), Quantity(input.Template, input.Count) +
                (input.Running.Count > 0 ? " · " + T("RunningCount", input.Running.Count) : ""), Paper, GameFont.Tiny, TextAnchor.MiddleRight);
            y += 23;
        }
        Fill(new Rect(r.x + 3, y, r.width - 6, 1), Border);
        var outputs = plan.Results.Where(o => o.Inputs.Any(item.Inputs.Contains)).ToList();
        string summary = outputs.Count == 0 ? T("Excluded") : outputs.Count == 1 ? Quantity(outputs[0].Template, outputs[0].Count) + " · " + T("JobsCount", 1) : T("JobsCount", outputs.Count);
        float decisionWidth = r.width * .54f;
        if (Button(new Rect(r.x + 5, y + 3, decisionWidth, 31), DecisionLabel(item) + " ▾")) DecisionMenu(item);
        if (item.Decision == QueueDecision.Custom)
        {
            int number = Numeric(new Rect(r.x + decisionWidth + 11, y + 3, 66, 31), item, item.CustomCount, int.MaxValue);
            if (number != item.CustomCount) { item.CustomCount = number; Rebuild(); }
        }
        float resultX = decisionWidth + (item.Decision == QueueDecision.Custom ? 82 : 10);
        Label(new Rect(r.x + resultX, y + 3, Math.Max(0, r.width - resultX - 6), 31), summary, outputs.Count == 0 ? Amber : Accent, GameFont.Tiny, TextAnchor.MiddleRight);
    }

    private static string DecisionLabel(QueueMatch item) => item.Decision switch
    {
        QueueDecision.Separate => T("KeepSeparate"),
        QueueDecision.Source => T("UseSource", item.Inputs[item.SourceIndex].Source.Name),
        QueueDecision.Maximum => T("Maximum"), QueueDecision.Custom => T("Custom"), QueueDecision.Exclude => T("Exclude"),
        _ => item.Inputs.Count == 1 ? T("Keep") : item.Inputs[0].Finite ? T("Sum") : item.Inputs[0].Target ? T("MaxStock") : T("Collapse")
    };

    private void DecisionMenu(QueueMatch item)
    {
        var options = new List<FloatMenuOption>();
        void Add(string label, QueueDecision decision, int source = 0) => options.Add(new FloatMenuOption(label, () =>
        { item.Decision = decision; item.SourceIndex = source; match = item; Rebuild(); }));
        if (item.Equivalent)
        {
            Add(item.Inputs.Count == 1 ? T("Keep") : item.Inputs[0].Finite ? T("Sum") : item.Inputs[0].Target ? T("MaxStock") : T("Collapse"), QueueDecision.Recommended);
            if (item.HasQuantity)
            {
                Add(T("Maximum"), QueueDecision.Maximum);
                Add(T("Custom"), QueueDecision.Custom);
            }
        }
        Add(T("KeepSeparate"), QueueDecision.Separate);
        for (int i = 0; i < item.Inputs.Count; i++) Add(T("UseSource", item.Inputs[i].Source.Name), QueueDecision.Source, i);
        Add(T("Exclude"), QueueDecision.Exclude);
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void DrawDetails(Rect r)
    {
        Box(r, Ink);
        Label(new Rect(r.x + 7, r.y + 4, r.width - 14, 28), T("CompareParameters"), Paper);
        if (match == null) return;
        foreach (var input in match.Inputs)
            if (!descriptions.ContainsKey(input)) descriptions.Add(input, Describe(input.Template));
        var fields = descriptions[match.Inputs[0]].Keys.Where(key => allFields || !match.Equivalent &&
            match.Inputs.Select(i => descriptions[i].GetValueOrDefault(key, "—")).Distinct().Count() > 1).ToList();
        if (fields.Count == 0) fields = descriptions[match.Inputs[0]].Keys.Take(4).ToList();
        if (Button(new Rect(r.x + 5, r.y + 34, r.width - 10, 28), allFields ? T("Differences") : T("AllFields"))) { allFields = !allFields; detailScroll = Vector2.zero; }
        var area = new Rect(r.x + 5, r.y + 68, r.width - 10, r.height - 72);
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, match.Inputs.Count * (39 + fields.Count * 42)));
        Widgets.BeginScrollView(area, ref detailScroll, view);
        float y = 0;
        foreach (var input in match.Inputs)
        {
            Label(new Rect(0, y, view.width, 22), input.Source.Name, Paper); y += 24;
            Label(new Rect(0, y, view.width, 17), Mode(input.Template) + " · " + Quantity(input.Template, input.Count), Accent, GameFont.Tiny); y += 20;
            foreach (string field in fields)
            {
                bool differs = match.Inputs.Select(i => descriptions[i].GetValueOrDefault(field, "—")).Distinct().Count() > 1;
                Label(new Rect(0, y, view.width, 17), field, Dim, GameFont.Tiny);
                Label(new Rect(0, y + 17, view.width, 23), descriptions[input].GetValueOrDefault(field, "—"), differs ? Amber : Paper, GameFont.Tiny);
                y += 42;
            }
        }
        Widgets.EndScrollView();
    }

    private void DrawReview(Rect r)
    {
        float w = (r.width - 12) / 3;
        Metric(new Rect(r.x, r.y, w, 56), plan.Machines.Count.ToString(), T("Devices"));
        Metric(new Rect(r.x + w + 6, r.y, w, 56), plan.Results.Count.ToString(), T("Jobs"));
        Metric(new Rect(r.x + 2 * (w + 6), r.y, w, 56), plan.ActiveCycles.ToString(), T("StartedCycles"));
        r.y += 63; r.height -= 63;
        Label(new Rect(r.x, r.y, r.width, 27), T("ActiveSummary", plan.IncludedCycles, Math.Max(0, plan.ActiveCycles - plan.IncludedCycles)), Accent, GameFont.Tiny);
        r.y += 30; r.height -= 30;
        float detailWidth = r.width >= 560 ? Math.Min(265, r.width * .34f) : 0;
        float stacked = detailWidth == 0 ? Math.Min(232f, r.height * .52f) : 0;
        var list = new Rect(r.x, r.y, r.width - (detailWidth > 0 ? detailWidth + 8 : 0), r.height - (stacked > 0 ? stacked + 8 : 0));
        var view = new Rect(0, 0, list.width - 16, Math.Max(list.height, plan.Results.Count * 56));
        Widgets.BeginScrollView(list, ref scroll, view);
        for (int i = 0; i < plan.Results.Count; i++)
        {
            var item = plan.Results[i];
            var row = new Rect(0, i * 56, view.width, 52);
            Box(row, item == result ? Selected : Panel);
            int available = plan.Machines.Count(m => BillConfiguration.RecipeAvailable(m, item.Template));
            Product(new Rect(5, row.y + 2, row.width * .48f, 46), item.Template, Mode(item.Template) + " · " + T("AvailableCount", available, plan.Machines.Count));
            int amount = item.Finite && !plan.Shared ? QueueInput.Sum(item.Counts.Values) : item.Count;
            Label(new Rect(row.width * .49f, row.y + 2, row.width * .24f, 25), Quantity(item.Template, amount), Accent);
            Label(new Rect(row.width * .49f, row.y + 25, row.width * .24f, 20), T("RunningCount", item.Running), amount < item.Running && item.Finite ? Amber : Dim, GameFont.Tiny);
            if (Widgets.ButtonInvisible(new Rect(0, row.y, row.width - 72, row.height))) { result = item; detailScroll = Vector2.zero; }
            if (Button(new Rect(row.xMax - 70, row.y + 7, 31, 36), "↑", enabled: i > 0))
                (plan.Results[i - 1], plan.Results[i]) = (plan.Results[i], plan.Results[i - 1]);
            if (Button(new Rect(row.xMax - 35, row.y + 7, 31, 36), "↓", enabled: i + 1 < plan.Results.Count))
                (plan.Results[i + 1], plan.Results[i]) = (plan.Results[i], plan.Results[i + 1]);
        }
        Widgets.EndScrollView();
        if (detailWidth > 0) DrawResultDetails(new Rect(list.xMax + 8, r.y, detailWidth, r.height));
        else DrawResultDetails(new Rect(r.x, list.yMax + 8, r.width, stacked));
    }

    private void DrawResultDetails(Rect r)
    {
        Box(r, Ink);
        Label(new Rect(r.x + 7, r.y + 4, r.width - 14, 26), T("ResultDetails"), Paper);
        if (result == null) return;
        var order = result;
        Product(new Rect(r.x + 8, r.y + 34, r.width - 16, 47), order.Template, Mode(order.Template));
        float y = r.y + 85;
        if (Button(new Rect(r.x + 6, y, r.width - 12, 32), T("Configure"), enabled: order.Template is Bill_Production && plan.Machines.Any(m => m.Spawned)))
        {
            // The preview bill belongs to a detached stack, never to a live production queue.
            var machine = plan.Machines.First(m => m.Spawned);
            var temporary = new BillStack(machine);
            temporary.Bills.Add(order.Template);
            order.Template.billStack = temporary;
            buffers.Remove(order);
            Find.WindowStack.Add(new Dialog_BillConfig((Bill_Production)order.Template, machine.Position));
        }
        y += 39;
        if (BillConfiguration.HasInvalidLinks(order.Template, plan.Manager.Map))
        {
            if (Button(new Rect(r.x + 6, y, r.width - 12, 32), T("ClearInvalidLinks"), danger: true))
                BillConfiguration.ClearInvalidLinks(order.Template, plan.Manager.Map);
            y += 39;
        }
        if (!order.Finite || plan.Shared)
        {
            if (order.Template is Bill_Production p && (order.Finite || p.repeatMode == BillRepeatModeDefOf.TargetCount))
            {
                Label(new Rect(r.x + 9, y, r.width - 90, 32), T("Quantity"), Dim);
                int value = Numeric(new Rect(r.xMax - 76, y, 68, 32), order, order.Count, int.MaxValue);
                if (order.Finite) p.repeatCount = value; else p.targetCount = value;
            }
            return;
        }
        Label(new Rect(r.x + 7, y, r.width - 14, 25), T("IndividualAllocation"), Dim, GameFont.Tiny); y += 28;
        var area = new Rect(r.x + 5, y, r.width - 10, r.yMax - y - 5);
        var view = new Rect(0, 0, area.width - 16, Math.Max(area.height, plan.Machines.Count * 43));
        Widgets.BeginScrollView(area, ref detailScroll, view);
        for (int i = 0; i < plan.Machines.Count; i++)
        {
            var machine = plan.Machines[i];
            Label(new Rect(2, i * 43, view.width - 73, 20), machine.LabelCap, Paper, GameFont.Tiny);
            Label(new Rect(2, i * 43 + 19, view.width - 73, 18), machine.Spawned ? $"({machine.Position.x}, {machine.Position.z})" + (order.Includes(machine) ? " · " + T("Working") : "") : T("Uninstalled"), Dim, GameFont.Tiny);
            order.Counts[machine] = Numeric(new Rect(view.width - 70, i * 43 + 3, 66, 30), (order, machine), order.Counts[machine], int.MaxValue);
        }
        Widgets.EndScrollView();
    }

    private int Numeric(Rect rect, object key, int value, int maximum)
    {
        string buffer = buffers.GetValueOrDefault(key, value.ToString());
        Widgets.TextFieldNumeric(rect, ref value, ref buffer, 0, maximum);
        buffers[key] = buffer;
        return Math.Clamp(value, 0, maximum);
    }

    private void DrawFooter(Rect rect)
    {
        Fill(new Rect(rect.x, rect.y - 2, rect.width, 1), Border);
        if (Button(new Rect(rect.x, rect.y + 3, 95, 33), step == Step.Allocate || step == Step.Reconcile && !plan.Allocations.Any() ? T("Cancel") : T("Back")))
        {
            if (step == Step.Review) Go(Step.Reconcile);
            else if (step == Step.Reconcile && plan.Allocations.Any()) Go(Step.Allocate);
            else Close();
        }
        if (step != Step.Review)
        {
            if (Button(new Rect(rect.xMax - 180, rect.y + 3, 180, 33), T("Continue"), true))
            { Rebuild(); Go(step == Step.Allocate ? Step.Reconcile : Step.Review); }
            return;
        }
        int excluded = plan.Sources.SelectMany(s => s.Orders).Count(i => !plan.Results.Any(r => r.Inputs.Contains(i)));
        Label(new Rect(rect.x + 102, rect.y + 3, rect.width - 290, 33), !plan.ValidName ? SettingsText.T("InvalidName") : !plan.LinksValid ? T("InvalidLinks") : excluded > 0 ? T("ExcludedCount", excluded) : T("PreserveCycles"),
            !plan.ValidName || !plan.LinksValid || excluded > 0 ? Amber : Dim, GameFont.Tiny);
        if (Button(new Rect(rect.xMax - 180, rect.y + 3, 180, 33), T("Apply"), true, plan.ValidName && plan.LinksValid))
        {
            if (excluded > 0) Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(T("ConfirmExcluded", excluded), Apply));
            else Apply();
        }
    }

    private void Apply()
    {
        try
        {
            if (!plan.Manager.Apply(plan, out var group))
            {
                Messages.Message(T("PlanChanged"), MessageTypeDefOf.RejectInput, false);
                Close();
                return;
            }
            applied(group);
            Close();
        }
        catch (Exception error)
        {
            Log.Error("Could not apply machine group plan: " + error);
            Messages.Message(T("ApplyFailed"), MessageTypeDefOf.RejectInput, false);
            Close();
        }
    }
}
