namespace ProjectRimFactory.Drones;

// Recheck local changes on the normal station pulse. Unknown work givers
// still get a full live pawn probe even when none of the hints change.
internal struct DroneLaunchRetry
{
    private int retryAt;
    private int delay;
    private int signature;
    private int haulSignature;
    private int checkHaulAt;

    internal readonly bool Waiting(int tick) => tick < retryAt;

    internal readonly bool Due(int tick, int current, int haul = 0) =>
        !Waiting(tick) || current != signature || tick >= checkHaulAt && haul != haulSignature;

    internal void Empty(int tick, int current, bool quiet = false, bool wide = false, int haul = 0)
    {
        // Wide areas finish an empty sweep much faster than before. Keep
        // speculative pawn probes on a separate clock, even when changes
        // in dropped items produce a series of unsuccessful early retries.
        if (wide)
        {
            delay = delay == 0 ? 540 : 1080;
            checkHaulAt = tick + 180;
        }
        else
        {
            bool unchanged = delay > 0 && signature == current && haulSignature == haul;
            delay = quiet ? 540 : unchanged ? System.Math.Min(540, delay * 2) : 180;
            checkHaulAt = tick;
        }
        signature = current;
        haulSignature = haul;
        retryAt = tick + delay;
    }
}
