using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Reflection;
using Module = ProjectRimFactory.Wagons.Module;
using System.Xml.Linq;
using ProjectRimFactory.Wagons;
using Xunit;

namespace ProjectRimFactory.Tests;

public class WagonTests
{
    private static Vehicle Car(int id, int x = 0) =>
        new(id, x, 5, 6, 2, true, true, true, true, 0, 1.5f, [], [], [], [], false, false, []);

    [Fact]
    public void PurchaseQuoteUsesMapCountAndUpgradesAreIndependent()
    {
        Assert.Equal(new[] { 100, 1500, 10000, 25000, 50000, 100000 },
            Enumerable.Range(1, 6).Select(i => Price.Purchase(i, false).Steel));
        Assert.True(Price.Purchase(3, true).Steel > Price.Purchase(3, false).Steel);
        Assert.Equal(Price.Purchase(10, true), Price.Purchase(100, true));
        Assert.Equal(0, Price.Limit(Module.Receiver, false));
        Assert.Equal(4, Price.Limit(Module.Steering, true));
        Assert.Equal(3, Price.Limit(Module.Steering, false));
        Assert.Equal(0, Price.Limit(Module.NetworkRefuel, false));
        Assert.Equal(1, Price.Limit(Module.NetworkRefuel, true));
        Assert.Equal(10, (int)Module.DroneBay);
        Assert.Equal(11, (int)Module.NetworkRefuel);
        Assert.All(Enum.GetValues<Module>(), m => Assert.True(Price.Upgrade(m).Steel >= 5000));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AnimatedEndpointsAgreeWithTheNextOccupancy(int model)
    {
        for (int level = 0; level <= (model == 1 ? 3 : 4); level++)
            for (int d = 0; d < 4; d++)
                foreach (int delta in level == 4 && model == 3 ? new[] { 0, 1, 3 } : new[] { 0 })
                {
                    var car = new Chassis(model, level, 0);
                    var p = new Pose(20, 20, d, (d + delta) % 4);
                    Assert.Equal(p, Pose.Decode(p.Index(52), 52));
                    foreach (var move in RouteSearch.Moves(car, p))
                    {
                        var end = move.To(p);
                        for (int i = 0; i < (car.Flex ? car.Length : 1); i++)
                            foreach (int t in new[] { 0, 1 })
                            {
                                var pose = t == 0 ? p : end;
                                var expected = car.Flex ? pose.Part(i) : pose.Centre(car);
                                var sample = move.Sample(t, i);
                                Assert.True((sample.Centre + p.Head - expected).Length < .00001, $"{car} {p} {move.Kind} {i} t={t}");
                                var axis = Pose.Axes[i == car.Length - 1 ? pose.B : pose.D];
                                Assert.True((Point2.Axis(sample.Angle) - axis).Length < .00001);
                            }
                        foreach (var pose in new[] { p, end })
                            for (int i = 0; i < (car.Wide ? 4 : car.Length); i++)
                            {
                                var cell = (car.Wide ? pose.Head + new Point2(i & 1, i >> 1) : pose.Part(i)) - p.Head;
                                Assert.Contains(new StepCell((int)cell.X, (int)cell.Z), move.Mask);
                            }
                    }
                }
    }

    [Fact]
    public void ShuntReversesAndSteeringKeepsPivot()
    {
        var p = new Pose(0, 0, 0, 0);
        var m = RouteSearch.Moves(new(1, 0, 0), p).Single(x => x.Kind == Move.ShuntLeft);
        Assert.True(m.Sample(.33).Roll > m.Sample(.58).Roll);
        Assert.True(m.Sample(.8).Roll > m.Sample(.58).Roll);
        Assert.Contains(RouteSearch.Moves(new(2, 4, 0), p), s => s.Kind == Move.SpinLeft);
        Assert.DoesNotContain(RouteSearch.Moves(new(1, 2, 0), p), s => s.Kind == Move.SpinLeft);
    }

    [Theory]
    [InlineData(1, 3, false)]
    [InlineData(2, 3, false)]
    [InlineData(3, 3, false)]
    [InlineData(2, 4, true)]
    [InlineData(3, 4, true)]
    public void OnlyArticulatedChassisCanFollowOneCellElbow(int model, int level, bool reachable)
    {
        var cells = Enumerable.Repeat(RouteGrid.Blocked, 121).ToArray();
        for (int i = 1; i <= 8; i++) cells[11 + i] = cells[i * 11 + 8] = 0;
        cells[11 + 5] = RouteGrid.Door;
        var grid = new RouteGrid(11, 11, cells);
        var car = new Chassis(model, level, 0);
        var search = new RouteSearch(grid, car, new(3, 1, 0, 0), p => p.X == 8 && p.Z == 8, p => 0);
        while (!search.Done) search.Advance(5);
        Assert.Equal(reachable, search.Result != null);
        Assert.False(grid.CanPark(car, new(5, 1, 0, 0)));
        Assert.False(grid.CanPark(car, new(8, 2, 1, 0)));
    }

    [Fact]
    public void ShortWagonFitsLandingWhereLongOneCannotStop()
    {
        var grid = new RouteGrid(6, 1, [0, 0, 0, RouteGrid.Door, 0, 0]);
        var end = new Pose(5, 0, 0, 0);
        Assert.True(grid.CanPark(new(2, 0, 0), end));
        Assert.False(grid.CanPark(new(3, 0, 0), end));
        Assert.False(grid.CanPark(new(1, 0, 0), end));
    }

    [Fact]
    public void ManualAndHybridStockRespectCapacityThresholdsAndFilters()
    {
        var v = Car(1) with { Drive = false, Pins = [new(1, 20, 70, 75)], Cargo = new() { [1] = 25 }, Exclude = [3] };
        Demand[] jobs = [new(0, 5, 2, 195, 75, true, 30), new(1, 5, 3, 100, 75, true, 31), new(50, 5, 4, 10, 75, false, 55)];
        var choice = Assert.Single(WagonPlanner.Plan([v], jobs));
        Assert.Equal(0, choice.X);
        Assert.Equal(25, choice.Targets[1]);
        Assert.Equal(75, choice.Targets[2]);
        Assert.Equal(2, choice.Targets.Count);
        var manual = v with { Auto = false, Pins = [new(1, 20, 70, 75, true)] };
        Assert.Equal(70, Assert.Single(Assert.Single(WagonPlanner.Plan([manual], jobs)).Targets).Value);
    }

    [Fact]
    public void FleetDividesWorkButCanShareLargeDemand()
    {
        Vehicle[] fleet = [Car(1), Car(2, 70)];
        Demand[] jobs = [new(10, 5, 1, 70, 75, true, 60), new(60, 5, 2, 70, 75, true, 60)];
        Assert.Equal(new[] { 10, 60 }, WagonPlanner.Plan(fleet, jobs).Select(d => d.X));
        var large = WagonPlanner.Plan(fleet, [new(35, 5, 1, 237, 75, true, 80)]);
        Assert.Equal(237, large.Sum(d => d.Targets[1]));
        var incoming = WagonPlanner.Plan(fleet, jobs, arriving: [new(10, 6, 6, new() { [1] = 70 })]);
        Assert.DoesNotContain(incoming, d => d.Targets.ContainsKey(1));
    }

    [Fact]
    public void SharedSourcesCannotBeSpentTwiceOrBelowReserve()
    {
        var depot = new Depot(12, 5, new() { [1] = 60 });
        var fleet = new[] { 1, 2 }.Select(i => Car(i) with { Remote = true, Wireless = true, Depots = [depot] }).ToArray();
        var plan = WagonPlanner.Plan(fleet, [new(12, 5, 1, 180, 75, true, 60)]);
        Assert.Equal(55, plan.Sum(d => d.Targets.GetValueOrDefault(1)));
        Assert.Equal(60, depot.Stock[1]);
        Assert.Single(plan, d => d.X == 12);
    }

    [Fact]
    public void ASecondTruckPrefersAnUnservedLargeSite()
    {
        var fleet = new[] { Car(1), Car(2) };
        Demand[] jobs = [new(22, 5, 1, 25000, 75, false, 60), new(0, 28, 1, 50000, 75, false, 65)];
        var orders = WagonPlanner.Plan(fleet, jobs);
        Assert.Equal(2, orders.Select(o => (o.X, o.Z)).Distinct().Count());
        Assert.All(orders, o => Assert.Equal(150, o.Targets[1]));
    }

    [Fact]
    public void OutstandingWirelessOrdersFollowTheMovingWagon()
    {
        var store = new Depot(1, 10, new() { [1] = 65 });
        var waiting = Car(1) with { Remote = true, Wireless = true, Depots = [store] };
        Demand[] needs = [new(0, 5, 1, 200, 75, true, 60)];
        var moving = new Commitment(60, 50, 5, new() { [1] = 70 }, [store], new() { [1] = 25 });
        var order = Assert.Single(WagonPlanner.Plan([waiting], needs, arriving: [moving]));
        Assert.Equal(10, order.Targets[1]);
        Assert.Equal(65, store.Stock[1]);
    }

    [Fact]
    public async Task AShortJobFarAwayDoesNotJustifyDispatchEvenOnWorker()
    {
        var v = Car(1);
        var result = await WagonPlanner.Run([v], [new(140, 5, 1, 5, 75, false, 80)], true, CancellationToken.None);
        Assert.Equal(0, Assert.Single(result).X);
        Assert.Empty(result[0].Targets);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WagonPlanner.Run([v], [], true, new CancellationToken(true)));
    }

    [Fact]
    public void TechnologyAndArchitectEntriesAgree()
    {
        var root = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ModRoot").Value;
        var projects = XDocument.Load(Path.Combine(root, "Defs/ResearchProjectDefs/ResearchProjects_Wagons.xml"))
            .Root.Elements().ToDictionary(d => d.Element("defName").Value);
        var buildings = XDocument.Load(Path.Combine(root, "Defs/ThingDefs_Buildings/Buildings_Wagons.xml")).Root;
        Assert.Equal("Placed", buildings.Element("DesignatorDropdownGroupDef").Element("iconSource").Value);
        foreach (var def in buildings.Elements("ThingDef").Where(d => d.Element("researchPrerequisites") != null))
        {
            string key = def.Element("researchPrerequisites").Element("li").Value;
            var project = projects[key];
            Assert.Equal("PRF_StorageResearch", project.Attribute("ParentName").Value);
            Assert.Contains(key == "RFE_WagonLogistics" ? "PRF_Crates" : "PRF_StorageIO_II", project.Element("prerequisites").Elements().Select(t => t.Value));
            Assert.True(File.Exists(Path.Combine(root, "Textures", def.Element("uiIconPath").Value + ".png")));
        }
    }
}
