using System.Linq;
using ProjectRimFactory.Wagons;
using Xunit;

namespace ProjectRimFactory.Tests;

public class WagonPowerTests
{
    [Theory]
    [InlineData(50000, 0, 0, 10000)]
    [InlineData(700, 0, 0, 700)]
    [InlineData(-300, 0, 0, 0)]
    [InlineData(-300, 100, 600, 0)]
    [InlineData(-300, 121, 600, 10000)]
    public void AWagonNeverTakesTheLastPowerOfTheColony(float surplus, float stored, float storage, float expected) =>
        Assert.Equal(expected, WagonPower.Draw(surplus, stored, storage));

    [Fact]
    public void TheFirstBatteryFillsInATenthOfADay() =>
        Assert.Equal(Gain.Battery(0), WagonPower.Gain(WagonPower.Watts, 6000), 3);

    // Otherwise a wagon that supplies a big building site stays empty beside a conduit.
    [Fact]
    public void TheFastestDeliveriesCostLessThanAConduitGives() =>
        Assert.True(WagonPower.Gain(WagonPower.Watts, Gain.Interval(Price.Limit(Module.Receiver, true))) > 1.5f * WagonPower.Delivery);

    [Fact]
    public void EveryBatteryIsBiggerAndReachesFurther() =>
        Assert.All(Enumerable.Range(0, Price.Limit(Module.Battery, true)), i => Assert.True(Gain.Battery(i + 1) > Gain.Battery(i) && Gain.WireReach(i + 1) > Gain.WireReach(i)));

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
    public void EveryLegGetsItsNearestWire()
    {
        const int width = 40, height = 20;
        var cells = new float[width * height];
        // A wire along the first half of the route, and one that is a cell too far away.
        for (int x = 0; x < 15; x++) cells[13 * width + x] = 10000;
        cells[17 * width + 30] = 10000;
        var forward = DriveMoves.For(new Chassis(2, 0, 0), new Pose(1, 10, 0, 0)).First(m => !m.Reverse && m.To(new Pose(1, 10, 0, 0)) == new Pose(2, 10, 0, 0));
        var route = Enumerable.Range(1, 32).Select(x => new DriveLeg(new Pose(x, 10, 0, 0), forward, 1, 1)).ToList();
        new WagonWires(width, height, cells, Gain.WireReach(0)).Connect(route);
        Assert.All(route.Take(12), leg => Assert.Equal(13, WagonWires.Cell(leg.Wire) / width));
        Assert.True(route.Take(12).Zip(route.Skip(1)).All(p => p.Second.Wire >= p.First.Wire));
        Assert.Equal(0, route[^5].Wire);
        Assert.Equal(-1, WagonWires.Cell(route[^5].Wire));
        // A better battery reaches that wire too.
        new WagonWires(width, height, cells, Gain.WireReach(1)).Connect(route);
        Assert.Equal(17 * width + 30, WagonWires.Cell(route[^5].Wire));
    }

    [Fact]
    public void WiresAtTheMapEdgeAreInside()
    {
        var wires = new WagonWires(8, 8, Enumerable.Range(0, 64).Select(i => i is 0 or 63 ? 10000f : 0).ToArray(), Gain.WireReach(0));
        Assert.Equal(1, wires.Nearest(0, 0));
        Assert.Equal(64, wires.Nearest(7, 7));
        Assert.Equal(0, wires.Nearest(0, 7));
    }

    [Fact]
    public void TheBatteryPaysBeforeTheTank()
    {
        Assert.Equal(2, WagonPower.Spent(5, 2));
        Assert.Equal(5, WagonPower.Spent(5, 20));
        Assert.Equal(0, WagonPower.Spent(5, 0));
    }
}
