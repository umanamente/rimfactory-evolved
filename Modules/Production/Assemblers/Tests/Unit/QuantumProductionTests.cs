using ProjectRimFactory.SAL3.Things.Assemblers.Special;
using Xunit;

namespace ProjectRimFactory.Tests;

public class QuantumProductionTests
{
    [Fact]
    public void CountsItemsByDefAndQualityAcrossBatches()
    {
        var log = new QuantumProduction();
        log.Record("A", true, 2);
        log.Record("B", false, 5);
        log.Record("A", true, 4);
        log.Record("A", false, 1);
        Assert.Equal(2, log.Products.Count);
        Assert.Equal(6, log.Products["A"].Total.Legendary);
        Assert.Equal(1, log.Products["A"].Recent.Masterwork);
        Assert.Equal(0, log.Products["B"].Recent.Legendary);
        Assert.Equal(6, log.Total.Legendary);
        Assert.Equal(6, log.Recent.Masterwork);
    }

    [Fact]
    public void ViewingAnEmptyReportDoesNotHideTheFirstItem()
    {
        var log = new QuantumProduction();
        log.MarkRead(120);
        Assert.False(log.ShouldAlert(120));
        log.Record("A", false, 1);
        Assert.True(log.ShouldAlert(121));
        Assert.True(log.ShouldAlert(100000));
    }

    [Fact]
    public void ReadingDefersOnlyNewAlertsForFiveRealSeconds()
    {
        var log = new QuantumProduction();
        log.Record("A", true, 4);
        const long closed = 3_000_000_000;
        log.MarkRead(closed);
        Assert.False(log.ShouldAlert(closed));
        Assert.False(log.Products["A"].Recent.Any);
        log.Record("B", false, 3);
        Assert.False(log.ShouldAlert(closed + 4999));
        Assert.True(log.ShouldAlert(closed + 5000));
        Assert.Equal(4, log.Total.Legendary);
        Assert.Equal(0, log.Recent.Legendary);
        Assert.Equal(3, log.Recent.Masterwork);
        log.MarkRead(closed + 5100);
        Assert.False(log.ShouldAlert(closed + 10100));
        Assert.Equal(3, log.Products["B"].Total.Masterwork);
    }

    [Fact]
    public void ContinuousProductionDoesNotExtendTheDelay()
    {
        var log = new QuantumProduction();
        log.Record("A", true, 1);
        log.MarkRead(1000);
        for (int time = 1000; time < 6000; time += 100)
        {
            log.Record("A", true, 1);
            Assert.False(log.ShouldAlert(time));
        }
        Assert.True(log.ShouldAlert(6000));
        Assert.Equal(50, log.Recent.Legendary);
        log.MarkRead(6001);
        log.Record("B", false, 1);
        Assert.False(log.ShouldAlert(11000));
        Assert.True(log.ShouldAlert(11001));
    }

    [Fact]
    public void FirstNewItemAfterAnIdlePeriodIsShownImmediately()
    {
        var log = new QuantumProduction();
        log.Record("A", true, 2);
        log.MarkRead(100);
        Assert.False(log.ShouldAlert(8000));
        log.Record("B", false, 1);
        Assert.True(log.ShouldAlert(8000));
    }

    [Fact]
    public void MapsHaveIndependentCountsAndReadState()
    {
        var home = new QuantumProduction();
        var baseCamp = new QuantumProduction();
        home.Record("A", true, 1);
        baseCamp.Record("A", true, 7);
        home.MarkRead(2400);
        Assert.True(baseCamp.ShouldAlert(1));
        Assert.Equal(7, baseCamp.Recent.Legendary);
        Assert.Equal(1, home.Total.Legendary);
    }
}
