using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

internal enum QueueDecision { Recommended, Separate, Source, Maximum, Custom, Exclude }

internal sealed class QueueSource
{
    internal readonly MachineGroup Group;
    internal readonly List<Building_ProgrammableAssembler> Machines;
    internal readonly List<Building_ProgrammableAssembler> OriginalMembers;
    internal readonly List<QueueInput> Orders = [];
    private readonly List<Bill> originalOrders;
    private readonly Dictionary<Building_ProgrammableAssembler, Building_ProgrammableAssembler.BillReport> reports;
    private readonly bool shared, paused;
    internal string Name => Group?.Name ?? $"{Machines[0].LabelCap} ({Machines[0].Position.x}, {Machines[0].Position.z})";
    internal bool Partial => Machines.Count != OriginalMembers.Count;

    internal QueueSource(MachineGroup group, List<Building_ProgrammableAssembler> machines)
    {
        Group = group;
        Machines = machines;
        OriginalMembers = group?.Members.Select(m => m.Machine).ToList() ?? machines.ToList();
        originalOrders = group?.Orders.Select(o => o.Template).ToList() ?? machines[0].BillStack.Bills.ToList();
        reports = OriginalMembers.ToDictionary(m => m, m => m.DisplayOrder);
        shared = group?.SharedRepeats == true;
        paused = group?.Paused == true;
        for (int i = 0; i < originalOrders.Count; i++) Orders.Add(new QueueInput(this, originalOrders[i], group?.Orders[i]));
    }

    internal bool Current(MachineGroups manager)
    {
        if (OriginalMembers.Any(m => m.Destroyed || manager.Of(m) != Group || m.DisplayOrder != reports[m])) return false;
        if (Group != null)
        {
            if (!manager.Contains(Group) || Group.SharedRepeats != shared || Group.Paused != paused ||
                !Group.Members.Select(m => m.Machine).SequenceEqual(OriginalMembers) ||
                !Group.Orders.Select(o => o.Template).SequenceEqual(originalOrders)) return false;
        }
        else if (!Machines[0].BillStack.Bills.SequenceEqual(originalOrders)) return false;
        return Orders.All(o => o.Current());
    }
}

internal sealed class QueueInput
{
    internal readonly QueueSource Source;
    internal readonly GroupOrder Order;
    internal readonly Bill Original, Template;
    internal readonly List<Building_ProgrammableAssembler> Running, AllRunning;
    private readonly Dictionary<Building_ProgrammableAssembler, int> localCounts = [];
    internal int FutureMoved;

    internal bool Finite => Template is Bill_Production p && p.repeatMode == BillRepeatModeDefOf.RepeatCount;
    internal bool Target => Template is Bill_Production p && p.repeatMode == BillRepeatModeDefOf.TargetCount;
    internal bool Shared => Source.Group?.SharedRepeats == true;
    internal int WholeCount => Template is Bill_Production p ? Math.Max(0, p.repeatCount) : 0;
    internal int AvailableFuture => Math.Max(0, WholeCount - AllRunning.Count);
    internal bool NeedsAllocation => Finite && Shared && Source.Partial;
    internal int Count => Target ? ((Bill_Production)Template).targetCount : !Finite ? 0 : Shared
        ? NeedsAllocation ? Math.Min(WholeCount, Running.Count) + Math.Clamp(FutureMoved, 0, AvailableFuture)
            : Math.Max(0, WholeCount - (AllRunning.Count - Running.Count))
        : Sum(localCounts.Where(pair => Source.Machines.Contains(pair.Key)).Select(pair => pair.Value));

    internal QueueInput(QueueSource source, Bill bill, GroupOrder order)
    {
        Source = source;
        Order = order;
        Original = bill;
        Template = BillConfiguration.Snapshot(bill);
        foreach (var machine in source.OriginalMembers)
            localCounts[machine] = LocalBill(machine) is Bill_Production p ? Math.Max(0, p.repeatCount) : 0;
        AllRunning = ActiveMachines().ToList();
        Running = AllRunning.Where(source.Machines.Contains).ToList();
    }

