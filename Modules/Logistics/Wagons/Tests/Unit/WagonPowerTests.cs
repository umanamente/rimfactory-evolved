using ProjectRimFactory.Wagons;
using Xunit;

namespace ProjectRimFactory.Tests;

public class WagonPowerTests
{
    [Theory]
    [InlineData(5000, 0, 0, 2000)]
    [InlineData(700, 0, 0, 700)]
    [InlineData(-300, 0, 0, 0)]
    [InlineData(-300, 100, 600, 0)]
    [InlineData(-300, 121, 600, 2000)]
    public void AWagonNeverTakesTheLastPowerOfTheColony(float surplus, float stored, float storage, float expected) =>
        Assert.Equal(expected, WagonPower.Draw(surplus, stored, storage));

    [Fact]
    public void AnEmptyBatteryFillsInHalfADay()
    {
        Assert.Equal(WagonPower.Capacity, WagonPower.Gain(WagonPower.Watts, 30000), 3);
        Assert.Equal(WagonPower.Capacity * WagonPower.WattDaysPerUnit, WagonPower.Watts / 2, 3);
    }

    [Theory]
    // amount returned, paid in all, paid by the battery, returned to the battery
    [InlineData(3, 10, 0, 0)]
    [InlineData(3, 10, 10, 3)]
    [InlineData(3, 10, 6, 0)]
    [InlineData(5, 10, 6, 1)]
    [InlineData(10, 10, 6, 6)]
    public void ElectricityNeverComesBackAsFuel(float amount, float paid, float paidCharge, float expected) =>
        Assert.Equal(expected, WagonPower.Returned(amount, paid, paidCharge), 4);

    [Fact]
    public void TheBatteryPaysBeforeTheTank()
    {
        Assert.Equal(2, WagonPower.Spent(5, 2));
        Assert.Equal(5, WagonPower.Spent(5, 20));
        Assert.Equal(0, WagonPower.Spent(5, 0));
    }
}
