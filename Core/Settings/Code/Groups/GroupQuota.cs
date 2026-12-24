namespace ProjectRimFactory.Common.MachineSettings;

internal static class GroupQuota
{
    internal static bool CanReserveRepeat(int remaining, int running) => remaining > running;
    internal static int CompleteRepeat(int remaining) => remaining > 0 ? remaining - 1 : 0;
    internal static bool CanReserveTarget(int target, int available, long inFlight) =>
        (long)target - available > inFlight;
}
