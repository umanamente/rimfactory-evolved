using RimFactory.MachineTests;
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class MachineRestartTests
{
    private const string Granite = "Make_StoneBlocksGranite";
    private const string Marble = "Make_StoneBlocksMarble";

    private static MachineSample Snapshot(int t)
    {
        string[] recipes = ["Make_StoneBlocksAny", Granite, "Make_StoneBlocksAny", Marble];
        var stones = recipes.Select((recipe, i) =>
        {
            bool next = i == 0 && t > 5000;
            bool working = t < 3000 || (next && t < 8000);
            int count = t < 3000 ? 0 : next && t >= 8000 ? 40 : 20;
            return new StoneState($"bench{i}", $"sal{i}", $"bill{i}", recipe, t < 3000 ? 1 : 0,
                next ? working ? 1 : 0 : -1, working ? "Working" : "Ready", working ? t % 5000 - 15 : 0, true, true,
                working ? $"chunk{i}" : null, working ? i < 2 ? "ChunkGranite" : "ChunkMarble" : null, !working,
                i < 2 ? count : 0, i >= 2 ? count : 0, 0);
        }).ToArray();
        string learned = t < 3000 ? "" : t < 5000 ? Granite : Granite + "," + Marble;
        var db = new ImportState("db", "asm", t < 3000 ? Granite : t < 5000 ? Marble : null,
            t < 5000 ? 500 : 0, t < 3000 ? Marble : "", learned, learned, 1, true);
        return new MachineSample(t, 7 + t, 5, stones, [db, db with { Database = "db2", Assembler = "asm2" }],
            new DrillState("drill", 70 - t * 10f / 60000, t % 2000, t / 2000), new DrillState("empty", 0, 0, 0),
            stones.Sum(s => s.Granite + s.Marble), 0);
    }

    private static RestartResult Stage(int step) => new(null, step, 7, null)
    {
        Samples = new RestartPlan(step).Offsets.Select(Snapshot).ToList(),
        Changes = step == 1 ? [] : [.. Enumerable.Range(0, 4).Select(i => new BillChange(2000 + i, i + 1, $"bill{i}", 1, 0)),
            new BillChange(7000, 1, "new", 1, 0)]
    };

    [Fact]
    public void BothColdStartsMatchTheSameControl()
    {
        var control = Stage(0);
        Assert.Empty(RestartVerdict.Compare(control, control));
        Assert.Empty(RestartVerdict.Compare(Stage(1), control));
        Assert.Empty(RestartVerdict.Compare(Stage(2), control));
    }

    [Theory]
    [InlineData("tick")]
    [InlineData("map")]
    [InlineData("input")]
    [InlineData("progress")]
    [InlineData("reservation")]
    [InlineData("bill")]
    [InlineData("queue")]
    [InlineData("duplicate")]
    [InlineData("fuel")]
    [InlineData("empty")]
    public void DetectsDamageEvenWhenProductionLaterCatchesUp(string defect)
    {
        var result = Stage(2);
        var s = result.Samples[0];
        var stone = s.Stones[0];
        var db = s.Imports[0];
        switch (defect)
        {
            case "tick": result.Samples[0] = s with { Tick = s.Tick + 1 }; break;
            case "map": result.Samples[0] = s with { MapId = 6 }; break;
            case "input": s.Stones[0] = stone with { HeldId = "replacement" }; break;
            case "progress": s.Stones[0] = stone with { WorkTicks = 1 }; break;
            case "reservation": s.Stones[0] = stone with { Reserved = false }; break;
            case "bill": s.Stones[0] = stone with { Bill = "replacement" }; break;
            case "queue": s.Imports[0] = db with { Queue = "" }; break;
            case "duplicate": s.Imports[0] = db with { Subscribers = 2 }; break;
            case "fuel": result.Samples[0] = s with { Running = s.Running with { Fuel = 70 } }; break;
            case "empty": result.Samples[0] = s with { Empty = s.Empty with { Progress = 250 } }; break;
        }
        Assert.Contains(RestartVerdict.Compare(result, Stage(0)), message => message.StartsWith("resume2 +750 "));
    }

    [Fact]
    public void DetectsRepeatedOrDelayedCompletionEvenWithCorrectSnapshots()
    {
        var replay = Stage(2);
        replay.Changes.Add(replay.Changes[0]);
        Assert.NotEmpty(RestartVerdict.Compare(replay, Stage(0)));
        var delayed = Stage(2);
        delayed.Changes[0] = delayed.Changes[0] with { Offset = 2010 };
        Assert.NotEmpty(RestartVerdict.Compare(delayed, Stage(0)));
        var early = Stage(1);
        early.Changes.Add(new BillChange(700, 1, "bill0", 1, 0));
        Assert.NotEmpty(RestartVerdict.Compare(early, Stage(0)));
    }

    [Fact]
    public void CommonSilentLossAndExtraProductionBothFail()
    {
        var control = Stage(0);
        var lost = control.Samples.Single(s => s.Offset == 3000);
        lost.Stones[0] = lost.Stones[0] with { Granite = 0 };
        Assert.NotEmpty(RestartVerdict.Compare(control, control));
        var replayed = Stage(2);
        var last = replayed.Samples.Last();
        replayed.Samples[^1] = last with { BlocksOnMap = 120 };
        Assert.NotEmpty(RestartVerdict.Compare(replayed, Stage(0)));
        replayed.Samples[^1] = last;
        last.Stones[0] = last.Stones[0] with { ExtraRemaining = 1 };
        Assert.NotEmpty(RestartVerdict.Compare(replayed, Stage(0)));
    }

    [Fact]
    public void PreservesTheReasonForAnInterruptedScenario()
    {
        var dir = Directory.CreateTempSubdirectory("scenario-");
        try
        {
            var request = new RunRequest("id", [938, 953, 935], "1.7", dir.FullName, "mod.dll", "dll", "probe",
                new RestartPlan(0));
            File.WriteAllText(Path.Combine(dir.FullName, "results.txt"), "+500\nFAIL missing stonecutter at tick 5501\n");
            var error = Assert.Throws<InvalidDataException>(() => RestartVerdict.Read(request, 101, []));
            Assert.Contains("control: FAIL missing stonecutter at tick 5501", error.Message);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void RequiresRealCheckpointMatchingTickAndNoTestComponent()
    {
        var dir = Directory.CreateTempSubdirectory("control-");
        try
        {
            var plan = new RestartPlan(0);
            string profile = dir.FullName;
            var request = new RunRequest("id", [938, 953, 935], "1.7", profile, Path.Combine(profile, "mod.dll"), "dll", "probe", plan);
            var build = new LoadedBuild("id", 101, "1.7", RunRequest.Mods, profile, request.AssemblyPath, "dll", "probe", "version");
            var result = Stage(0) with { Build = build, SaveTick = 507 };
            dir.CreateSubdirectory("Saves");
            var save = new XElement("savegame",
                new XElement("meta", new XElement("gameVersion", "1.7"),
                    new XElement("modIds", RunRequest.Mods.Select(id => new XElement("li", id)))),
                new XElement("game", new XElement("tickManager", new XElement("ticksGame", 507)), new XElement("components")));
            File.WriteAllText(Path.Combine(profile, "results.txt"), "COMPLETE");
            RestartResult Read()
            {
                save.Save(plan.OutputPath(profile));
                result.OutputSha256 = RunRequest.Hash(plan.OutputPath(profile));
                string path = Path.Combine(profile, "game-result.json");
                File.Delete(path);
                RunRequest.Write(path, result);
                return RestartVerdict.Read(request, 101, []);
            }
            Assert.Equal(507, Read().SaveTick);
            File.AppendAllText(plan.OutputPath(profile), " ");
            Assert.Throws<InvalidDataException>(() => RestartVerdict.VerifyFiles(result));
            save.Descendants("ticksGame").Single().Value = "510";
            Assert.Throws<InvalidDataException>(() => Read());
            save.Descendants("ticksGame").Single().Value = "507";
            save.Descendants("components").Single().Add(new XElement("li", new XAttribute("Class", "RimFactory.MachineTests.MachineTests")));
            Assert.Throws<InvalidDataException>(() => Read());
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void VerifiesProcessLineageAndCompletenessOnTheSecondLoad()
    {
        var dir = Directory.CreateTempSubdirectory("resume-");
        try
        {
            string profile = dir.FullName;
            dir.CreateSubdirectory("Saves");
            File.WriteAllText(RestartPlan.InputPath(profile), "copy");
            var hash = RunRequest.Hash(RestartPlan.InputPath(profile));
            var request = new RunRequest("id", [938, 953, 935], "1.7", profile, Path.Combine(profile, "mod.dll"), "dll", "probe",
                new RestartPlan(2, 7, hash));
            var build = new LoadedBuild("id", 103, "1.7", RunRequest.Mods, profile, request.AssemblyPath, "dll", "probe", "version");
            var control = Stage(0) with { Build = build with { Pid = 101 } };
            var first = Stage(1) with { Build = build with { Pid = 102 }, OutputSha256 = hash };
            var second = Stage(2) with { Build = build, InputSha256 = hash };
            string marker = Path.Combine(profile, "results.txt");
            File.WriteAllText(marker, "COMPLETE");
            RunRequest.Write(Path.Combine(profile, "game-result.json"), second);
            RestartResult Read() => RestartVerdict.Read(request, 103, [control, first]);
            Assert.Equal(2, Read().Step);
            Assert.Throws<InvalidDataException>(() => RestartVerdict.Read(request, 103, [control]));
            Assert.Throws<InvalidDataException>(() => RestartVerdict.Read(request, 103, [control, first with { Build = build }]));
            first.OutputSha256 = "unrelated";
            Assert.Throws<InvalidDataException>(() => Read());
            first.OutputSha256 = hash;
            File.WriteAllText(marker, "BEGIN");
            Assert.Throws<InvalidDataException>(() => Read());
            File.WriteAllText(marker, "COMPLETE");
            File.AppendAllText(RestartPlan.InputPath(profile), "changed");
            Assert.Throws<InvalidDataException>(() => Read());
        }
        finally { dir.Delete(true); }
    }
}
