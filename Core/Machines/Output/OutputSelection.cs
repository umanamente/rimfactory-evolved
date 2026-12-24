using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Storage;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectRimFactory.Common.Output;

internal enum OutputKind { Blocked, WrongWay, Offline, Ground, Conveyor, Port, Storage }

internal readonly record struct OutputReceiver(OutputKind Kind, object Target = null, Building_StorageUnitIOBase Port = null)
{
    public bool Valid => Kind >= OutputKind.Ground;
    public bool IsReceiver => Kind > OutputKind.Ground;

    // Only structural availability is knowable before a machine has made its
    // product. The usual placement code still enforces filters and capacity.
    public static OutputReceiver Read(Map map, IntVec3 cell)
    {
        if (!cell.InBounds(map)) return new(OutputKind.Blocked);
        bool blocked = false;
        foreach (var thing in cell.GetThingList(map))
        {
            if (thing is Building_StorageUnitIOBase port)
            {
                if (port.IOMode != StorageIOMode.Input) return new(OutputKind.WrongWay, null, port);
                if (port.BoundStorageUnit is not { CanReceiveIO: true } store || store.Map != map ||
                    port.GetComp<CompPowerTrader>()?.PowerOn == false)
                    return new(OutputKind.Offline, null, port);
                return new(OutputKind.Port, store, port);
            }

            if (thing is Building_BeltConveyor belt && !belt.IsUnderground)
                return new(OutputKind.Conveyor, belt);
            if (thing.def.passability == Traversability.Impassable) blocked = true;
        }
        if (cell.GetSlotGroup(map) is { } storage) return new(OutputKind.Storage, storage.parent);
        return new(blocked || !cell.Walkable(map)
            ? OutputKind.Blocked : OutputKind.Ground);
    }

    public string Name => Target is IRenameable renamed ? renamed.RenamableLabel :
        Target is Thing building ? building.LabelCap.ToString() :
        Target is Zone zone ? zone.label : string.Empty;
}

internal sealed class OutputSite
{
    public readonly CompOutputAdjustable Machine;
    public readonly int Index;
    public readonly IntVec3 Cell;
    public readonly OutputReceiver Receiver;
    public readonly OutputEdge World;
    public readonly OutputEdge Relative;
    public readonly bool Current;
    public readonly int Rank;

    public OutputSite(CompOutputAdjustable machine, int index)
    {
        Machine = machine;
        Index = index;
        Cell = machine.OutputCells[index];
        Receiver = OutputReceiver.Read(machine.parent.Map, Cell);
        Current = machine.CurrentCell == Cell;
        Rank = OutputEdge.Rank(Receiver.Valid, Receiver.IsReceiver, Current);
        World = EdgeOf(machine, Cell);
        Relative = EdgeOf(machine, Cell, Turns(machine));
    }

    public static int Turns(CompOutputAdjustable machine) =>
        machine.parent.def.rotatable ? machine.parent.Rotation.AsInt : 0;

    public static OutputEdge EdgeOf(CompOutputAdjustable machine, IntVec3 cell, int turns = 0)
    {
        var r = machine.parent.OccupiedRect();
        return OutputEdge.At(cell.x - r.minX, r.maxZ - cell.z, r.Width, r.Height, turns);
    }

    public OutputEdge Edge(bool local) => local ? Relative : World;
    public Vector2 Point => Cell.ToVector3Shifted().MapToUIPosition();
    public OutputKind Kind => Receiver.Kind;
    public bool Valid => Receiver.Valid;
    public string PortName => Receiver.Port?.RenamableLabel;
    public string Description => Kind switch
    {
        OutputKind.Port => PortName + " → " + Receiver.Name,
        OutputKind.Storage when !Receiver.Name.NullOrEmpty() => Receiver.Name,
        _ => OutputText.Get(Kind.ToString())
    };
}

