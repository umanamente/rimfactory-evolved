using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class PortChoiceTests
{
    [Fact]
    public void KeepsDirectPickupOnEqualOrHigherCost()
    {
        var choice = new PortChoice(200);
        Assert.False(choice.Consider(200, 1));
        Assert.False(choice.Consider(210, 2));
    }

    [Fact]
    public void ComparesBothLegsAndReplacesAnEarlierWinner()
    {
        var choice = new PortChoice(900);
        Assert.True(choice.Consider(107 + 255, 2));
        Assert.True(choice.Consider(139 + 190, 3));
        Assert.False(choice.Consider(107 + 255, 1));
    }

    [Theory]
    [InlineData(3, 7)]
    [InlineData(7, 3)]
    public void TiedPortsUseTheSameIdInEitherOrder(int first, int second)
    {
        var choice = new PortChoice(150);
        Assert.True(choice.Consider(120, first));
        int winner = choice.Consider(120, second) ? second : first;
        Assert.Equal(3, winner);
    }
}
