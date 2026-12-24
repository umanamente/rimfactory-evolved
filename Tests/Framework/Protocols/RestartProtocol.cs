using System.Collections.Generic;
using System.IO;

namespace RimFactory.MachineTests;

// Only external JSON carries the scenario. No test state is restored from the game save.
internal sealed record RestartPlan(int Step, int StartTick = 0, string InputSha256 = null)
{
    public const string AutoSave = "autostart.rws";
    public string Name => Step switch
    {
        0 => "control", 1 => "resume1", 2 => "resume2", _ => throw new InvalidDataException("Invalid restart step.")
    };
    public int[] Offsets => Step switch
    {
        0 => [500, 501, 750, 751, 1000, 3000, 5000, 5500, 8000, 10000],
        1 => [500, 501, 750],
        2 => [750, 751, 1000, 3000, 5000, 5500, 8000, 10000],
        _ => throw new InvalidDataException("Invalid restart step.")
    };
    // The fastest stone jobs can finish one tick after +1000. Save on an earlier rare-tick boundary.
    public int SaveAt => Step == 0 ? 500 : Step == 1 ? 750 : -1;
    public string SaveName => "machines-" + SaveAt;
    public string OutputPath(string profile) => Path.Combine(profile, "Saves", SaveName + ".rws");
    public static string InputPath(string profile) => Path.Combine(profile, "Saves", AutoSave);
}

internal sealed record StoneState(string Table, string Machine, string Bill, string Recipe, int Remaining,
    int ExtraRemaining, string State, int WorkTicks, bool Bound, bool Reserved, string HeldId, string HeldDef,
    bool Consumed, int Granite, int Marble, int Buffered);
internal sealed record ImportState(string Database, string Assembler, string Active, float WorkLeft,
    string Queue, string Learned, string Imported, int Subscribers, bool Linked);
internal sealed record DrillState(string Machine, float Fuel, int Progress, int Produced);
internal sealed record MachineSample(int Offset, int Tick, int MapId, StoneState[] Stones, ImportState[] Imports,
    DrillState Running, DrillState Empty, int BlocksOnMap, int LooseInputs);

internal sealed record BillChange(int Offset, int Lane, string Bill, int Before, int After);

internal sealed record RestartResult(LoadedBuild Build, int Step, int StartTick, string InputSha256)
{
    public int? SaveTick { get; set; }
    public string OutputSha256 { get; set; }
    public List<MachineSample> Samples { get; init; } = [];
    public List<BillChange> Changes { get; init; } = [];
}