internal sealed class OutputPlan
{
    public readonly List<OutputSite> Sites = [];
    public readonly List<(OutputSite First, OutputSite Second)> Choices = [];
    public bool Blocked { get; set; }
    public bool NeedsChoice => !Blocked && Choices.Count != 0;
    public bool AllCurrent => !Blocked && Choices.Count == 0 && Sites.TrueForAll(s => s.Current);

    public static OutputPlan From(IEnumerable<OutputSite> sites)
    {
        var result = new OutputPlan();
        result.Sites.AddRange(sites);
        return result;
    }
}

internal sealed record OutputAction(string Label, string IconDef, OutputPlan Plan, string Subtitle = null);

internal static class OutputText
{
    public static string Get(string key) => ("RFE_Output_" + key).Translate();
    public static string Format(string key, NamedArgument arg) => ("RFE_Output_" + key).Translate(arg);
    public static string Count(int count, int total) => "RFE_Output_Count".Translate(count, total);

    public static string Summary(IEnumerable<OutputSite> sites, bool names)
    {
        return string.Join("   ·   ", sites.GroupBy(s => (s.Kind, Store: names && s.Kind == OutputKind.Port ? s.Receiver.Target : null))
            .Select(g => (g.Key.Store == null ? Get(g.Key.Kind.ToString()) : Format("Quoted", g.First().Receiver.Name))
                         + " ×" + g.Count()));
    }
}

// A finite snapshot of the selected machines' output rings. No map-wide
// searches or ticking components. Revalidate the complete plan before writing.
internal sealed class OutputSelection
{
    private readonly Map map = Find.CurrentMap;
    public readonly List<CompOutputAdjustable> Machines;
    public readonly Dictionary<CompOutputAdjustable, OutputSite[]> Rings = [];
    public readonly Dictionary<IntVec3, List<OutputSite>> ByCell = [];
    public readonly List<OutputAction> Actions = [];
    private readonly Dictionary<(OutputEdge Edge, bool Local), OutputPlan> plans = [];

    public OutputSelection(List<CompOutputAdjustable> machines)
    {
        Machines = machines;
        foreach (var m in machines)
        {
            var ring = new OutputSite[m.OutputCells.Count];
            for (int i = 0; i < ring.Length; i++)
            {
                var site = ring[i] = new OutputSite(m, i);
                if (!ByCell.TryGetValue(site.Cell, out var targets)) ByCell[site.Cell] = targets = [];
                targets.Add(site);
            }
            Rings.Add(m, ring);
        }
        BuildActions();
    }

    public bool StillSelected => Find.CurrentMap == map && Machines.TrueForAll(m =>
        m.Visible && m.parent.Spawned && m.parent.Map == map && Find.Selector.IsSelected(m.parent));

    public bool Apply(OutputPlan plan)
    {
        if (plan == null || plan.Blocked || plan.NeedsChoice || plan.Sites.Count == 0 || !StillSelected)
            return false;
        var seen = new HashSet<CompOutputAdjustable>();
        foreach (var site in plan.Sites)
        {
            var m = site.Machine;
            if (!seen.Add(m) || !site.Valid || !Rings.ContainsKey(m) || site.Index >= m.OutputCells.Count ||
                m.OutputCells[site.Index] != site.Cell || site.Receiver != OutputReceiver.Read(map, site.Cell))
                return false;
        }
        foreach (var site in plan.Sites) site.Machine.SetOutput(site.Index);
        return true;
    }

