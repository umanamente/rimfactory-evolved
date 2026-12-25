using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class ArmRuleTests
{
    [Fact]
    public void ANewArmMovesWholeStacks()
    {
        Assert.Equal(75, ArmRule.Default.Portion(75, 75, 500));
        Assert.Equal(1, ArmRule.Default.Portion(1, 75, 0));
    }

    [Theory]
    [InlineData(75, 0, 20)]
    [InlineData(75, 12, 8)]
    [InlineData(5, 12, 5)]
    [InlineData(75, 20, 0)]
    [InlineData(75, 33, 0)]
    public void KeepStockedOnlyFillsTheGap(int stack, int delivered, int expected) =>
        Assert.Equal(expected, (ArmRule.Default with { Job = ArmJob.KeepStocked }).Portion(stack, 75, delivered));

    [Theory]
    [InlineData(20, false, 60, 75, 20)]
    [InlineData(20, false, 20, 75, 20)]
    [InlineData(20, false, 19, 75, 0)]
    [InlineData(20, true, 19, 75, 19)]
    [InlineData(20, true, 60, 75, 20)]
    // Meals stack to ten. A full stack is a complete batch.
    [InlineData(20, false, 10, 10, 10)]
    [InlineData(20, false, 9, 10, 0)]
    [InlineData(1, false, 1, 1, 1)]
    public void BatchesWaitForALargeEnoughStack(int size, bool smaller, int stack, int limit, int expected) =>
        Assert.Equal(expected, new ArmRule(ArmJob.Batches, 20, size, smaller).Portion(stack, limit, 1000));

    [Fact]
    public void EachJobRemembersItsOwnNumber()
    {
        var rule = (ArmRule.Default with { Job = ArmJob.KeepStocked }).WithAmount(40) with { Job = ArmJob.Batches };
        rule = rule.WithAmount(5);
        Assert.Equal((40, 5), (rule.Keep, rule.Batch));
        Assert.Equal(1, rule.WithAmount(0).Batch);
        Assert.Equal(ArmRule.Largest, rule.WithAmount(int.MaxValue).Batch);
        Assert.Equal(ArmRule.Default, ArmRule.Default.WithAmount(7));
    }

    [Fact]
    public void AnOldSaveKeepsItsChoice()
    {
        var one = ArmRule.Load(ArmJob.MoveEverything, 20, 20, false, singleItems: true);
        Assert.Equal((ArmJob.Batches, 1), (one.Job, one.Batch));
        Assert.True(one.SingleItems);
        Assert.Equal(ArmRule.Default, ArmRule.Load(ArmJob.MoveEverything, 20, 20, false, singleItems: false));
        // A new save has both the job and the old flag.
        Assert.Equal(one, ArmRule.Load(ArmJob.Batches, 20, 1, false, singleItems: true));
        Assert.Equal(1, ArmRule.Load(ArmJob.KeepStocked, -5, 20, false, false).Keep);
    }
}
