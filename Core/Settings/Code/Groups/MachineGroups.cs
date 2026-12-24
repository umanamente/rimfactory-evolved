using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.MachineSettings;

internal sealed class GroupOrder : IExposable
{
    internal int Id;
    internal Bill Template;
    internal List<Building_ProgrammableAssembler> Running = [];
    public GroupOrder() { }
    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "id");
        Scribe_Deep.Look(ref Template, "template");
        Scribe_Collections.Look(ref Running, "running", LookMode.Reference);
        Running ??= [];
    }
}

internal sealed class GroupBill : IExposable
{
    internal int OrderId;
    internal Bill Local;
    internal int LastCount;
    public GroupBill() { }
    public void ExposeData()
    {
        Scribe_Values.Look(ref OrderId, "orderId");
        Scribe_References.Look(ref Local, "bill");
        Scribe_Values.Look(ref LastCount, "lastCount");
    }
}

internal sealed class GroupMember : IExposable
{
    internal Building_ProgrammableAssembler Machine;
    internal List<GroupBill> Bills = [];
    public GroupMember() { }
    public void ExposeData()
    {
        Scribe_References.Look(ref Machine, "machine");
        Scribe_Collections.Look(ref Bills, "bills", LookMode.Deep);
        Bills ??= [];
    }
}

internal sealed class MachineGroup : IExposable
{
    internal string Id, Name;
    internal ThingDef Type;
    internal bool SharedRepeats = true;
    internal bool Paused;
    internal int NextOrderId = 1;
    internal List<GroupOrder> Orders = [];
    internal List<GroupMember> Members = [];
    public MachineGroup() { }
    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "id");
        Scribe_Values.Look(ref Name, "name");
        Scribe_Defs.Look(ref Type, "type");
        Scribe_Values.Look(ref SharedRepeats, "sharedRepeats", true);
        Scribe_Values.Look(ref Paused, "paused");
        Scribe_Values.Look(ref NextOrderId, "nextOrderId", 1);
        Scribe_Collections.Look(ref Orders, "orders", LookMode.Deep);
        Scribe_Collections.Look(ref Members, "members", LookMode.Deep);
        Orders ??= [];
        Members ??= [];
    }
}

