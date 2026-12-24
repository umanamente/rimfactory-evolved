using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RimFactory.MachineTests;

internal sealed record Logistics(string Name, params string[] Required)
{
    internal static Logistics Scenario(int id) => Cases.GetValueOrDefault(id) ?? Recovery.Cases.GetValueOrDefault(id);
    public string File => Name.Split(' ')[0] + ".txt";
    public const int Capacity = 10001, Merge = 10002, Duplex = 10003, Interrupted = 10004,
        Protection = 10005, Cooking = 10006, Split = 10007, Reroute = 10008;

    public static readonly Dictionary<int, Logistics> Cases = new()
    {
        [Capacity] = new("S01a Last DSU slot", "overlap", "full", "withdraw", "retry"),
        [Merge] = new("S01b Stack merges", "ordinary", "physical", "forbidden", "off", "partial", "whole"),
        [Duplex] = new("S02a Four haulers and two arms", "routes", "parallel", "delivered"),
        [Interrupted] = new("S02b Interrupted transfers", "redirect", "reject", "same-tick", "return"),
        [Split] = new("S02c Shared stack", "ordinary", "physical", "pickup", "remainder"),
        [Reroute] = new("S02d Autonomous rerouting", "two-jobs", "rerouted", "arrived", "restored"),
        [Protection] = new("S03 Protected output", "frame", "held", "other", "released", "nearby"),
        [Cooking] = new("S04 Autonomous meal order", "shortage", "selected", "delivered", "stable")
    };

    internal void Verify(MachineCase test, string profile)
    {
        if (test.Checks.Count == 0 || !test.Milestones.SequenceEqual(Required) ||
            test.AuditedTicks <= 0 || test.AuditStartTick < 0 || test.AuditedTicks != test.Ticks - test.AuditStartTick ||
            System.IO.File.ReadLines(Path.Combine(profile, File)).LastOrDefault() != $"END {test.AuditedTicks}")
            throw new InvalidDataException($"Incomplete logistics evidence for {Name}.");
    }
}

internal sealed record RecoverySave(int Continuation, int Tick, int Offset, string Signature, string Sha256)
{
    internal string Name => Recovery.Cases[Continuation].Name.Split(' ')[0];
    internal string PathIn(string profile) => Path.Combine(profile, "Saves", Name + ".rws");
}

internal static class Recovery
{
    internal const int Repair = 11001, Ordered = 11002, Contended = 11003, RepairLoad = 11004;
    internal const int Field = 12001, Cargo = 12002, Edge = 12003, FlightLoad = 12004;
    internal static readonly Dictionary<int, Logistics> Cases = new()
    {
        [Repair] = new("R01a Autonomous repair", "break", "shortage", "job", "save", "repair", "resume", "hat"),
        [Ordered] = new("R01b Ordered repair", "break", "job", "repair", "resume", "hat"),
        [Contended] = new("R01c Contended bench", "break", "hold", "claim", "resume", "hat"),
        [RepairLoad] = new("R01d Reload during repair", "load", "repair", "resume", "hat"),
        [Field] = new("D01a Late field orders", "field", "pause", "save", "first", "retry", "second"),
        [Cargo] = new("D01b Cargo and sowing", "field", "cargo1", "cargo2", "sow"),
        [Edge] = new("D01c Rest and area change", "rest", "outside", "edge"),
        [FlightLoad] = new("D01d Reload during flight", "load", "first", "retry", "second")
    };
    internal static int[] Initial(string group) => group switch
    {
        "R01" => [Repair, Ordered, Contended],
        "D01" => [Field, Cargo, Edge],
        "all" => [.. Initial("R01"), .. Initial("D01")],
        _ => throw new ArgumentException("Expected R01 or D01.")
    };

    internal static void VerifySave(MachineCase test, string profile)
    {
        int next = test.Issue switch { Repair => RepairLoad, Field => FlightLoad, _ => 0 };
        if (next == 0 && test.Checkpoint == null) return;
        if (next == 0 || test.Checkpoint is not { } save || save.Continuation != next ||
            save.Tick < save.Offset || save.Offset <= 0 || save.Offset >= test.Ticks || string.IsNullOrEmpty(save.Signature) ||
            RunRequest.Hash(save.PathIn(profile)) != save.Sha256)
            throw new InvalidDataException("Missing or inconsistent recovery checkpoint.");
    }
}

// Physical locations only. A reservation, a delivery request and a DSU index are references.
internal sealed class ResourceBalance
{
    private readonly Dictionary<string, int> expected = new();
    private readonly Dictionary<string, int> actual = new();
    private readonly HashSet<int> ids = [];

    internal void Change(string def, int amount)
    {
        int value = checked(expected.GetValueOrDefault(def) + amount);
        if (value < 0) throw new InvalidDataException($"Invalid consumption of {def}.");
        expected[def] = value;
    }

    internal bool Tracks(string def) => expected.ContainsKey(def);
    internal IEnumerable<string> Resources => expected.Keys;

    internal void Begin()
    {
        ids.Clear();
        actual.Clear();
    }

    internal void Count(int id, string def, int count, string owner)
    {
        if (!ids.Add(id)) throw new InvalidDataException($"Duplicate {def} ID {id} at {owner}.");
        if (count <= 0) throw new InvalidDataException($"Invalid {def} x{count} at {owner}.");
        actual[def] = checked(actual.GetValueOrDefault(def) + count);
    }

    internal void Verify()
    {
        foreach (var def in expected.Keys.Union(actual.Keys))
        {
            int want = expected.GetValueOrDefault(def), have = actual.GetValueOrDefault(def);
            if (have != want)
                throw new InvalidDataException($"{def}: expected {want}, found {have} ({have - want:+0;-0;0}).");
        }
    }
}
