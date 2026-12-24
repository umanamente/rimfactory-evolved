using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.Tests;

public class SlingHistoryTests
{
    [Fact]
    public void SameVelocityDoesNotRetriggerButSpeedAndCourseChangesDo()
    {
        var sling = new SlingHistory();
        var east = new DroneFlight.Step(1, 0);
        var diagonal = new DroneFlight.Step(1, -1);
        sling.Observe(80, default, 1f);
        sling.Observe(81, east, 9f);
        sling.Observe(90, east, 9f);
        sling.Observe(99, east, 15f);
        sling.Observe(114, diagonal, 13f);
        sling.Observe(122, default, 13f);
        sling.Observe(127, default, 1f);

        Assert.Equal(5, sling.Count);
        Assert.Equal(new SlingHistory.Segment(default, 0f, 122), sling[0]);
        Assert.Equal(new SlingHistory.Segment(diagonal, 13f, 114), sling[1]);
        Assert.Equal(new SlingHistory.Segment(east, 15f, 99), sling[2]);
        Assert.Equal(new SlingHistory.Segment(east, 9f, 81), sling[3]);
        Assert.Equal(default, sling[4].Step);
    }

    [Fact]
    public void HistoryIsBoundedAndDoesNotLeakBetweenLoads()
    {
        var sling = new SlingHistory();
        for (int i = 0; i < 20; i++)
            sling.Observe(i * 9, new DroneFlight.Step(1, i % 2), 9f);
        Assert.Equal(SlingHistory.Capacity, sling.Count);
        for (int i = 0; i < sling.Count; i++)
            Assert.Equal(9 * (19 - i), sling[i].Tick);

        sling.Clear();
        sling.Observe(180, new DroneFlight.Step(0, 1), 9f);
        Assert.Equal(2, sling.Count);
        Assert.Equal(default, sling[1].Step);
    }

    [Theory]
    [InlineData(101)]
    [InlineData(4)]
    public void ResumingMidFlightDoesNotInventAStartingImpulse(int now)
    {
        var sling = new SlingHistory();
        sling.Observe(55, new DroneFlight.Step(-1, 0), 9f);
        sling.Observe(64, new DroneFlight.Step(-1, 1), 13f);
        var north = new DroneFlight.Step(0, 1);
        sling.Observe(now, north, 9f);
        Assert.Equal(1, sling.Count);
        Assert.Equal(new SlingHistory.Segment(north, 9f, -1), sling[0]);
        sling.Observe(now + 5, default, 0f);
        Assert.Equal(north, sling[1].Step);
        Assert.Equal(now + 5, sling[0].Tick);
    }
}
