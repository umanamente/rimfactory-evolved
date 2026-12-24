using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RimFactory.MachineTests;

internal sealed record Migration(string Colony, string Stage, string Input, Dictionary<string, string> Runtime,
    bool GoldStockpile = false)
{
    public static readonly string[] Cases = ["D-MIG-01", "D-MIG-02", "D-MIG-03", "D-MIG-04", "combined"];
    public const string Revived = "spdskatr.projectrimfactory";
    public const string Evolved = "umanamente.rimfactoryevolved";
    public const string Probe = "umanamente.rfe.migrationtests";
    public const string Pin = "B64B045957EFCCD3DD34BB48CCE40F7302E79370E57DE9CDA1D9B95206661E79";
    public static void VerifyPin(Dictionary<string, string> files)
    {
        var list = string.Concat(files.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{p.Key} {p.Value}\n"));
        if (files.Count != 776 || files.GetValueOrDefault("Assemblies/ProjectRimFactory.dll") != Pin ||
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(list))) !=
                "F9F8831B994FE1BAE12B123789502DA297A4225D87E5AAE7CC897F0EFCA7E88B")
            throw new InvalidDataException("Expected the pinned Revived 3.0.0 runtime (ede0db65, 776 files).");
    }

    public const string Stone = "D-MIG-03-stone";
    public bool Has(int n) => Colony == "combined" || Colony == Cases[n - 1] || n == 3 && Colony == Stone;
    public bool Old => Stage is "original" or "control" or "rollback" or "plain-old";
    public bool Plain => Stage is "plain-old" or "plain-new";
    public bool Saves => Stage is "original" or "migration" or "restart1";
    public string[] Mods => ["brrainz.harmony", "ludeon.rimworld", Old ? Revived : Evolved, .. Plain ? Array.Empty<string>() : new[] { Probe }];
    public static string Save(string profile) => Path.Combine(profile, "Saves", "checkpoint.rws");

    public void Verify(RunRequest request, LoadedBuild build, int pid, Dictionary<string, string> actual)
    {
        if (build.Pid != pid || build.RunId != request.RunId || build.Version != request.Version ||
            !build.Mods.SequenceEqual(Mods, StringComparer.OrdinalIgnoreCase) ||
            !StringComparer.OrdinalIgnoreCase.Equals(build.Profile, request.Profile) ||
            !StringComparer.OrdinalIgnoreCase.Equals(build.AssemblyPath, request.AssemblyPath) ||
            build.DllSha256 != request.DllSha256 || build.ProbeSha256 != request.ProbeSha256 ||
            Old && build.DllSha256 != Pin || actual.Count != Runtime.Count ||
            Runtime.Any(p => actual.GetValueOrDefault(p.Key) != p.Value))
            throw new InvalidDataException($"Wrong provider, game, probe or profile: {build.AssemblyPath}, {string.Join(", ", build.Mods)}");
    }
}

internal sealed record Snapshot(string Name, int Tick, Dictionary<string, string> State)
{
    public IEnumerable<string> Compare(Snapshot other, bool transition)
    {
        if (Tick != other.Tick) yield return $"tick {Tick} -> {other.Tick}";
        foreach (var key in State.Keys.Union(other.State.Keys).Order(StringComparer.Ordinal))
        {
            var a = State.GetValueOrDefault(key);
            var b = other.State.GetValueOrDefault(key);
            if (transition && key.StartsWith("port.flags.") && a == "absent" && b == "False/True") continue;
            if (a != b) yield return $"{key}: {a ?? "<missing>"} -> {b ?? "<missing>"}";
        }
    }
}

internal sealed class MigrationResult
{
    public LoadedBuild Build { get; set; }
    public Dictionary<string, string> Runtime { get; set; }
    public string ProfileSettings { get; set; }
    public string Input { get; set; }
    public string Output { get; set; }
    public string Error { get; set; }
    public List<Snapshot> Samples { get; init; } = [];
    public List<string> Events { get; init; } = [];
    public List<string> Failures { get; init; } = [];
}
