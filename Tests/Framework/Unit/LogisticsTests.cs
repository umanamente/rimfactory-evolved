using System;
using System.IO;
using RimFactory.MachineTests;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class LogisticsTests
{
    [Theory]
    [InlineData(0)] // lost
    [InlineData(6)] // duplicate with a fresh ID
    [InlineData(2)] // partial loss
    public void DetectsSilentErrorsDuringTransfer(int carried)
    {
        var stock = new ResourceBalance();
        stock.Change("Steel", 21);
        stock.Begin();
        stock.Count(1, "Steel", 18, "output");
        stock.Count(2, "Steel", 3, "floor");
        stock.Verify();

        stock.Begin();
        stock.Count(1, "Steel", 18, "output");
        if (carried > 0) stock.Count(2, "Steel", Math.Min(3, carried), "pawn");
        if (carried > 3) stock.Count(3, "Steel", carried - 3, "tray");
        Assert.Throws<InvalidDataException>(stock.Verify);
    }

    [Fact]
    public void RejectsDuplicateIdentityEvenWhenTotalWouldMatch()
    {
        var stock = new ResourceBalance();
        stock.Change("Rice", 6);
        stock.Begin();
        stock.Count(1, "Rice", 3, "floor");
        Assert.Throws<InvalidDataException>(() => stock.Count(1, "Rice", 3, "arm"));
    }

    [Fact]
    public void OnlyExplicitConsumptionAndProductionChangeTheExpectedBalance()
    {
        var stock = new ResourceBalance();
        stock.Change("Rice", 13);
        stock.Begin();
        stock.Count(1, "Rice", 3, "DSU");
        stock.Count(2, "Rice", 10, "recipe");
        stock.Verify();
        stock.Begin();
        stock.Count(1, "Rice", 3, "DSU");
        stock.Count(3, "Meal", 1, "output");
        Assert.Throws<InvalidDataException>(stock.Verify);
        stock.Change("Rice", -10);
        stock.Change("Meal", 1);
        stock.Verify();
        Assert.Throws<InvalidDataException>(() => stock.Change("Rice", -10));
    }

    [Fact]
    public void RequiresCompletedTraceAndOrderedMilestones()
    {
        var dir = Directory.CreateTempSubdirectory("logistics-");
        try
        {
            var test = new MachineCase(Logistics.Cooking)
            {
                Ticks = 1100, AuditStartTick = 100, AuditedTicks = 1000, Checks = [new(true, "started")]
            };
            var scenario = Logistics.Cases[test.Issue];
            var path = Path.Combine(dir.FullName, scenario.File);
            File.WriteAllText(path, "END 1000\n");
            Assert.Throws<InvalidDataException>(() => scenario.Verify(test, dir.FullName));
            test.Milestones.AddRange(scenario.Required);
            scenario.Verify(test, dir.FullName);
            test.AuditStartTick++;
            Assert.Throws<InvalidDataException>(() => scenario.Verify(test, dir.FullName));
            test.AuditStartTick--;
            File.WriteAllText(path, "END 999\n");
            Assert.Throws<InvalidDataException>(() => scenario.Verify(test, dir.FullName));
            File.WriteAllText(path, "END 1000\n");
            test.Milestones.Reverse();
            Assert.Throws<InvalidDataException>(() => scenario.Verify(test, dir.FullName));
        }
        finally { dir.Delete(true); }
    }
}
