using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class LegacySeedYieldTests
{
    private sealed class SeedDef
    {
        public object seed = new YieldFields();
    }

    private sealed class YieldFields
    {
        public float seedFactor = 1;
        public float baseChance = 0.6f;
        public float extraChance = 0.2f;
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void OnlyClassicNeedsMachineOutput(bool classic, bool lite, bool expected) =>
        Assert.Equal(expected, LegacySeedYield.OwnsHarvest(classic, lite));

    [Theory]
    [InlineData(0.6f, 0f, 0)]
    [InlineData(0.1f, 0.2f, 1)]
    [InlineData(0.1f, 0.1f, 2)]
    public void SecondDrawIsConditional(float first, float second, int expected)
    {
        Assert.True(LegacySeedYield.TryRead(new SeedDef(), out var yield));
        var draws = 0;
        Assert.Equal(expected, yield.Sample(() => ++draws == 1 ? first : second));
        Assert.Equal(expected == 0 ? 1 : 2, draws);
    }

    [Fact]
    public void MissingOrDisabledSeedDataCannotGenerateItems()
    {
        Assert.False(LegacySeedYield.TryRead(null, out _));
        Assert.False(LegacySeedYield.TryRead(new SeedDef { seed = "unknown" }, out _));
        Assert.False(LegacySeedYield.TryRead(new SeedDef { seed = new YieldFields { baseChance = float.NaN } }, out _));
        Assert.True(LegacySeedYield.TryRead(new SeedDef { seed = new YieldFields { seedFactor = 0 } }, out var yield));
        Assert.Equal(0, yield.Sample(() => throw new System.InvalidOperationException()));
    }
}
