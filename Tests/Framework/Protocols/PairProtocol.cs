using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RimFactory.MachineTests;

internal sealed record PairPlan(string Name, string InputSha256 = null)
{
    public const int Seed = 938;
    public const int Deadline = 3000;
    public const int End = 5000;
    public static readonly int[] Checkpoints = [0, 1, 500, Deadline, End];
    public static string Original(string profile) => Path.Combine(profile, "Saves", "baseline.rws");
}

internal sealed record StoneRole(string Table, string Machine, string Bill, string Recipe, string Chunk, string Material);
internal sealed record LaneState(bool Spawned, bool Held, bool Consumed, int Remaining, string State, int? StartedAt,
    bool Bound, bool Reserved, bool Powered, bool Broken, int Buffered, int Blocks, int Wrong);

internal sealed record PairFrame(int Offset, LaneState[] Lanes, int TotalBlocks)
{
    public bool SameState(PairFrame other) => TotalBlocks == other.TotalBlocks && Lanes.SequenceEqual(other.Lanes);
}

internal sealed record PairResult(LoadedBuild Build, string Name, int StartTick, int MapId, string SaveSha256,
    StoneRole[] Roles, int[] Core, List<PairFrame> Frames, int ObservedTicks);