    public OutputPlan At(OutputEdge edge, bool local)
    {
        if (plans.TryGetValue((edge, local), out var saved)) return saved;
        var result = new OutputPlan();
        foreach (var ring in Rings.Values)
        {
            OutputSite best = null, alternative = null;
            foreach (var site in ring)
            {
                var e = site.Edge(local);
                if (e.X != edge.X || e.Y != edge.Y) continue;
                int order = best == null ? -1 : edge.Compare(e, site.Rank, best.Edge(local), best.Rank);
                if (order < 0)
                {
                    best = site;
                    alternative = null;
                }
                else if (order == 0)
                {
                    if (e.Offset < best.Edge(local).Offset) (best, alternative) = (site, best);
                    else alternative = site;
                }
            }

            if (best == null || !best.Valid) result.Blocked = true;
            if (best == null) continue;
            if (alternative != null && best.Receiver.IsReceiver &&
                (best.Kind != alternative.Kind || best.Kind != OutputKind.Conveyor &&
                 best.Receiver.Target != alternative.Receiver.Target))
            {
                // The belt is always the first button, even in mirrored layouts.
                if (best.Kind > alternative.Kind) (best, alternative) = (alternative, best);
                result.Choices.Add((best, alternative));
            }
            else result.Sites.Add(best);
        }
        plans[(edge, local)] = result;
        return result;
    }

    public static OutputAction ActionFor(List<OutputSite> options, OutputPlan plan)
    {
        var first = options[0];
        if (first.Kind == OutputKind.Conveyor)
            return new(OutputText.Get("Conveyor"), "PRF_Conveyor_Simple_I", plan);
        bool mixed = options.Any(s => s.Receiver.Target != first.Receiver.Target);
        if (first.Kind == OutputKind.Port && mixed)
            return new(OutputText.Get("Own"), "PRF_IOPort_I", plan,
                string.Join(" · ", options.Select(s => s.Receiver.Name).Distinct()));
        if (first.Kind == OutputKind.Port)
            return new(OutputText.Format("Via", first.Receiver.Name), "PRF_DigitalStorageUnit_I", plan);
        if (mixed)
            return new(OutputText.Get("Storage"), "PRF_SteelCrate_I", plan,
                string.Join(" · ", options.Select(s => s.Receiver.Name).Distinct()));
        return new(first.Receiver.Name.NullOrEmpty() ? OutputText.Get("Storage") : first.Receiver.Name,
            "PRF_SteelCrate_I", plan);
    }

    public static OutputSite[] Ports(OutputSite[] ring) => ring.Where(s => s.Kind == OutputKind.Port).ToArray();

    private void BuildActions()
    {
        var receivers = Rings.Values.SelectMany(r => r).Where(s => s.Receiver.IsReceiver).ToList();
        var allPorts = Rings.Values.Select(Ports).ToList();
        if (allPorts.All(p => p.Length == 1) && allPorts.Select(p => p[0].Receiver.Target).Distinct().Count() > 1)
        {
            var ports = allPorts.Select(p => p[0]).ToList();
            Actions.Add(ActionFor(ports, OutputPlan.From(ports)));
        }

        foreach (var group in receivers.GroupBy(s => (s.Kind, Key: s.Kind == OutputKind.Conveyor ? null : s.Receiver.Target)))
        {
            var targets = new List<OutputSite>();
            foreach (var machine in group.GroupBy(s => s.Machine))
            {
                // Multiple ports to the same warehouse are interchangeable.
                var r = machine.Key.parent.OccupiedRect();
                targets.Add(machine.OrderByDescending(s => s.Current)
                    .ThenBy(s => Math.Abs(2 * s.Cell.x - r.minX - r.maxX) + Math.Abs(2 * s.Cell.z - r.minZ - r.maxZ))
                    .ThenBy(s => s.Cell.x).ThenByDescending(s => s.Cell.z).First());
            }
            Actions.Add(ActionFor(targets, OutputPlan.From(targets)));
        }
        Actions.Sort((a, b) =>
        {
            int byCount = b.Plan.Sites.Count.CompareTo(a.Plan.Sites.Count);
            if (byCount != 0) return byCount;
            int byKind = a.Plan.Sites[0].Kind.CompareTo(b.Plan.Sites[0].Kind);
            return byKind != 0 ? byKind : string.CompareOrdinal(a.Label, b.Label);
        });
    }
}
