using ProjectRimFactory.Common.MachineSettings;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class GroupQuotaTests
{
    [Fact]
    public void LastIterationIsReservedUntilCompletionOrCancellation()
    {
        int remaining = 2;
        int running = 0;
        Assert.True(GroupQuota.CanReserveRepeat(remaining, running++));
        Assert.True(GroupQuota.CanReserveRepeat(remaining, running++));
        Assert.False(GroupQuota.CanReserveRepeat(remaining, running));
        running--; // Cancellation releases the reservation without consuming the quota.
        Assert.True(GroupQuota.CanReserveRepeat(remaining, running));
        running++;
        remaining = GroupQuota.CompleteRepeat(remaining);
        running--;
        Assert.False(GroupQuota.CanReserveRepeat(remaining, running));
        remaining = GroupQuota.CompleteRepeat(remaining);
        Assert.Equal(0, remaining);
        Assert.False(GroupQuota.CanReserveRepeat(remaining, 0));
        Assert.Equal(0, GroupQuota.CompleteRepeat(int.MinValue));
    }

    [Theory]
    [InlineData(100, 92, 8L, false)]
    [InlineData(100, 92, 7L, true)]
    [InlineData(100, 100, 0L, false)]
    [InlineData(int.MaxValue, int.MaxValue - 1, 4294967296L, false)]
    public void TargetCountIncludesAlreadyReservedProducts(int target, int current, long inFlight, bool expected)
    {
        Assert.Equal(expected, GroupQuota.CanReserveTarget(target, current, inFlight));
    }
}