public sealed partial class MachineGroups : MapComponent
{
    private List<MachineGroup> groups = [];
    private readonly Dictionary<Building_ProgrammableAssembler, MachineGroup> membership = [];
    private bool initialized;
    internal bool Updating { get; private set; }
    public MachineGroups(Map map) : base(map) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref groups, "rfeMachineGroups", LookMode.Deep);
        groups ??= [];
    }

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        membership.Clear();
        foreach (var group in groups)
        {
            group.Orders.RemoveAll(o => o?.Template?.recipe == null);
            group.Members.RemoveAll(m => m?.Machine == null || m.Machine.Destroyed || m.Machine.def != group.Type ||
                m.Machine.Spawned && m.Machine.Map != map);
            foreach (var member in group.Members) membership[member.Machine] = group;
            UpdateMembers(group, []);
        }
        initialized = true;
    }

    internal static MachineGroups For(Building_ProgrammableAssembler machine) => machine.Map?.GetComponent<MachineGroups>();
    internal MachineGroup Of(Building_ProgrammableAssembler machine) => membership.TryGetValue(machine, out var group)
        ? group : initialized ? null : groups.FirstOrDefault(g => g.Members.Any(m => m.Machine == machine));
    internal IEnumerable<MachineGroup> OfType(ThingDef type) => groups.Where(g => g.Type == type);
    internal bool ValidName(ThingDef type, string name, MachineGroup except = null) => !string.IsNullOrWhiteSpace(name) &&
        name.Trim().Length <= 30 && !OfType(type).Any(g => g != except && string.Equals(g.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
    internal HashSet<MachineGroup> AdjacentGroups(Building_ProgrammableAssembler machine)
    {
        var adjacent = new HashSet<MachineGroup>();
        if (!machine.Spawned || machine.Map != map || Of(machine) != null) return adjacent;
        foreach (var cell in machine.OccupiedRect().ExpandedBy(1).EdgeCellsNoCorners)
        {
            if (!cell.InBounds(map)) continue;
            foreach (var thing in cell.GetThingList(map))
                if (thing is Building_ProgrammableAssembler neighbor && neighbor.def == machine.def &&
                    neighbor.Faction == Faction.OfPlayer && Of(neighbor) is { } group)
                    adjacent.Add(group);
        }
        return adjacent;
    }

    internal void OnSpawn(Building_ProgrammableAssembler machine, bool loading)
    {
        if (loading || machine.Faction != Faction.OfPlayer) return;
        foreach (var other in Find.Maps)
            if (other != map)
            {
                var previous = other.GetComponent<MachineGroups>();
                previous.Leave(machine);
                previous.RemoveReservations(machine);
            }
        if (Of(machine) is { } existing) UpdateMembers(existing, []);
    }

    internal void Join(MachineGroup group, IEnumerable<Building_ProgrammableAssembler> machines)
    {
        if (!groups.Contains(group)) return;
        foreach (var machine in machines.ToList())
        {
            if (machine.Map != map || machine.def != group.Type || machine.Faction != Faction.OfPlayer || Of(machine) == group) continue;
            Leave(machine, false);
            machine.PreserveWorkBill();
            var member = new GroupMember { Machine = machine };
            membership[machine] = group;
            group.Members.Add(member);
        }
        UpdateMembers(group, []);
    }

    internal static void OnDestroy(Building_ProgrammableAssembler machine)
    {
        if (Current.Game == null) return;
        foreach (var current in Find.Maps)
        {
            var manager = current.GetComponent<MachineGroups>();
            manager.Leave(machine, false);
            manager.RemoveReservations(machine);
        }
    }

    private void RemoveReservations(Building_ProgrammableAssembler machine)
    {
        foreach (var group in groups)
            foreach (var order in group.Orders) order.Running.Remove(machine);
    }

    internal void Leave(Building_ProgrammableAssembler machine, bool pauseFinite = true)
    {
        if (!membership.Remove(machine, out var group)) return;
        group.Members.RemoveAll(m => m.Machine == machine);
        if (pauseFinite && group.SharedRepeats)
            foreach (var bill in machine.BillStack.Bills.OfType<Bill_Production>())
                if (bill.repeatMode == BillRepeatModeDefOf.RepeatCount) bill.suspended = true;
    }

    internal void Dissolve(MachineGroup group)
    {
        foreach (var member in group.Members.ToList()) Leave(member.Machine);
        groups.Remove(group);
    }

    internal void SyncFrom(Building_ProgrammableAssembler machine)
    {
        if (Updating || Of(machine) is not { } group) return;
        var member = group.Members.First(m => m.Machine == machine);
        var ordered = new List<GroupOrder>();
        var resetCounts = new HashSet<int>();
        bool changed = false;
        foreach (var local in machine.BillStack.Bills)
        {
            var binding = member.Bills.Find(b => b.Local == local);
            var order = binding == null ? null : group.Orders.Find(o => o.Id == binding.OrderId);
            if (order == null)
            {
                order = new GroupOrder { Id = group.NextOrderId++, Template = BillConfiguration.Snapshot(local) };
                binding = new GroupBill { OrderId = order.Id, Local = local };
                member.Bills.Add(binding);
                resetCounts.Add(order.Id);
                changed = true;
            }
            else
            {
                bool countEdited = local is Bill_Production p && p.repeatCount != binding.LastCount;
                if (countEdited || !BillConfiguration.Same(local, order.Template, false))
                {
                    BillConfiguration.Apply(local, order.Template, countEdited);
                    if (countEdited) resetCounts.Add(order.Id);
                    changed = true;
                }
            }
            ordered.Add(order);
        }
        if (!changed && ordered.SequenceEqual(group.Orders)) return;
        group.Orders = ordered;
        UpdateMembers(group, resetCounts);
    }

    private static int Count(Bill bill) => bill is Bill_Production p ? p.repeatCount : 0;

    private void UpdateMembers(MachineGroup group, HashSet<int> resetCounts)
    {
        Updating = true;
        try
        {
            foreach (var member in group.Members)
            {
                var machine = member.Machine;
                if (machine == null || !machine.Spawned || machine.Map != map) continue;
                var stack = machine.BillStack;
                var next = new List<GroupBill>();
                foreach (var order in group.Orders)
                {
                    var binding = member.Bills.Find(b => b.OrderId == order.Id && b.Local != null && stack.Bills.Contains(b.Local));
                    if (binding == null)
                    {
                        var local = BillConfiguration.ForMachine(order.Template, machine, map);
                        binding = new GroupBill { OrderId = order.Id, Local = local };
                    }
                    else
                    {
                        bool copyCount = group.SharedRepeats || resetCounts.Contains(order.Id);
                        if (!BillConfiguration.Same(order.Template, binding.Local, copyCount))
                        {
                            machine.PreserveWorkBill();
                            BillConfiguration.Apply(order.Template, binding.Local, copyCount);
                        }
                    }
                    binding.LastCount = Count(binding.Local);
                    next.Add(binding);
                }
                if (!stack.Bills.SequenceEqual(next.Select(b => b.Local)))
                {
                    machine.PreserveWorkBill();
                    foreach (var removed in stack.Bills.Where(b => !next.Any(binding => binding.Local == b))) removed.deleted = true;
                    stack.Bills.Clear();
                    stack.Bills.AddRange(next.Select(b => b.Local));
                }
                member.Bills = next;
            }
        }
        finally { Updating = false; }
    }

    private GroupOrder OrderOf(Building_ProgrammableAssembler machine, Bill bill, out MachineGroup group)
    {
        group = Of(machine);
        var binding = group?.Members.First(m => m.Machine == machine).Bills.Find(b => b.Local == bill);
        return binding == null ? null : group.Orders.Find(o => o.Id == binding.OrderId);
    }

    internal bool CanStart(Building_ProgrammableAssembler machine, Bill bill)
    {
        var order = OrderOf(machine, bill, out var group);
        if (order == null) return true;
        if (group.Paused) return false;
        if (!BillConfiguration.RecipeAvailable(machine, bill)) return false;
        if (bill is not Bill_Production p) return true;
        CleanRunning(group, order);
        if (group.SharedRepeats && p.repeatMode == BillRepeatModeDefOf.RepeatCount)
            return GroupQuota.CanReserveRepeat(p.repeatCount, order.Running.Count);
        if (p.repeatMode == BillRepeatModeDefOf.TargetCount && p.recipe.ProducedThingDef is { } product)
        {
            long expected = 0;
            var slots = p.GetIncludeSlotGroup();
            foreach (var other in group.Orders)
            {
                int yield = other.Template.recipe.products.Where(item => item.thingDef == product).Sum(item => item.count);
                if (yield == 0) continue;
                CleanRunning(group, other);
                expected += (long)yield * other.Running.Count(m => slots == null || slots.CellsList.Contains(m.OutputCell()));
            }
            if (slots != null)
                foreach (var member in group.Members.Where(m => m.Machine.Spawned && m.Machine.Map == map && slots.CellsList.Contains(m.Machine.OutputCell())))
                    expected += member.Machine.GetThingQueue().Where(t => t.GetInnerIfMinified().def == product).Sum(t => (long)t.GetInnerIfMinified().stackCount);
            if (expected > 0) return GroupQuota.CanReserveTarget(p.targetCount, p.recipe.WorkerCounter.CountProducts(p), expected);
        }
        return true;
    }

    private void CleanRunning(MachineGroup group, GroupOrder order) => order.Running.RemoveAll(machine =>
        machine == null || machine.Destroyed || machine.Spawned && machine.Map != map || machine.DisplayOrder is not { } report ||
        report.GroupId != group.Id || report.OrderId != order.Id);

    internal void Begin(Building_ProgrammableAssembler machine, Building_ProgrammableAssembler.BillReport report)
    {
        if (report.GroupId != null) return;
        var order = OrderOf(machine, report.OriginalBill, out var group);
        if (order == null) return;
        report.Preserve();
        report.GroupId = group.Id;
        report.OrderId = order.Id;
        if (!order.Running.Contains(machine)) order.Running.Add(machine);
    }

    internal void Complete(Building_ProgrammableAssembler machine, Building_ProgrammableAssembler.BillReport report, Pawn worker)
    {
        var group = groups.Find(g => g.Id == report.GroupId);
        var order = group?.Orders.Find(o => o.Id == report.OrderId);
        if (order == null)
        {
            report.Completed(worker);
            return;
        }
        order.Running.Remove(machine);
        if (group.SharedRepeats && report.Bill is Bill_Production execution && execution.repeatMode == BillRepeatModeDefOf.RepeatCount)
        {
            execution.recipe.Worker.Notify_IterationCompleted(worker, report.Selected);
            if (order.Template is Bill_Production template && template.repeatMode == BillRepeatModeDefOf.RepeatCount)
            {
                int before = template.repeatCount;
                template.repeatCount = GroupQuota.CompleteRepeat(before);
                if (before > 0 && template.repeatCount == 0)
                    Messages.Message("MessageBillComplete".Translate(template.LabelCap), machine, MessageTypeDefOf.TaskCompletion);
                foreach (var member in group.Members)
                {
                    var binding = member.Bills.Find(b => b.OrderId == order.Id);
                    if (binding?.Local is not Bill_Production p) continue;
                    p.repeatCount = template.repeatCount;
                    binding.LastCount = p.repeatCount;
                }
            }
        }
        else
        {
            report.Completed(worker);
            var binding = group.Members.Find(m => m.Machine == machine)?.Bills.Find(b => b.OrderId == order.Id);
            if (binding != null) binding.LastCount = Count(binding.Local);
        }
    }
}