    private Bill LocalBill(Building_ProgrammableAssembler machine) => Order == null ? Original :
        Source.Group.Members.Find(m => m.Machine == machine)?.Bills.Find(b => b.OrderId == Order.Id)?.Local;

    private IEnumerable<Building_ProgrammableAssembler> ActiveMachines() => Order == null
        ? Source.Machines.Where(m => m.DisplayOrder is { GroupId: null } report && report.OriginalBill == Original)
        : Order.Running.Where(m => m != null && !m.Destroyed && m.DisplayOrder is { } report &&
            report.GroupId == Source.Group.Id && report.OrderId == Order.Id).Distinct();

    internal bool Current() => BillConfiguration.Same(Original, Template, true) &&
        ActiveMachines().SequenceEqual(AllRunning) && (Shared || localCounts.All(pair =>
            (LocalBill(pair.Key) is Bill_Production p ? Math.Max(0, p.repeatCount) : 0) == pair.Value));

    internal Dictionary<Building_ProgrammableAssembler, int> IndividualCounts()
    {
        if (!Shared) return Source.Machines.ToDictionary(m => m, m => localCounts[m]);
        return Allocate(Source.Machines, Running, Count);
    }

    internal static int Sum(IEnumerable<int> counts) => (int)Math.Min(int.MaxValue, counts.Sum(n => (long)n));

    internal static Dictionary<Building_ProgrammableAssembler, int> Allocate(List<Building_ProgrammableAssembler> machines,
        IEnumerable<Building_ProgrammableAssembler> running, int count)
    {
        var result = machines.ToDictionary(m => m, _ => 0);
        foreach (var machine in running.Distinct())
            if (count > 0 && result.TryGetValue(machine, out int assigned)) { result[machine] = assigned + 1; count--; }
        if (machines.Count == 0) return result;
        int each = count / machines.Count, remainder = count % machines.Count;
        for (int i = 0; i < machines.Count; i++) result[machines[i]] += each + (i < remainder ? 1 : 0);
        return result;
    }
}

internal sealed class QueueMatch
{
    internal readonly List<QueueInput> Inputs = [];
    internal QueueDecision Decision;
    internal int SourceIndex, CustomCount;
    internal bool Equivalent => Inputs.All(i => BillConfiguration.Same(Inputs[0].Template, i.Template, false, false));
    internal bool HasQuantity => Inputs[0].Finite || Inputs[0].Target;
    internal void SetDefaults()
    {
        Decision = Equivalent ? QueueDecision.Recommended : QueueDecision.Separate;
        CustomCount = Inputs.Max(i => i.Count);
    }
}

internal sealed class QueueResult
{
    internal readonly Bill Template;
    internal readonly List<QueueInput> Inputs;
    internal readonly Dictionary<Building_ProgrammableAssembler, int> Counts;
    internal bool Finite => Template is Bill_Production p && p.repeatMode == BillRepeatModeDefOf.RepeatCount;
    internal int Running => Inputs.Where(i => BillConfiguration.Same(Template, i.Template, false, false)).SelectMany(i => i.Running).Distinct().Count();
    internal int Count => Template is Bill_Production p ? p.repeatMode == BillRepeatModeDefOf.TargetCount ? p.targetCount : p.repeatCount : 0;

    internal QueueResult(QueueInput basis, List<QueueInput> inputs, int count, List<Building_ProgrammableAssembler> machines)
    {
        Template = BillConfiguration.Snapshot(basis.Template);
        Inputs = inputs;
        Counts = machines.ToDictionary(m => m, _ => 0);
        if (Template is not Bill_Production p) return;
        if (basis.Target) p.targetCount = count;
        if (!basis.Finite) return;
        p.repeatCount = count;
        if (count == QueueInput.Sum(inputs.Select(i => i.Count)))
        {
            foreach (var input in inputs)
                foreach (var pair in input.IndividualCounts())
                    Counts[pair.Key] = QueueInput.Sum([Counts[pair.Key], pair.Value]);
        }
        if (QueueInput.Sum(Counts.Values) != count) Counts = QueueInput.Allocate(machines, inputs.SelectMany(i => i.Running), count);
    }

