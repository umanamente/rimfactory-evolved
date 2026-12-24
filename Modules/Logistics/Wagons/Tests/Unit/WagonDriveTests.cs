using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ProjectRimFactory.Wagons;
using Xunit;

namespace ProjectRimFactory.Tests;

public class WagonDriveTests
{
    private static RouteGrid Open(int width = 50, int height = 50) => new(width, height, new byte[width * height]);

    private static List<DriveLeg> Find(RouteGrid grid, Chassis car, Pose start, Func<Pose, bool> goal)
    {
        var search = new DriveSearch(grid, car, start, goal, _ => 0);
        while (!search.Done) search.Advance(2048);
        return search.Result;
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 3)]
    [InlineData(2, 0)]
    [InlineData(2, 4)]
    [InlineData(3, 0)]
    [InlineData(3, 4)]
    public void DiagonalTripAndScheduleAreContinuous(int model, int grade)
    {
        var car = new Chassis(model, grade, 0);
        var grid = Open();
        var legs = Find(grid, car, new(12, 12, 1, 1), p => p.X == 30 && p.Z == 30);
        Assert.NotNull(legs);
        Assert.Contains(legs, s => s.From.D >= 4 || s.Step.End.D >= 4);
        var schedule = new DriveSchedule(legs.ToArray(), car, 1.5);
        Assert.True(double.IsFinite(schedule.Duration));
        for (int i = 0; i < legs.Count - 1; i++)
            for (int section = 0; section < (car.Flex ? car.Length : 1); section++)
            {
                var a = schedule.Sample(i, schedule.End(i), section, out var ayaw);
                var b = schedule.Sample(i + 1, schedule.Start(i + 1), section, out var byaw);
                Assert.True((a.Centre - b.Centre).Length < .0001, $"{model} {grade} leg {i} section {section}");
                Assert.True(Math.Abs(DriveGeometry.Delta(a.Angle, b.Angle)) < .0001);
                Assert.Equal(a.Roll, b.Roll, 5);
                Assert.Equal(ayaw, byaw, 5);
            }
        foreach (var leg in legs)
            Assert.True(DriveSearch.Terrain(grid, car, leg.From, leg.Step) > 0);
    }

    [Fact]
    public void DiagonalSpeedUsesEuclideanLength()
    {
        var car = new Chassis(1, 0, 0);
        var diagonal = DriveMoves.For(car, new(0, 0, 4, 4)).Single(m => m.Id == 100);
        var straight = DriveMoves.For(car, new(0, 0, 0, 0)).Single(m => m.Id == 100);
        Assert.Equal(Math.Sqrt(2), diagonal.Length, 5);
        Assert.Equal(1, straight.Length, 5);
        var legs = Enumerable.Range(0, 18).Select(i => new DriveLeg(new(i, i, 4, 4), diagonal, (float)diagonal.Length, 1)).ToArray();
        var plan = new DriveSchedule(legs, car, 1.5);
        Assert.Equal(Math.Sqrt(2) / 1.5, plan.End(8) - plan.Start(8), 5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void WideWagonCanTurnInsideFourCellHall(int steering)
    {
        const int width = 30, height = 10;
        var cells = Enumerable.Repeat(RouteGrid.Blocked, width * height).ToArray();
        for (int z = 3; z <= 6; z++) for (int x = 1; x < width - 1; x++) cells[z * width + x] = 0;
        var grid = new RouteGrid(width, height, cells);
        var car = new Chassis(1, steering, 0);
        var legs = Find(grid, car, new(10, 3, 1, 1), p => p.X == 22 && p.Z == 4);
        Assert.NotNull(legs);
        Assert.All(legs, l => Assert.True(DriveSearch.Terrain(grid, car, l.From, l.Step) > 0));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void FoldingStillFitsDoorAndOneCellElbow(int model)
    {
        var cells = Enumerable.Repeat(RouteGrid.Blocked, 121).ToArray();
        for (int i = 1; i <= 8; i++) cells[11 + i] = cells[i * 11 + 8] = 0;
        cells[16] = RouteGrid.Door;
        var path = Find(new(11, 11, cells), new(model, 4, 0), new(3, 1, 0, 0), p => p.X == 8 && p.Z == 8);
        Assert.NotNull(path);
        Assert.Contains(path, l => l.Step.Folding);
    }

    [Fact]
    public void RewriteSuffixPreservesCurrentPoseAndVelocityAndReloadsExactly()
    {
        var car = new Chassis(1, 0, 0);
        var straight = DriveMoves.For(car, new Pose(0, 0, 0, 0)).Single(m => m.Id == 100);
        var oldRoute = Enumerable.Range(0, 14).Select(i => new DriveLeg(new Pose(i + 3, 15, 0, 0), straight, 1, 1)).ToArray();
        var schedule = new DriveSchedule(oldRoute, car, 1.5);
        int active = 4, join = 7;
        double t = schedule.Start(active) + .24;
        var start = oldRoute[join].From;
        var replacement = Find(Open(), car, start, p => p.X == 26 && p.Z == 21);
        Assert.NotNull(replacement);
        var combined = oldRoute.Take(join).Concat(replacement).ToArray();
        var next = new DriveSchedule(combined, car, 1.5, schedule, active, t);
        Assert.True(next.Valid);
        for (double dt = -.01; dt <= .01; dt += .001)
        {
            var a = schedule.Sample(active, t + dt, 0, out double ay);
            var b = next.Sample(active, t + dt, 0, out double by);
            Assert.True((a.Centre - b.Centre).Length < .0001);
            Assert.Equal(a.Roll, b.Roll, 6);
        }
        var resumed = new DriveSchedule(combined, car, 1.5, savedTimes: next.ExportTimes(), savedSpeeds: next.ExportSpeeds());
        Assert.Equal(next.Duration, resumed.Duration);
        var pose = resumed.Sample(active, t, 0, out _);
        Assert.Equal(next.Sample(active, t, 0, out _), pose);
        Assert.Equal(next.ExportTimes(), resumed.ExportTimes());
    }

    [Fact]
    public void TooLateReversalRequiresLaterJunction()
    {
        var car = new Chassis(1, 0, 0);
        var moves = DriveMoves.For(car, new Pose(0, 0, 0, 0));
        var forward = moves.Single(m => m.Id == 100);
        var reverse = moves.Single(m => m.Id == 101);
        var oldRoute = Enumerable.Range(0, 10).Select(i => new DriveLeg(new Pose(i + 3, 10, 0, 0), forward, 1, 1)).ToArray();
        var schedule = new DriveSchedule(oldRoute, car, 1.5);
        var late = oldRoute.Take(4).Append(new DriveLeg(oldRoute[4].From, reverse, 1, 1)).ToArray();
        var next = new DriveSchedule(late, car, 1.5, schedule, 3, schedule.End(3) - .02);
        Assert.False(next.Valid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void CaravanCanApproachSideDoorFromFiveCellHall(int steering)
    {
        const int width = 23, height = 30;
        var cells = Enumerable.Repeat(RouteGrid.Blocked, width * height).ToArray();
        for (int z = 1; z < height - 1; z++)
        {
            for (int x = 1; x <= 7; x++) cells[z * width + x] = 0;
            for (int x = 9; x <= 13; x++) cells[z * width + x] = 0;
            for (int x = 15; x <= 21; x++) cells[z * width + x] = 0;
        }
        cells[14 * width + 8] = cells[14 * width + 14] = RouteGrid.Door;
        var car = new Chassis(3, steering, 0);
        var grid = new RouteGrid(width, height, cells);
        var path = Find(grid, car, new Pose(11, 10, 1, 1), p => p.X == 4 && p.Z == 14 && p.D == 2);
        Assert.NotNull(path);
        Assert.Contains(path, s => s.Step.Mask.Any(c => s.From.X + c.X == 8 && s.From.Z + c.Z == 14));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    [InlineData(1, 2)]
    [InlineData(1, 3)]
    [InlineData(2, 0)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    [InlineData(2, 3)]
    [InlineData(2, 4)]
    [InlineData(3, 0)]
    [InlineData(3, 1)]
    [InlineData(3, 2)]
    [InlineData(3, 3)]
    [InlineData(3, 4)]
    public void FreeLaneChangeAndFractionalRecovery(int model, int grade)
    {
        var car = new Chassis(model, grade, 0);
        var grid = Open();
        var start = new Pose(12, 12, 0, 0);
        var goal = new Pose(19, 13, 0, 0);
        var path = WagonFreeDrive.Plan(grid, car, WagonFreeDrive.At(start, car), [goal], CancellationToken.None);
        Assert.NotNull(path);
        Assert.Contains(path, p => p.Step.IsFree);
        Assert.True(path.Count > 1);
        var mid = WagonFreeDrive.At(path[0], car, path[0].Step.Length * .61);
        Assert.False(WagonFreeDrive.TryLattice(mid, car, out _));
        var resumed = WagonFreeDrive.Plan(grid, car, mid, [goal], CancellationToken.None);
        Assert.NotNull(resumed);
        Assert.True(resumed.Count > 0);
        var first = WagonFreeDrive.At(resumed[0], car, 0);
        for (int i = 0; i < mid.Length; i++)
        {
            Assert.True((mid[i].Centre - first[i].Centre).Length < .0001);
            Assert.True(Math.Abs(DriveGeometry.Delta(mid[i].Angle, first[i].Angle)) < .0001);
        }
        var last = resumed[^1];
        Assert.True(WagonFreeDrive.TryLattice(WagonFreeDrive.At(last, car, last.Step.Length), car, out var dock));
        Assert.Equal(goal, dock);
        Assert.All(resumed, leg => Assert.True(DriveSearch.Terrain(grid, car, leg.From, leg.Step) >= 0));

        var schedule = new DriveSchedule(path.ToArray(), car, 1.5);
        var restored = path.Select(leg => leg.Step.IsFree ? leg with
        {
            Step = DriveMotion.RestoreFree(car, leg.Step.End, leg.Step.SaveFree())
        } : leg).ToArray();
        var loaded = new DriveSchedule(restored, car, 1.5, savedTimes: schedule.ExportTimes(), savedSpeeds: schedule.ExportSpeeds());
        Assert.Equal(schedule.Duration, loaded.Duration);
        for (int i = 0; i < path.Count; i++)
        {
            double t = (schedule.Start(i) + schedule.End(i)) * .5;
            for (int section = 0; section < mid.Length; section++)
                Assert.Equal(schedule.Sample(i, t, section, out _), loaded.Sample(i, t, section, out _));
        }
    }

    [Fact]
    public void HybridLocalSearchSteersAroundAnObstruction()
    {
        var car = new Chassis(2, 2, 0);
        var grid = Open(34, 25);
        for (int z = 8; z <= 12; z++) grid.Cells[z * grid.Width + 14] = RouteGrid.Blocked;
        var start = WagonFreeDrive.At(new Pose(10, 10, 0, 0), car);
        var goal = new Pose(19, 10, 0, 0);
        Assert.Null(WagonFreeDrive.Local(grid, car, start, [goal], CancellationToken.None, 0));
        var path = WagonFreeDrive.Local(grid, car, start, [goal], CancellationToken.None);
        Assert.NotNull(path);
        Assert.True(path.Count > 2);
        Assert.All(path, leg => Assert.True(DriveSearch.Terrain(grid, car, leg.From, leg.Step) >= 0));
        var last = path[^1];
        Assert.True(WagonFreeDrive.TryLattice(WagonFreeDrive.At(last, car, last.Step.Length), car, out var dock));
        Assert.Equal(goal, dock);
    }

    [Fact]
    public void RoadCutterChoosesDetourAndChargesEachRequiredTreeOnce()
    {
        const int width = 34, height = 25;
        int index = 12 * width + 15;
        var car = new Chassis(2, 2, 0);
        var start = WagonFreeDrive.At(new Pose(10, 12, 0, 0), car);
        Pose[] goals = [new(21, 12, 0, 0)];
        var cells = new byte[width * height];
        cells[index] = RouteGrid.Tree;
        var open = new RouteGrid(width, height, cells, new() { [index] = 18 });
        var detour = WagonFreeDrive.Plan(open, car, start, goals, CancellationToken.None);
        Assert.NotNull(detour);
        Assert.Equal(0, detour.Sum(leg => leg.Clearing));

        var corridor = Enumerable.Repeat(RouteGrid.Blocked, width * height).ToArray();
        for (int x = 1; x < width - 1; x++) corridor[12 * width + x] = 0;
        corridor[index] = RouteGrid.Tree;
        var narrow = new RouteGrid(width, height, corridor, new() { [index] = 18 });
        var route = WagonFreeDrive.Plan(narrow, car, start, goals, CancellationToken.None);
        Assert.NotNull(route);
        Assert.Equal(18, route.Sum(leg => leg.Clearing));
        Assert.Null(WagonFreeDrive.Plan(narrow.WithoutTrees(), car, start, goals, CancellationToken.None));
    }
}
