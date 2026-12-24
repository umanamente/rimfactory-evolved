using ProjectRimFactory.AnimalStation;
using Xunit;

namespace ProjectRimFactory.Tests;

public class FarmCycleTests
{
    [Fact]
    public void DrawSampleIsValidOnlyForItsAnimalAndRenderedFrame()
    {
        Assert.False(default(FarmCycle.DrawSample).Matches(0, 0));
        var sample = new FarmCycle.DrawSample(0, 18, FarmCycle.At(70, 120));
        Assert.True(sample.Matches(0, 18));
        Assert.True(sample.Pose.CarryingFullSize);
        Assert.False(sample.Matches(0, 19));
        Assert.False(sample.Matches(1, 18));
    }

    [Fact]
    public void ParallelPreparationIsLocalToOneMapAndOneRenderedFrame()
    {
        var batch = new FarmCycle.CarryBatch();
        for (int id = 1; id <= 16; id++) batch.Register(id);
        for (int i = 0; i < 15; i++) batch.Include(0);
        Assert.False(batch.PrepareInParallel);
        batch.Include(0);
        Assert.True(batch.PrepareInParallel);
        Assert.False(new FarmCycle.CarryBatch().PrepareInParallel);
        batch.Include(3);
        Assert.False(batch.PrepareInParallel);
    }

    [Fact]
    public void StationLimitFollowsSpawnDespawnAndMapTransfers()
    {
        var source = new FarmCycle.CarryBatch();
        var destination = new FarmCycle.CarryBatch();
        for (int id = 1; id <= 15; id++) source.Register(id);
        source.Register(15);
        Assert.False(source.CanReachThreshold);
        source.Register(16);
        Assert.True(source.CanReachThreshold);
        Assert.False(source.PrepareInParallel);
        for (int i = 0; i < 16; i++) source.Include(5);
        Assert.True(source.PrepareInParallel);
        source.Unregister(16);
        destination.Register(16);
        Assert.False(source.CanReachThreshold);
        Assert.False(source.PrepareInParallel);
        Assert.False(destination.CanReachThreshold);
    }

    [Theory]
    [InlineData(1f, 100, 120)]
    [InlineData(1.25f, 80, 96)]
    [InlineData(1.5f, 67, 80)]
    [InlineData(1.75f, 58, 69)]
    [InlineData(2f, 50, 60)]
    public void PickupSpeedDoesNotShortenClosedProcessing(float speed, int inside, int closed)
    {
        int finish = FarmCycle.Duration(speed);
        Assert.Equal(closed + 120, finish);
        Assert.Equal(closed + 30, FarmCycle.ImpactTick(finish, 0));
        Assert.Equal(closed + 90, FarmCycle.ImpactTick(finish, 1));
        Assert.True(FarmCycle.ImpactTick(finish, 0) - FarmCycle.SprayTicks > closed);
        for (int tick = 0; tick <= finish; ++tick)
        {
            var p = FarmCycle.At(tick, finish - FarmCycle.ProcessingTicks);
            Assert.Equal(tick >= inside, p.Inside);
            Assert.False(p.Carrying && p.Inside);
            Assert.Equal(p.Carrying && p.Drop == 0, p.CarryingFullSize);
            if (p.Pull > 0 && !p.Inside) Assert.True(p.Carrying);
            if (p.Drop > 0 && !p.Inside) Assert.True(p.DoorVisible);
            Assert.Equal(tick > 0 && tick * 36 < 34 * closed, p.ArmVisible);
            Assert.Equal(tick * 36 > 12 * closed && tick != closed, p.DoorVisible);
            Assert.Equal(tick * 36 > 12 * closed && tick * 36 < 34 * closed, p.DrawDoorsWithJaws);
            Assert.Equal(System.Math.Max(0, tick - closed), p.Closed);
        }
    }

    [Fact]
    public void CombinedPanelsExcludeStandaloneJawsAndClosedHatchEffects()
    {
        Assert.False(FarmCycle.At(12, 36).DrawDoorsWithJaws);
        Assert.True(FarmCycle.At(13, 36).DrawDoorsWithJaws);
        Assert.True(FarmCycle.At(33, 36).DrawDoorsWithJaws);
        Assert.False(FarmCycle.At(34, 36).DrawDoorsWithJaws);
        Assert.False(FarmCycle.At(66, 36).DrawDoorsWithJaws);
    }

    [Fact]
    public void FullSizeCarryStartsAfterPickupAndIncludesTheLastFrameBeforeShrinking()
    {
        Assert.False(FarmCycle.At(14, 36).CarryingFullSize);
        Assert.True(FarmCycle.At(15, 36).CarryingFullSize);
        Assert.True(FarmCycle.At(26, 36).CarryingFullSize);
        Assert.False(FarmCycle.At(27, 36).CarryingFullSize);
        Assert.False(FarmCycle.At(30, 36).CarryingFullSize);
    }

    [Fact]
    public void NativePawnAndArmShareTheClockAcrossCarryAndRelease()
    {
        Assert.False(FarmCycle.At(14, 36).Carrying);
        Assert.True(FarmCycle.At(15, 36).Carrying);
        Assert.Equal(.5f, FarmCycle.At(20, 36).Pull);
        Assert.Equal(1f, FarmCycle.At(26, 36).Pull);
        Assert.Equal(.5f, FarmCycle.At(28, 36).Drop);
        Assert.True(FarmCycle.At(29, 36).Carrying);
        Assert.True(FarmCycle.At(30, 36).Inside);
        Assert.True(FarmCycle.At(33, 36).ArmVisible);
        Assert.False(FarmCycle.At(34, 36).ArmVisible);
        Assert.Equal(120f, FarmCycle.At(2000, 36).Closed);
    }

    [Fact]
    public void FeedLevelAddsWholeBundlesAndOnlyEmptiesAtZero()
    {
        Assert.Equal(0, FarmCycle.BundleCount(0));
        Assert.Equal(1, FarmCycle.BundleCount(1f / 800));
        Assert.Equal(12, FarmCycle.BundleCount(1.1f));
        for (int i = 0; i <= 12; i++)
            Assert.Equal(i, FarmCycle.BundleCount(i / 12f));
    }

    [Fact]
    public void FoodUsesEachStacksOwnLimitAndCountsEmptyCells()
    {
        float total = FarmCycle.StackFraction(100, 200) + FarmCycle.StackFraction(75, 75);
        Assert.Equal(.375f, total / 4);
        Assert.Equal(1f, FarmCycle.StackFraction(300, 200));
        Assert.Equal(0f, FarmCycle.StackFraction(0, 0));
    }
}
