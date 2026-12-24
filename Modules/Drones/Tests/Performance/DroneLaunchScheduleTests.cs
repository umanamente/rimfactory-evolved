using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class DroneLaunchScheduleTests
{
    [Fact]
    public void SimultaneousRequestsKeepTheirTurnsAheadOfNewArrivals()
    {
        var schedule = new DroneLaunchSchedule();
        for (int i = 0; i < 100; i++) Assert.Equal(500 + i, schedule.Reserve(500));
        for (int i = 0; i < 100; i++) Assert.Equal(600 + i, schedule.Reserve(501 + i));
    }

    [Fact]
    public void AbandonedSlotsNeedNoCallbackAndAnIdleGameHasNoExtraDelay()
    {
        var schedule = new DroneLaunchSchedule();
        Assert.Equal(5, schedule.Reserve(5));
        Assert.Equal(6, schedule.Reserve(5));
        Assert.Equal(7, schedule.Reserve(6));
        Assert.Equal(200, schedule.Reserve(200));
        Assert.Equal(5, new DroneLaunchSchedule().Reserve(5));
    }
}
