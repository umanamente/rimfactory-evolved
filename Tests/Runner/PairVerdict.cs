using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RimFactory.MachineTests;

internal sealed record Divergence(int Offset, int Tick, int Lane, StoneRole Role, LaneState Previous,
    LaneState Before, LaneState After, int BeforeTotal, int AfterTotal);

internal sealed record PairComparison(string Before, string After, Divergence First, bool Confirmed,
    Divergence BeforeDrift = null, Divergence AfterDrift = null);

internal static class PairVerdict
{
    public const string Loss = "REPRODUCED_938";
    public const string Pending = "ORDER_PENDING";
    public const string Pass = "PASS";
    public const string Other = "OTHER_FAILURE";

    public static PairResult Read(RunRequest request, int pid, PairResult baseline)
    {
        string path = Path.Combine(request.Profile, "game-result.json");
        string log = Path.Combine(request.Profile, "results.txt");
        if (!File.Exists(path) && File.Exists(log))
            throw new InvalidDataException(File.ReadLines(log).FirstOrDefault(l => l.StartsWith("FAIL ")) ?? "Missing game result.");
        var result = JsonSerializer.Deserialize<PairResult>(File.ReadAllText(path));
        request.Verify(result.Build);
        if (result.Build.Pid != pid || result.Name != request.Pair.Name ||
            File.ReadLines(log).LastOrDefault() != "COMPLETE")
            throw new InvalidDataException("Wrong process, phase or end marker.");
        ValidateTrace(result, baseline);
        if (baseline == null)
        {
            string original = PairPlan.Original(request.Profile);
            if (RunRequest.Hash(original) != result.SaveSha256) throw new InvalidDataException("Invalid original save hash.");
            RestartVerdict.VerifySave(original, request.Version, result.StartTick);
        }
        else if (result.SaveSha256 != request.Pair.InputSha256 ||
                 RunRequest.Hash(RestartPlan.InputPath(request.Profile)) != baseline.SaveSha256)
            throw new InvalidDataException("Wrong or modified input copy.");
        return result;
    }

    public static void ValidateTrace(PairResult result, PairResult baseline)
    {
        var frames = result.Frames;
        if (result.StartTick < 0 || result.Roles.Length != 4 || frames.Count == 0 || frames[0].Offset != 0 ||
            frames.Any(f => f.Lanes.Length != 4) || frames.Zip(frames.Skip(1)).Any(p => p.First.Offset >= p.Second.Offset))
            throw new InvalidDataException("Incomplete or unordered trace.");
        if (baseline == null)
        {
            string[] recipes = ["Any", "Granite", "Any", "Marble"];
            if (result.Name != "baseline" || frames.Count != 1 || result.ObservedTicks != 0 ||
                result.Roles.SelectMany(r => new[] { r.Table, r.Machine, r.Bill, r.Chunk }).Distinct().Count() != 16 ||
                result.Roles.Where((r, i) => r.Recipe != "Make_StoneBlocks" + recipes[i] ||
                    r.Material != (i < 2 ? "ChunkGranite" : "ChunkMarble")).Any() ||
                frames[0].TotalBlocks != 0 || frames[0].Lanes.Any(s => !s.Spawned || s.Held || s.Consumed ||
                    s.Remaining != 1 || s.State != "Ready" || s.Blocks != 0 || s.Buffered != 0 || !s.Bound))
                throw new InvalidDataException("Invalid pre-work fixture.");
            return;
        }
        if (result.SaveSha256 != baseline.SaveSha256 || result.MapId != baseline.MapId || result.StartTick != baseline.StartTick)
            throw new InvalidDataException("Unexpected save, map or entry tick.");
        for (int i = 0; i < 4; i++)
            if (result.Roles[i] != baseline.Roles[i] || frames[0].Lanes[i] != baseline.Frames[0].Lanes[i])
                throw new InvalidDataException($"Initial mismatch on lane {i + 1}. Expected {baseline.Roles[i]} " +
                    $"{baseline.Frames[0].Lanes[i]}. Got {result.Roles[i]} {frames[0].Lanes[i]}.");
        if (frames[0].TotalBlocks != 0) throw new InvalidDataException("Unexpected blocks on the loaded map.");
        if (result.ObservedTicks != PairPlan.End || frames[^1].Offset != PairPlan.End ||
            !PairPlan.Checkpoints.All(t => frames.Any(f => f.Offset == t)) ||
            !result.Core.SequenceEqual(new[] { 20, 20, 20, 20 }))
            throw new InvalidDataException("Missing checkpoint, incomplete simulation or invalid Core control.");
    }

