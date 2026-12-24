using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace RimFactory.MachineTests;

// Shared by the game probe and the launcher. No dependency on the game runtime.
internal sealed record Observation(bool Passed, string Detail);

internal sealed class MachineCase(int issue)
{
    public int Issue { get; } = issue;
    public int Ticks { get; set; }
    public List<string> Milestones { get; init; } = [];
    public int AuditedTicks { get; set; }
    public int AuditStartTick { get; set; }
    public RecoverySave Checkpoint { get; set; }
    public List<Observation> Checks { get; init; } = [];
    public string Error { get; set; }
    public bool Passed => Error == null && Checks.Count > 0 && Checks.All(c => c.Passed);
}

internal sealed record RunRequest(string RunId, int[] Issues, string Version, string Profile,
    string AssemblyPath, string DllSha256, string ProbeSha256, RestartPlan Restart = null, PairPlan Pair = null,
    RecoverySave Resume = null, string[] Active = null)
{
    public static readonly string[] Mods =
        ["brrainz.harmony", "ludeon.rimworld", "umanamente.rimfactoryevolved", "umanamente.rfe.machinetests"];

    public static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    public static void Write(string path, object data)
    {
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(path + ".tmp", path);
    }

    public void Verify(LoadedBuild build)
    {
        if (build.RunId != RunId || !Path.GetFullPath(build.Profile).Equals(Profile, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unexpected run ID or save data folder.");
        if (build.Version != Version || !build.Mods.SequenceEqual(Active ?? Mods, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException($"Unexpected game version or active mods: {build.Version}, {string.Join(", ", build.Mods)}");
        if (!Path.GetFullPath(build.AssemblyPath).Equals(AssemblyPath, StringComparison.OrdinalIgnoreCase)
            || build.DllSha256 != DllSha256 || build.ProbeSha256 != ProbeSha256)
            throw new InvalidDataException($"Unexpected loaded assembly: {build.AssemblyPath}, {build.DllSha256}, probe {build.ProbeSha256}");
    }
}

internal sealed record LoadedBuild(string RunId, int Pid, string Version, string[] Mods, string Profile,
    string AssemblyPath, string DllSha256, string ProbeSha256, string ModVersion);

internal sealed record GameResult(LoadedBuild Build, List<MachineCase> Cases);
