using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class DroneEmptyFieldTests
{
    [Fact]
    public void LargeEmptyPrefixUsesOnlyABoundedPartOfTheSkipBudget()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        int probes = 0;
        Assert.True(pass.Advance(0, 10000, 16, i => (i, 0), (_, _) => throw new System.Exception(),
            empty: _ => { probes++; return true; }, wide: true));
        Assert.Equal(80, probes);
        int first = -1, checkedCells = 0;
        Assert.True(pass.Advance(1, 10000, 16, i => (i, 0), (x, _) =>
        {
            if (first < 0) first = x;
            checkedCells++;
            return true;
        }, empty: i => i < 141, wide: true));
        Assert.Equal(141, first);
        Assert.Equal(16, checkedCells);
    }

    [Fact]
    public void ManualBoundariesAndCheapRejectionsShareOneSkipAllowance()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        int last = -1;
        Assert.True(pass.Advance(0, 4096, 16, i => (i, 0), (_, _) => false,
            skip: i => { last = i; return i >= 64; }, empty: _ => true, wide: true));
        Assert.Equal(256, last);
        Assert.True(pass.Advance(1, 4096, 16, i => (i, 0), (x, _) => x == 256, wide: true));
        Assert.True(pass.TrySelect(0, 0, out var next));
        Assert.Equal((256, 0), next);
    }

    [Fact]
    public void WideSearchKeepsEditsAndDenseCropBoundaries()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        pass.Changed(10, 0);
        int calls = 0;
        Assert.True(pass.Advance(0, 5000, 16, i => (i, 0), (x, _) =>
        {
            calls++;
            return calls == 1 || x == 11;
        }, empty: _ => throw new System.Exception(), wide: true));
        Assert.Equal(16, calls);
        Assert.True(pass.TrySelect(10, 0, out var target));
        Assert.Equal((11, 0), target);
    }

    [Fact]
    public void EmptyFieldRetryNeverMasksNewWorkOrAnUnobservedProvider()
    {
        DroneLaunchRetry retry = default;
        retry.Empty(10, 42, quiet: true, wide: true);
        Assert.True(retry.Due(11, 99));
        Assert.False(retry.Due(549, 42));
        Assert.True(retry.Due(550, 42));
        retry.Empty(550, 42, quiet: true, wide: true);
        Assert.True(retry.Due(551, 43));
        Assert.False(retry.Due(1629, 42));
        Assert.True(retry.Due(1630, 42));
        retry.Empty(1630, 43);
        Assert.True(retry.Due(1810, 43));
    }

    [Fact]
    public void QuietNonGrowingStationsRetainTheNormalUpperBound()
    {
        DroneLaunchRetry retry = default;
        for (int tick = 0; tick < 3000; tick += 540)
        {
            Assert.True(retry.Due(tick, 7));
            retry.Empty(tick, 7, quiet: true);
            Assert.False(retry.Due(tick + 539, 7));
            Assert.True(retry.Due(tick + 1, 8));
        }
    }

    [Fact]
    public void HaulBurstsCannotDelayOrdersOrSuppressTheNextCheck()
    {
        DroneLaunchRetry retry = default;
        retry.Empty(40, 11, wide: true, haul: 7);
        Assert.False(retry.Due(41, 11, 8));
        Assert.True(retry.Due(41, 12, 8));
        for (int tick = 42; tick < 220; tick++) Assert.False(retry.Due(tick, 11, tick));
        Assert.True(retry.Due(220, 11, 8));
        retry.Empty(220, 11, wide: true, haul: 8);
        Assert.False(retry.Due(399, 11, 9));
        Assert.True(retry.Due(400, 11, 9));
        Assert.False(retry.Due(1299, 11, 8));
        Assert.True(retry.Due(1300, 11, 8));

        retry.Empty(1300, 11, haul: 8);
        Assert.True(retry.Due(1301, 11, 9));
        Assert.True(retry.Due(1840, 11, 8));
        retry = default;
        Assert.True(retry.Due(1301, 11, 8));
    }

    [Fact]
    public void FarManualAreaResumesExactlyAtFirstAllowedCell()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        const int size = 62500, target = 62496;
        int probes = 0, inspections = 0, tick = 0;
        int Jump(int start, int end)
        {
            Assert.InRange(end - start, 1, 1024);
            while (start < end && start < target) { probes++; start++; }
            return start;
        }
        bool Inspect(int x, int z) { inspections++; return true; }
        bool more;
        do
        {
            probes = 0;
            more = pass.Advance(tick++, size, 16, i => (i % 250, i / 250), Inspect,
                skip: i => i != target, wide: true, skipOutside: Jump);
            Assert.InRange(probes, 0, 1024);
            Assert.True(tick < 64);
        } while (more);
        Assert.Equal(1, inspections);
        Assert.True(pass.TrySelect(0, 0, out var found));
        Assert.Equal((246, 249), found);
    }

    [Fact]
    public void AreaRevisionResetsTheCursorAndAChangedCellStillRunsFirst()
    {
        var pass = new DroneFieldPass(new DroneFieldMasks());
        Assert.True(pass.Advance(1, 4000, 16, i => (i, 0), (_, _) => false,
            wide: true, skipOutside: (_, end) => end));
        pass.Clear();
        pass.Changed(2600, 0);
        int calls = 0;
        Assert.True(pass.Advance(2, 4000, 16, i => (i, 0), (x, _) =>
        {
            if (calls++ == 0) Assert.Equal(2600, x);
            return x == 12;
        }, wide: true, skipOutside: (start, end) =>
        {
            Assert.Equal(0, start);
            Assert.Equal(15 * 64, end);
            return 12;
        }));
        Assert.Equal(15, calls);
        Assert.True(pass.TrySelect(0, 0, out var next));
        Assert.Equal((12, 0), next);
    }

    [Fact]
    public void AChangingPauseCacheDoesNotAlterWideFieldResults()
    {
        var direct = new DroneFieldPass(new DroneFieldMasks());
        var cached = new DroneFieldPass(new DroneFieldMasks());
        const int size = 90000;
        static bool Outside(int i) => i < 10530 || i % 3 == 0;
        static int Jump(int i, int end)
        {
            while (i < end && Outside(i)) i++;
            return i;
        }
        static bool Live(int x, int z) => (x + z * 300) % 337 == 0;
        static (int X, int Z) Cell(int i) => (i % 300, i / 300);
        int hits = 0;
        for (int tick = 0; tick < 6000; tick++)
        {
            bool ready = tick % 7 < 4;
            bool Empty(int i) => ready ? i % 337 != 0 : !Live(i % 300, i / 300);
            bool a = direct.Advance(tick, size, 16, Cell, Live, Outside, i => i % 337 != 0, true, Jump);
            bool b = cached.Advance(tick, size, 16, Cell, Live, Outside, Empty, true, Jump);
            Assert.Equal(a, b);
            bool found = direct.TrySelect(5, 10, out var x);
            Assert.Equal(found, cached.TrySelect(5, 10, out var y));
            if (found)
            {
                Assert.Equal(x, y);
                direct.Remove(x.X, x.Z, tick);
                cached.Remove(y.X, y.Z, tick);
                hits++;
            }
            if (!a && !direct.HasTargets)
            {
                int expected = 0;
                for (int i = 0; i < size; i += 337) if (!Outside(i)) expected++;
                Assert.Equal(expected, hits);
                return;
            }
        }
        Assert.Fail("The wide field did not finish.");
    }
}
