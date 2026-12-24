using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.Tests;

public class PickupMessageTests
{
    [Theory]
    [InlineData(true, false, 75, 5, 75, "Count", 5)]
    [InlineData(true, false, 75, 75, 12, "Count", 12)]
    [InlineData(true, false, 75, 0, 75, "Some", 0)]
    [InlineData(true, false, 75, 75, 0, "Some", 0)]
    [InlineData(true, false, 75, -1, 75, "Some", 0)]
    [InlineData(true, false, 75, 75, 75, "Whole", 0)]
    [InlineData(true, false, 5, 10, 75, "Whole", 0)]
    [InlineData(true, false, 1, 1, 75, "Single", 0)]
    [InlineData(true, true, 75, 5, 75, "InUse", 0)]
    [InlineData(false, false, 75, 5, 75, "Unknown", 0)]
    public void ExplainPickup(bool named, bool inUse, int stack, int request, int space, string expected, int count)
    {
        var result = PickupDescription.Describe(named, inUse, stack, request, space);
        Assert.Equal(expected, result.Message.ToString());
        Assert.Equal(count, result.Count);
    }
}
