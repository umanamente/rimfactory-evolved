using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class DroneGrowerOrderTests
{
    [Fact]
    public void PendingPassDoesNotMarkEitherScanComplete()
    {
        var order = new DroneGrowerOrder();
        Assert.Equal(SearchProgress.Pending, order.Observe(false, SearchProgress.Pending));
        Assert.Equal(SearchProgress.Found, order.Observe(false, SearchProgress.Found));
        Assert.Equal(SearchProgress.Pending, order.Observe(false, SearchProgress.Pending));
        Assert.Equal(SearchProgress.Found, order.Observe(true, SearchProgress.Found));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TwoLongEmptyPassesFinishEvenWhenTheFirstRetryExpires(bool sowFirst)
    {
        var order = new DroneGrowerOrder();
        var first = new DroneFieldPass(new DroneFieldMasks());
        var second = new DroneFieldPass(new DroneFieldMasks());
        const int count = 3660;
        int tick = 0;
        while (first.Advance(++tick, count, TickWorkQueue.SliceSize, i => (i, 0), (_, _) => false)) { }
        Assert.Equal(SearchProgress.Exhausted, order.Observe(sowFirst, first.Request(tick)));
        while (second.Advance(++tick, count, TickWorkQueue.SliceSize, i => (i, 0), (_, _) => false))
        {
            Assert.Equal(SearchProgress.Exhausted, order.Observe(sowFirst, first.Request(tick)));
            Assert.Equal(SearchProgress.Pending, order.Observe(!sowFirst, second.Request(tick)));
        }
        Assert.Equal(SearchProgress.Pending, first.Request(tick));
        Assert.Equal(SearchProgress.Exhausted, order.Observe(sowFirst, first.Request(tick)));
        Assert.Equal(SearchProgress.Exhausted, order.Observe(!sowFirst, second.Request(tick)));
        order = default;
        Assert.Equal(SearchProgress.Pending, order.Observe(sowFirst, first.Request(tick)));
    }

    [Fact]
    public void SowingCandidateSurvivesValidationContentionAfterHarvestExpires()
    {
        var order = new DroneGrowerOrder();
        var queue = new TickWorkQueue();
        var sow = new DroneFieldPass(new DroneFieldMasks());
        Assert.Equal(SearchProgress.Exhausted, order.Observe(false, SearchProgress.Exhausted));
        for (int i = 0; i < TickWorkQueue.MaxValidations; i++)
            Assert.True(queue.TryValidate(new object(), 150));
        sow.Advance(150, 1, 1, _ => (42, 0), (_, _) => true);
        Assert.False(queue.TryValidate(sow, 150));
        Assert.Equal(SearchProgress.Exhausted, order.Observe(false, SearchProgress.Pending));
        Assert.Equal(SearchProgress.Found, order.Observe(true, sow.Request(158)));
        Assert.True(queue.TryValidate(sow, 158));
        Assert.True(sow.TrySelect(0, 0, out var cell));
        Assert.Equal((42, 0), cell);
    }
}
