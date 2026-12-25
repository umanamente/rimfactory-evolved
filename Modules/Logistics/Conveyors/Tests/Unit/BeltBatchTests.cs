using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class BeltBatchTests
{
    private static readonly BeltBatch Twenty = BeltBatch.Default with { Mode = BatchMode.CollectAmount };

    [Fact]
    public void AnOrdinaryBeltNeverHoldsAStack() => Assert.False(BeltBatch.Default.Holds(1, 75, 0));

    [Theory]
    [InlineData(19, 75, true)]
    [InlineData(20, 75, false)]
    [InlineData(75, 75, false)]
    // Meals stack to ten, weapons do not stack at all.
    [InlineData(9, 10, true)]
    [InlineData(10, 10, false)]
    [InlineData(1, 1, false)]
    public void AnAmountLeavesAsSoonAsItIsReached(int count, int limit, bool holds) =>
        Assert.Equal(holds, Twenty.Holds(count, limit, 0));

    [Theory]
    [InlineData(74, 75, true)]
    [InlineData(75, 75, false)]
    [InlineData(1, 1, false)]
    public void AFullStackDependsOnTheItem(int count, int limit, bool holds) =>
        Assert.Equal(holds, (BeltBatch.Default with { Mode = BatchMode.FillStack }).Holds(count, limit, 0));

    [Fact]
    public void TheTimerSendsAnIncompleteBatch()
    {
        Assert.True(Twenty.Holds(3, 75, 599));
        Assert.False(Twenty.Holds(3, 75, 600));
        Assert.True((Twenty with { Timed = false }).Holds(3, 75, 1_000_000));
        Assert.Equal(10, Twenty.SecondsLeft(0));
        Assert.Equal(9, Twenty.SecondsLeft(60));
        Assert.Equal(1, Twenty.SecondsLeft(599));
        Assert.Equal(0, Twenty.SecondsLeft(900));
    }

    [Fact]
    public void NumbersStayInRange()
    {
        Assert.Equal(BeltBatch.Smallest, Twenty.WithAmount(0).Amount);
        Assert.Equal(1, Twenty.WithSeconds(-3).Seconds);
        Assert.Equal(new BeltBatch(BatchMode.FillStack, 2, false, 999), BeltBatch.Load(BatchMode.FillStack, 1, false, 5000));
    }
}
