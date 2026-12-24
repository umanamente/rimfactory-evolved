using RimFactory.MachineTests;
using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class RecoveryTests : IDisposable
{
    private readonly DirectoryInfo profile = Directory.CreateTempSubdirectory("rfe-recovery-");
    public void Dispose() => profile.Delete(true);

    [Fact]
    public void ContinuationsCannotBeRunAsFreshMaps()
    {
        var initial = Recovery.Initial("all");
        Assert.Equal(Recovery.Initial("R01").Concat(Recovery.Initial("D01")), initial);
        Assert.DoesNotContain(Recovery.RepairLoad, initial);
        Assert.DoesNotContain(Recovery.FlightLoad, initial);
        Assert.Equal(Recovery.Cases.Count, initial.Distinct().Count() + 2);
        Assert.Empty(initial.Intersect(Logistics.Cases.Keys));
        Assert.Throws<ArgumentException>(() => Recovery.Initial("R01d"));
    }

    [Theory]
    [InlineData(Recovery.Repair, Recovery.RepairLoad)]
    [InlineData(Recovery.Field, Recovery.FlightLoad)]
    public void CheckpointMustMatchCaseAndOriginalBytes(int issue, int continuation)
    {
        var test = new MachineCase(issue) { Ticks = 4000 };
        void Check() => Recovery.VerifySave(test, profile.FullName);
        Assert.Throws<InvalidDataException>(Check);
        var save = new RecoverySave(continuation, 1500, 500, "active", null);
        var file = save.PathIn(profile.FullName);
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file, "checkpoint");
        test.Checkpoint = save = save with { Sha256 = RunRequest.Hash(file) };
        Check();
        foreach (var wrong in new[]
        {
            save with { Continuation = issue }, save with { Offset = test.Ticks },
            save with { Tick = 499 }, save with { Signature = "" }
        })
        {
            test.Checkpoint = wrong;
            Assert.Throws<InvalidDataException>(Check);
        }
        test.Checkpoint = save;
        File.AppendAllText(file, "changed");
        Assert.Throws<InvalidDataException>(Check);
    }

    [Theory]
    [InlineData(Recovery.Repair, "job")]
    [InlineData(Recovery.Contended, "claim")]
    [InlineData(Recovery.Field, "retry")]
    [InlineData(Recovery.FlightLoad, "load")]
    [InlineData(Recovery.Cargo, "cargo2")]
    public void MissingEventCannotBeHiddenByEndMarker(int issue, string missing)
    {
        var test = new MachineCase(issue) { Ticks = 6000, AuditedTicks = 6000, Checks = [new(true, "ok")] };
        var scenario = Logistics.Scenario(issue);
        test.Milestones.AddRange(scenario.Required);
        File.WriteAllText(Path.Combine(profile.FullName, scenario.File), "END 6000\n");
        scenario.Verify(test, profile.FullName);
        Assert.True(test.Milestones.Remove(missing));
        Assert.Throws<InvalidDataException>(() => scenario.Verify(test, profile.FullName));
    }
}