    internal bool Includes(Building_ProgrammableAssembler machine) => Inputs.Any(i => i.Running.Contains(machine) &&
        BillConfiguration.Same(Template, i.Template, false, false));
}

internal sealed class GroupChangePlan
{
    internal readonly MachineGroups Manager;
    internal readonly MachineGroup Destination;
    internal readonly ThingDef Type;
    internal readonly List<Building_ProgrammableAssembler> Machines;
    internal readonly List<QueueSource> Sources = [];
    internal readonly List<QueueMatch> Matches = [];
    internal readonly List<QueueResult> Results = [];
    internal readonly bool Independent;
    internal bool Shared;
    internal string Name;

    internal GroupChangePlan(MachineGroups manager, MachineGroup destination, ThingDef type,
        IEnumerable<Building_ProgrammableAssembler> machines, string name, bool shared, bool independent = false,
        IEnumerable<MachineGroup> wholeGroups = null)
    {
        Manager = manager;
        Destination = destination;
        Type = type;
        Independent = independent;
        Shared = shared && !independent;
        Name = name;
        var included = (wholeGroups ?? []).Concat(destination == null ? [] : [destination]).Distinct().ToList();
        Machines = included.SelectMany(g => g.Members.Select(m => m.Machine)).Concat(machines).Distinct().ToList();
        foreach (var group in Machines.GroupBy(manager.Of))
            if (group.Key != null) Sources.Add(new QueueSource(group.Key, group.ToList()));
            else foreach (var machine in group) Sources.Add(new QueueSource(null, [machine]));
        foreach (var empty in included.Where(g => g.Members.Count == 0)) Sources.Add(new QueueSource(empty, []));
        // Match exact configurations across sources first. Preserve duplicate rows from the same queue.
        foreach (var input in Sources.SelectMany(s => s.Orders))
        {
            var match = Matches.FirstOrDefault(m => !m.Inputs.Any(i => i.Source == input.Source) &&
                BillConfiguration.Same(m.Inputs[0].Template, input.Template, false, false));
            if (match == null) { match = new QueueMatch(); Matches.Add(match); }
            match.Inputs.Add(input);
        }
        for (int i = 0; i < Matches.Count; i++)
            for (int j = Matches.Count - 1; j > i; j--)
            {
                var a = Matches[i]; var b = Matches[j];
                if (a.Inputs[0].Template.recipe != b.Inputs[0].Template.recipe ||
                    a.Inputs.Any(x => b.Inputs.Any(y => x.Source == y.Source))) continue;
                a.Inputs.AddRange(b.Inputs); Matches.RemoveAt(j);
            }
        foreach (var match in Matches) match.SetDefaults();
    }

    internal IEnumerable<QueueInput> Allocations => Sources.SelectMany(s => s.Orders).Where(i => i.NeedsAllocation);
    internal bool ValidName => Independent || !string.IsNullOrWhiteSpace(Name) && Name.Trim().Length <= 30 &&
        !Manager.OfType(Type).Any(g => !Sources.Any(s => s.Group == g && !s.Partial) &&
            string.Equals(g.Name, Name.Trim(), StringComparison.OrdinalIgnoreCase));
    internal bool Current => (Machines.Count > 0 || !Independent && Sources.Any(s => s.Group != null)) && Machines.All(m => !m.Destroyed && m.def == Type &&
        (m.Spawned ? m.Map == Manager.Map && m.Faction == Faction.OfPlayer : Manager.Of(m) != null)) && Sources.All(s => s.Current(Manager));
    internal bool LinksValid => Results.All(r => !BillConfiguration.HasInvalidLinks(r.Template, Manager.Map));

