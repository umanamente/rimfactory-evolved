using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests;

public sealed class StorageCoolingTests
{
    private static int Steps(ref float now, float target, float room, bool powered)
    {
        int steps = 0;
        for (float before = float.NaN; before != now; steps++)
        {
            Assert.True(steps < 1000);
            before = now;
            now = StorageCooling.Step(now, target, room, powered);
        }
        return steps - 1;
    }

    [Fact]
    public void FoodFreezesQuicklyAndStaysFrozenForAWhileWithoutPower()
    {
        float now = 21;
        Assert.InRange(Steps(ref now, -10, 21, true), 1, 12);
        Assert.Equal(-10, now);
        for (int i = 0; i < 19; i++) now = StorageCooling.Step(now, -10, 21, false);
        Assert.True(now < 0);
        Steps(ref now, -10, 21, false);
        Assert.Equal(21, now);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACoolerNeverHeats(bool powered)
    {
        float now = -5;
        Steps(ref now, 30, -20, powered);
        Assert.Equal(-20, now);
    }
}