    // Run-length encoded observations. A missing change at a tick means the previous state still applies.
    public static Divergence FirstDifference(PairResult before, PairResult after)
    {
        int a = 0, b = 0;
        PairFrame previous = null;
        foreach (int t in before.Frames.Concat(after.Frames).Select(f => f.Offset).Distinct().Order())
        {
            if (a + 1 < before.Frames.Count && before.Frames[a + 1].Offset == t) a++;
            if (b + 1 < after.Frames.Count && after.Frames[b + 1].Offset == t) b++;
            var left = before.Frames[a];
            var right = after.Frames[b];
            if (!left.SameState(right))
            {
                int lane = Enumerable.Range(0, 4).FirstOrDefault(i => left.Lanes[i] != right.Lanes[i], -1);
                return new Divergence(t, before.StartTick + t, lane + 1, lane < 0 ? null : before.Roles[lane],
                    lane < 0 ? null : previous?.Lanes[lane], lane < 0 ? null : left.Lanes[lane],
                    lane < 0 ? null : right.Lanes[lane], left.TotalBlocks, right.TotalBlocks);
            }
            previous = left;
        }
        return null;
    }

    public static string Classify(PairResult run)
    {
        var deadline = run.Frames.Single(f => f.Offset == PairPlan.Deadline);
        if (deadline.Lanes.Any(s => !s.Consumed && s.Remaining == 1 && s.Blocks == 0)) return Pending;
        bool Matches(bool lost)
        {
            foreach (var frame in run.Frames)
            {
                if (frame.TotalBlocks != frame.Lanes.Sum(l => l.Blocks)) return false;
                for (int i = 0; i < 4; i++)
                {
                    var s = frame.Lanes[i];
                    int expected = lost && i is 0 or 2 ? 0 : 20;
                    if (!s.Bound || !s.Reserved || !s.Powered || s.Broken || s.Wrong != 0 ||
                        s.Remaining != (s.Consumed ? 0 : 1) || (s.Spawned ? 1 : 0) + (s.Held ? 1 : 0) + (s.Consumed ? 1 : 0) != 1 ||
                        s.Blocks + s.Buffered != (s.Consumed ? expected : 0)) return false;
                    if (frame.Offset == 500 && (!s.Held || s.State != "Working" || s.StartedAt == null)) return false;
                    if (frame.Offset >= PairPlan.Deadline && (!s.Consumed || s.Blocks != expected || s.Buffered != 0 ||
                        s.State != "Ready")) return false;
                }
            }
            for (int i = 0; i < 4; i++)
                if (run.Frames.Zip(run.Frames.Skip(1)).Count(p => p.First.Lanes[i].Remaining != p.Second.Lanes[i].Remaining) != 1)
                    return false;
            return true;
        }
        return Matches(false) ? Pass : Matches(true) ? Loss : Other;
    }

    public static PairComparison Compare(PairResult before, PairResult after)
    {
        string old = Classify(before), current = Classify(after);
        var first = FirstDifference(before, after);
        bool confirmed = old == Loss && current == Pass && first is
        {
            Lane: 1 or 3,
            Previous: { Held: true, Remaining: 1 },
            Before: { Consumed: true, Remaining: 0, Blocks: 0, Buffered: 0 },
            After: { Consumed: true, Remaining: 0 }
        } && first.After.Blocks + first.After.Buffered == 20;
        return new PairComparison(old, current, first, confirmed);
    }

    public static string Status(System.Collections.Generic.IReadOnlyList<PairComparison> comparisons, int requested)
    {
        if (requested < 1 || comparisons.Count != requested) throw new InvalidDataException("Incomplete pair series.");
        if (comparisons.Any(c => c.BeforeDrift != null || c.AfterDrift != null || c != comparisons[0])) return "FLAKY";
        return comparisons.All(c => c.Confirmed) ? "PASS" : "FAIL";
    }
}