    internal void BuildResults()
    {
        Results.Clear();
        foreach (var match in Matches)
        {
            if (match.Decision == QueueDecision.Exclude) continue;
            if (match.Decision == QueueDecision.Separate)
            {
                var remaining = match.Inputs.ToList();
                while (remaining.Count > 0)
                {
                    var first = remaining[0];
                    var equivalent = match.Equivalent ? [first] : remaining.Where(i => BillConfiguration.Same(first.Template, i.Template, false, false)).ToList();
                    int value = first.Target ? equivalent.Max(i => i.Count) : QueueInput.Sum(equivalent.Select(i => i.Count));
                    Results.Add(new QueueResult(first, equivalent, value, Machines));
                    remaining.RemoveAll(equivalent.Contains);
                }
                continue;
            }
            var basis = match.Inputs[Math.Clamp(match.SourceIndex, 0, match.Inputs.Count - 1)];
            var inputs = match.Inputs.Where(i => BillConfiguration.Same(i.Template, basis.Template, false, false)).ToList();
            int count = match.Decision switch
            {
                QueueDecision.Source => basis.Count,
                QueueDecision.Custom => Math.Max(0, match.CustomCount),
                QueueDecision.Maximum => inputs.Max(i => i.Count),
                _ => basis.Target ? inputs.Max(i => i.Count) : QueueInput.Sum(inputs.Select(i => i.Count))
            };
            Results.Add(new QueueResult(basis, inputs, count, Machines));
        }
    }

    internal int ActiveCycles => Machines.Count(m => m.DisplayOrder != null);
    internal int IncludedCycles => Results.Sum(r => r.Finite ? Shared ? Math.Min(r.Running, r.Count) :
        Machines.Count(m => r.Includes(m) && r.Counts[m] > 0) : r.Running);
}

public sealed partial class MachineGroups
{
    internal Map Map => map;
    internal bool Contains(MachineGroup group) => groups.Contains(group);
    internal IEnumerable<MachineGroup> All => groups;
    internal IEnumerable<Building_ProgrammableAssembler> Free(ThingDef type) => map.listerThings.ThingsOfDef(type)
        .OfType<Building_ProgrammableAssembler>().Where(m => m.Faction == Faction.OfPlayer && Of(m) == null);

    internal void AddOrder(MachineGroup group, RecipeDef recipe)
    {
        group.Orders.Add(new GroupOrder { Id = group.NextOrderId++, Template = BillConfiguration.Snapshot(recipe.MakeNewBill()) });
        UpdateMembers(group, []);
    }

    internal void MoveOrder(MachineGroup group, GroupOrder order, int offset)
    {
        int index = group.Orders.IndexOf(order), next = index + offset;
        if (index < 0 || next < 0 || next >= group.Orders.Count) return;
        (group.Orders[index], group.Orders[next]) = (group.Orders[next], group.Orders[index]);
        UpdateMembers(group, []);
    }

    internal void SuspendOrder(MachineGroup group, GroupOrder order)
    {
        order.Template.suspended = !order.Template.suspended;
        UpdateMembers(group, []);
    }

    internal void RemoveOrder(MachineGroup group, GroupOrder order)
    {
        foreach (var machine in order.Running.ToList())
            if (machine?.DisplayOrder is { } report && report.GroupId == group.Id && report.OrderId == order.Id) Detach(machine);
        group.Orders.Remove(order);
        UpdateMembers(group, []);
    }

