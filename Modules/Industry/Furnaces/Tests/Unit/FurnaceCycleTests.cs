using ProjectRimFactory.SAL3.Things.Assemblers;
using Xunit;

namespace ProjectRimFactory.Tests;

public class FurnaceCycleTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(60)]
    [InlineData(135)]
    public void NextOrderKeepsHeatAndParticleClockWhileAwaitingIngredientSearch(int gap)
    {
        var cycle = new FurnaceCycle();
        cycle.Begin(100);
        var before = cycle.Sample(4100);
        for (int tick = 1; tick <= gap; ++tick)
        {
            var frame = cycle.Sample(4100 + tick);
            Assert.Equal(1f, frame.Heat);
            Assert.Equal(1f, frame.Flame);
            Assert.Equal(1f, frame.Drive);
            Assert.True(frame.Duration > frame.Seconds);
        }
        cycle.Begin(4100 + gap);
        Assert.Equal(100, cycle.Started);
        Assert.Equal(before.Seconds + gap / 60f, cycle.Sample(4100 + gap).Seconds, 4);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PoweredFurnacesKeepHeatAndFanPhaseThroughASecondSlagBill(bool induction)
    {
        var kind = induction ? FurnaceKind.Induction : FurnaceKind.Industrial;
        var cycle = new FurnaceCycle();
        cycle.Begin(100);
        Assert.Equal(1f, cycle.Sample(142, kind).Drive);
        Assert.Equal(1f, cycle.Sample(190, kind).Heat);
        for (int tick = 370; tick <= 420; ++tick)
        {
            if (tick == 400) cycle.Begin(tick);
            var frame = cycle.Sample(tick, kind);
            Assert.Equal((tick - 100) / 60f, frame.Seconds);
            Assert.True(frame.Duration > frame.Seconds);
            Assert.Equal(1f, frame.Heat);
            Assert.Equal(induction ? 0f : 1f, frame.Flame);
            Assert.Equal(1f, frame.Drive);
        }
        cycle.Idle(700);
        var stopped = cycle.Sample(736, kind);
        Assert.Equal(0f, stopped.Drive);
        Assert.True(stopped.Heat > 0);
        Assert.Equal(!induction, stopped.Flame > 0);
        Assert.Equal(default, cycle.Sample(940, kind));
    }

    [Fact]
    public void IdleStopsBellowsBeforeFlameAndLetsEmbersCool()
    {
        var cycle = new FurnaceCycle();
        cycle.Begin(40);
        cycle.Idle(500);
        cycle.Idle(560);
        Assert.False(cycle.Running);
        var coast = cycle.Sample(560);
        Assert.Equal(0, coast.Drive);
        Assert.True(coast.Flame > 0);
        Assert.True(coast.Duration < coast.Seconds);
        Assert.Equal(0, cycle.Sample(600).Flame);
        Assert.True(cycle.Sample(600).Heat > 0);
        Assert.Equal(default, cycle.Sample(740));
        cycle.Begin(800);
        Assert.Equal(0, cycle.Sample(800).Heat);
        Assert.Equal(1, cycle.Sample(1000).Heat);
        cycle.Reset();
        Assert.Equal(default, cycle.Sample(1001));
    }

    [Fact]
    public void ShortOrderCannotContinueHeatingOnceIdle()
    {
        var cycle = new FurnaceCycle();
        cycle.Begin(0);
        cycle.Begin(20);
        cycle.Idle(30);
        Assert.InRange(cycle.Sample(30).Heat, .01f, .5f);
        Assert.True(cycle.Sample(65).Heat < cycle.Sample(30).Heat);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(.001f, 1)]
    [InlineData(.1f, 1)]
    [InlineData(.5f, 5)]
    [InlineData(.51f, 6)]
    [InlineData(1, 10)]
    [InlineData(1.1f, 10)]
    public void WoodPileUsesCapacityAndKeepsLastLogUntilEmpty(float fraction, int count)
    {
        Assert.Equal(count, FurnaceCycle.Logs(fraction));
    }
}
