using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ProjectRimFactory.Wagons;
using Xunit;

namespace ProjectRimFactory.Tests;

public class WagonForecastTests
{
    private const int Width = 80, Height = 60;
    private static readonly Chassis Courier = new(2, 0, 0);

    // From left to right along z = 5, with a conduit along another row.
    private static List<DriveLeg> Drive(float charge, int row, int from = 0, int to = Width, float watts = 10000, bool plugged = false, float anywhere = 0)
    {
        var cells = new float[Width * Height];
        for (int x = from; x < to; x++) cells[row * Width + x] = watts;
        var start = WagonFreeDrive.At(new Pose(5, 5, 0, 0), Courier);
        return new WagonRouteRequest(new RouteGrid(Width, Height, new byte[Width * Height]), Courier, start, [new Pose(70, 5, 0, 0)])
        {
            Wires = new(Width, Height, cells, Gain.WireReach(0), anywhere),
            Reserves = new(charge, 0, Gain.Battery(0), Gain.Range(0), Gain.Speed(0), plugged)
        }.Run(CancellationToken.None);
    }

    private static float Cost(List<DriveLeg> route) => route.Sum(leg => leg.Cost);
    private static int Highest(List<DriveLeg> route) => route.Max(leg => leg.From.Z);
    private static WagonForecast Forecast(List<DriveLeg> route) => new(route, new DriveSchedule(route.ToArray(), Courier, Gain.Speed(0)), Gain.Range(0));

    [Fact]
    public void EnoughEnergyMeansTheShortestRoute() => Assert.Equal(5, Highest(Drive(3, 20)));

    [Fact]
    public void ATiredWagonFollowsTheConduit()
    {
        var route = Drive(1.2f, 20);
        Assert.True(Highest(route) >= 14);
        Assert.True(Cost(route) < Cost(Drive(3, 20)) * WagonForecast.LongestDetour);
        Assert.True(Forecast(route).Look(1.2f, 0, 20).Fits);
    }

    [Fact]
    public void TheShortestRouteIsKeptIfItReachesTheNextConduitInTime() =>
        // The conduit begins half way, so 40 cells of energy are enough for a trip of 65.
        Assert.Equal(5, Highest(Drive(1.4f, 9, from: 35)));

    [Fact]
    public void AConduitWithoutPowerIsNotWorthADetour()
    {
        var route = Drive(1.2f, 20, watts: WagonWires.Dead);
        Assert.Equal(5, Highest(route));
        Assert.False(Forecast(route).Look(1.2f, 0, 20).Possible);
    }

    [Fact]
    public void AConduitFarAwayIsNotWorthADetourIfWaitingHelps()
    {
        // The wagon stands at a conduit that ends soon. The other way along conduits is much too long.
        var route = Drive(.5f, 5, to: 12, plugged: true);
        var look = Forecast(route).Look(.5f, 0, 20, true);
        Assert.Equal(5, Highest(route));
        Assert.True(look.Possible && look.FirstStop > 0 && look.Wait > 0);
    }

    [Fact]
    public void LinkedStoragesGivePowerEverywhere() => Assert.Equal(5, Highest(Drive(.3f, 20, anywhere: 10000)));

    [Fact]
    public void TheWagonStopsBesideTheLastConduit()
    {
        var plan = Forecast(Drive(.5f, 5, to: 12, plugged: true));
        var route = Drive(.5f, 5, to: 12, plugged: true);
        int stop = Enumerable.Range(1, plan.Legs - 1).First(i => plan.StopsBefore(i, .5f, 20));
        Assert.True(route[stop - 1].Watts > 0 && route[stop].Watts == 0);
        Assert.All(Enumerable.Range(stop + 1, plan.Legs - stop - 1), i => Assert.False(plan.StopsBefore(i, .01f, 20)));
        // What it waits for brings it to the end, but it never waits for more than the battery holds.
        Assert.InRange(plan.Enough(stop, 20), plan.Cost - plan.CostTo(stop), plan.Cost + .3f);
        Assert.Equal(1, plan.Enough(stop, 1));
        Assert.False(plan.StopsBefore(stop, plan.Enough(stop, 20), 20));
    }

    [Fact]
    public void FuelPaysWhereTheBatteryIsTooSmall()
    {
        var plan = Forecast(Drive(3, 5, to: 12));
        Assert.False(plan.Look(.5f, 0, 1).Possible);
        Assert.True(plan.Look(.5f, 5, 1).Fits);
    }

    [Fact]
    public void CoveredCellsAreTheOnesThatFindAConduit()
    {
        var random = new Random(5);
        var cells = Enumerable.Range(0, 900).Select(_ => random.Next(60) switch { 0 => 10000f, 1 => WagonWires.Dead, _ => 0 }).ToArray();
        var wires = new WagonWires(30, 30, cells, 4);
        var covered = wires.Covered();
        for (int i = 0; i < 900; i++)
        {
            int wire = wires.Nearest(i % 30, i / 30);
            Assert.Equal(covered[i], wire > 0 && cells[wire - 1] >= WagonWires.Useful);
        }
    }
}
