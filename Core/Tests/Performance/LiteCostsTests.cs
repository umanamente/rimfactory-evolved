using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class LiteCostsTests
{
    [Fact]
    public void NestedMaterialsAreMultipliedAndMergedWithoutMutatingSourceEntries()
    {
        var steel = "Steel";
        var arm = "Arm";
        var frame = "Frame";
        var direct = (part: steel, count: 7);
        var material = (part: steel, count: 5);
        var bill = LiteCosts.ExpandCosts<string>([direct, (arm, 3)],
            new() { [arm] = [(frame, 2)], [frame] = [material] });
        var total = Assert.Single(bill);
        Assert.Equal(steel, total.part);
        Assert.Equal(37, total.count);
        Assert.Equal(7, direct.count);
        Assert.Equal(5, material.count);
    }

    [Fact]
    public void CycleDoesNotProduceAPartialBill()
    {
        var a = "A";
        var b = "B";
        Assert.Null(LiteCosts.ExpandCosts<string>([(a, 1)],
            new() { [a] = [(b, 1)], [b] = [(a, 1)] }));
    }

    [Fact]
    public void ExcessiveQuantityLeavesTheOriginalBillInPlace()
    {
        var a = "A";
        var b = "B";
        Assert.Null(LiteCosts.ExpandCosts<string>([(a, int.MaxValue)], new() { [a] = [(b, 2)] }));
    }
}