    internal bool Apply(GroupChangePlan plan, out MachineGroup result)
    {
        result = null;
        if (plan.Manager != this || !plan.Current || !plan.ValidName || !plan.LinksValid) return false;
        // Prepare every replacement before changing membership or touching a live bill stack.
        var orders = new List<GroupOrder>();
        var prepared = new Dictionary<Building_ProgrammableAssembler, List<GroupBill>>();
        int nextId = plan.Destination?.NextOrderId ?? 1;
        foreach (var row in plan.Results) orders.Add(new GroupOrder { Id = nextId++, Template = BillConfiguration.Snapshot(row.Template) });
        foreach (var machine in plan.Machines)
        {
            var bills = new List<GroupBill>();
            for (int i = 0; i < orders.Count; i++)
            {
                var local = BillConfiguration.ForMachine(orders[i].Template, machine, map);
                if (!plan.Shared && plan.Results[i].Finite && local is Bill_Production p) p.repeatCount = plan.Results[i].Counts[machine];
                bills.Add(new GroupBill { OrderId = orders[i].Id, Local = local, LastCount = Count(local) });
            }
            prepared.Add(machine, bills);
        }
        var target = plan.Independent ? null : plan.Destination ?? new MachineGroup { Id = Guid.NewGuid().ToString("N"), Type = plan.Type };
        var moving = plan.Machines.ToHashSet();
        foreach (var machine in moving) machine.PreserveWorkBill();
        foreach (var machine in plan.Sources.Where(s => !s.Partial).SelectMany(s => s.Orders).SelectMany(i => i.AllRunning).Where(m => !moving.Contains(m)).Distinct())
            machine.PreserveWorkBill();
        foreach (var source in plan.Sources.Where(s => s.Group != null))
        {
            var group = source.Group;
            foreach (var input in source.Orders)
            {
                input.Order.Running.RemoveAll(moving.Contains);
                if (source.Partial && input.NeedsAllocation && input.Order.Template is Bill_Production p)
                    p.repeatCount = Math.Max(0, p.repeatCount - input.Count);
                if (source.Partial) continue;
                // A previously departed member may still have a legacy reservation against this group.
                foreach (var machine in input.AllRunning.Where(m => !moving.Contains(m))) Detach(machine);
            }
            group.Members.RemoveAll(m => moving.Contains(m.Machine));
            if (!source.Partial) groups.Remove(group);
            else if (group.SharedRepeats)
                foreach (var input in source.Orders.Where(i => i.NeedsAllocation))
                    foreach (var member in group.Members)
                        if (member.Bills.Find(b => b.OrderId == input.Order.Id) is { Local: Bill_Production local } binding &&
                            input.Order.Template is Bill_Production template)
                        { local.repeatCount = template.repeatCount; binding.LastCount = local.repeatCount; }
        }

        foreach (var machine in moving) membership.Remove(machine);
        if (target != null)
        {
            target.Name = plan.Name.Trim();
            target.SharedRepeats = plan.Shared;
            if (plan.Destination == null) target.Paused = plan.Sources.All(s => s.Group?.Paused == true);
            target.NextOrderId = nextId;
            target.Orders = orders;
            target.Members = plan.Machines.Select(m => new GroupMember { Machine = m, Bills = prepared[m] }).ToList();
            groups.Add(target);
            foreach (var machine in plan.Machines) membership[machine] = target;
        }

        foreach (var machine in plan.Machines)
        {
            var stack = machine.BillStack;
            foreach (var old in stack.Bills) old.deleted = true;
            stack.Bills.Clear();
            stack.Bills.AddRange(prepared[machine].Select(b => b.Local));
            if (machine.DisplayOrder is not { } report) continue;
            int index = plan.Results.FindIndex(r => r.Includes(machine));
            // Older saves can contain an independently selected machine that is still finishing
            // a reservation from a group it previously left. Keep charging that original order.
            if (index < 0 && groups.Any(g => g.Id == report.GroupId &&
                g.Orders.Any(o => o.Id == report.OrderId && o.Running.Contains(machine))))
            {
                report.OriginalBill = null;
                continue;
            }
            if (index < 0 || plan.Results[index].Finite && (plan.Shared
                    ? orders[index].Running.Count >= plan.Results[index].Count : plan.Results[index].Counts[machine] == 0))
            {
                Detach(machine);
                continue;
            }
            report.OriginalBill = prepared[machine][index].Local;
            report.GroupId = target?.Id;
            report.OrderId = target == null ? 0 : orders[index].Id;
            if (target != null) orders[index].Running.Add(machine);
        }
        result = target;
        return true;
    }

    private static void Detach(Building_ProgrammableAssembler machine)
    {
        if (machine.DisplayOrder is not { } report) return;
        report.Preserve();
        report.OriginalBill = null;
        report.GroupId = null;
        report.OrderId = 0;
    }
}
