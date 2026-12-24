using RimFactory.MachineTests;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class MachineRunnerTests : IDisposable
{
    private readonly string profile = Directory.CreateTempSubdirectory("machine-run-").FullName;
    private readonly RunRequest request;
    private readonly GameResult result;
    private string ResultPath => Path.Combine(profile, "game-result.json");
    private string Marker => Path.Combine(profile, "results.txt");

    public MachineRunnerTests()
    {
        request = new RunRequest("run", [938, 953, 935], "1.7", profile, Path.Combine(profile, "mod.dll"), "mod", "probe");
        var build = new LoadedBuild("run", 42, "1.7", RunRequest.Mods, profile, request.AssemblyPath, "mod", "probe", "test");
        result = new GameResult(build, request.Issues.Select(issue => new MachineCase(issue)
        {
            Ticks = Verdict.Cases[issue].Ticks,
            Checks = Enumerable.Repeat(new Observation(true, "ok"), Verdict.Cases[issue].Checks).ToList()
        }).ToList());
        File.WriteAllText(Marker, "PASS\n");
    }

    public void Dispose() => Directory.Delete(profile, true);

    [Fact]
    public void RequiresBothCompletedResultsAndFinalMarker()
    {
        Assert.Throws<FileNotFoundException>(() => Verdict.Read(profile, request, 42));
        RunRequest.Write(ResultPath, result);
        Assert.All(Verdict.Read(profile, request, 42).Cases, c => Assert.True(c.Passed));
        File.WriteAllText(Marker, "PASS\nBEGIN #938\n");
        Assert.Throws<InvalidDataException>(() => Verdict.Read(profile, request, 42));
    }

    [Fact]
    public void RejectsWrongProcessProfileBuildOrMods()
    {
        RunRequest.Write(ResultPath, result);
        Assert.Throws<InvalidDataException>(() => Verdict.Read(profile, request, 99));
        var b = result.Build;
        foreach (var wrong in new[]
        {
            b with { RunId = "stale" }, b with { Profile = Path.Combine(profile, "other") },
            b with { Version = "1.6" }, b with { Mods = RunRequest.Mods.Reverse().ToArray() },
            b with { DllSha256 = "wrong" }, b with { ProbeSha256 = "wrong" },
            b with { AssemblyPath = Path.Combine(profile, "stale.dll") }
        })
            Assert.Throws<InvalidDataException>(() => request.Verify(wrong));
    }

    [Fact]
    public void MissingTicksChecksOrCasesDoNotPass()
    {
        var test = result.Cases[0];
        test.Ticks--;
        Assert.Throws<InvalidDataException>(() => Read());
        test.Ticks++;
        test.Checks.Clear();
        Assert.Throws<InvalidDataException>(() => Read());
        result.Cases.RemoveAt(0);
        Assert.Throws<InvalidDataException>(() => Read());
    }

    [Fact]
    public void LostOutputFailsEvenWithASuccessMarker()
    {
        result.Cases[0].Checks[0] = new Observation(false, "blocks=0 expected=20");
        Assert.Throws<InvalidDataException>(() => Read());
        File.WriteAllText(Marker, "FAIL\n");
        Assert.False(Read().Cases[0].Passed);
    }

    private GameResult Read()
    {
        File.Delete(ResultPath);
        RunRequest.Write(ResultPath, result);
        return Verdict.Read(profile, request, 42);
    }

    [Theory]
    [InlineData("16:00:01  ERROR Def not found", true)]
    [InlineData("16:00:01  ERR Unknown type", true)]
    [InlineData("16:00:01  FATAL Game failed", true)]
    [InlineData("Exception: missing link", true)]
    [InlineData("System.InvalidOperationException: bad state", true)]
    [InlineData("16:48:10  WARN Object with load ID Human is referenced but is not deep-saved.", true)]
    [InlineData("16:48:24  WARN Could not resolve reference to object with loadID Thing_Human", true)]
    [InlineData("16:48:24  WARN Pawn has relation with null pawn after loading.", true)]
    [InlineData("17:28:20  WARN Random state stack is not empty. There were more calls to PushState than PopState. Fixing.", true)]
    [InlineData("16:00:01  WARN DrawTexture: Stub!", false)]
    [InlineData("16:00:01  INFO No errors", false)]
    public void DistinguishesGameErrorsFromWarnings(string line, bool expected) =>
        Assert.Equal(expected, Verdict.IsGameError(line));
}
