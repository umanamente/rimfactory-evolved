using RimFactory.MachineTests;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class MigrationTests
{
    [Theory]
    [InlineData("original", true, false, true)]
    [InlineData("control", true, false, false)]
    [InlineData("migration", false, false, true)]
    [InlineData("restart1", false, false, true)]
    [InlineData("restart2", false, false, false)]
    [InlineData("rollback", true, false, false)]
    [InlineData("plain-old", true, true, false)]
    [InlineData("plain-new", false, true, false)]
    public void ProvidersAndProbeAreExclusive(string stage, bool old, bool plain, bool saves)
    {
        var plan = new Migration("combined", stage, null, new());
        Assert.Equal(old, plan.Old);
        Assert.Equal(plain, plan.Plain);
        Assert.Equal(saves, plan.Saves);
        Assert.Equal(plain ? 3 : 4, plan.Mods.Length);
        Assert.Equal(old ? Migration.Revived : Migration.Evolved, plan.Mods[2]);
        Assert.DoesNotContain(old ? Migration.Evolved : Migration.Revived, plan.Mods);
        Assert.Equal(!plain, plan.Mods.Contains(Migration.Probe));
        Assert.All(Enumerable.Range(1, 4), n => Assert.True(plan.Has(n)));
    }

    [Fact]
    public void IsolatedCasesCannotAccidentallyRunOtherScenarios()
    {
        foreach (int n in Enumerable.Range(1, 4))
        {
            var plan = new Migration($"D-MIG-0{n}", "original", null, new());
            Assert.Equal(n, Enumerable.Range(1, 4).Single(plan.Has));
        }
        var stone = new Migration(Migration.Stone, "original", null, new());
        Assert.Equal(3, Enumerable.Range(1, 4).Single(stone.Has));
    }

    [Fact]
    public void MatchingDllAloneCannotAuthenticateARevivedPackage()
    {
        var files = Enumerable.Range(1, 775).ToDictionary(i => $"{i}.xml", _ => "untrusted");
        files.Add("Assemblies/ProjectRimFactory.dll", Migration.Pin);
        Assert.Throws<InvalidDataException>(() => Migration.VerifyPin(files));
    }

    [Fact]
    public void RejectsWrongProviderRuntimeAndProfile()
    {
        var plan = new Migration("D-MIG-02", "control", "save", new() { ["core"] = "game" });
        var request = new RunRequest("id", [], "1.7", "profile", "mod", Migration.Pin, "probe");
        var build = new LoadedBuild("id", 100, "1.7", plan.Mods, "profile", "mod", Migration.Pin, "probe", "3.0.0");
        plan.Verify(request, build, 100, plan.Runtime);
        foreach (var other in new[]
        {
            build with { Pid = 101 }, build with { RunId = "stale" }, build with { Version = "1.6" },
            build with { Profile = "other" }, build with { AssemblyPath = "other" },
            build with { Mods = [.. plan.Mods, Migration.Evolved] }, build with { Mods = [.. plan.Mods, "zymex.prf.lite"] },
            build with { Mods = plan.Mods.Reverse().ToArray() }, build with { DllSha256 = "other" }, build with { ProbeSha256 = "other" }
        })
            Assert.Throws<InvalidDataException>(() => plan.Verify(request, other, 100, plan.Runtime));
        Assert.Throws<InvalidDataException>(() => plan.Verify(request, build, 100, new() { ["core"] = "other" }));
        Assert.Throws<InvalidDataException>(() => plan.Verify(request with { DllSha256 = "bad" },
            build with { DllSha256 = "bad" }, 100, plan.Runtime));
    }

    [Fact]
    public void AYieldDifferenceStillFailsEvenWhenTheDroneReturns()
    {
        var a = new Snapshot("end", 20051, new() { ["farm.wood"] = "45", ["drones"] = "" });
        var b = new Snapshot("end", 20051, new() { ["farm.wood"] = "47", ["drones"] = "" });
        Assert.Equal("farm.wood: 45 -> 47", Assert.Single(a.Compare(b, true)));
    }

    [Fact]
    public void OnlyKnownPortDefaultsAreAllowedAtTransition()
    {
        Snapshot Sample(string flags) => new("entry", 2300, new Dictionary<string, string>
            { ["port.flags.a"] = flags, ["dsu"] = "767", ["drone"] = "123" });
        var old = Sample("absent");
        var after = Sample("False/True");
        Assert.Empty(old.Compare(after, true));
        Assert.Single(old.Compare(after, false));
        Assert.Single(old.Compare(Sample("True/True"), true));
        Assert.Single(old.Compare(Sample("False/False"), true));
        after.State.Remove("drone");
        after.State["dsu"] = "766";
        after.State["extra"] = "new";
        Assert.Equal(4, old.Compare(after with { Tick = 2301 }, true).Count());
    }
}
