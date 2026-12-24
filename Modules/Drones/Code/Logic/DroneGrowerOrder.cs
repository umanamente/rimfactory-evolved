using ProjectRimFactory.Common;

namespace ProjectRimFactory.Drones;

// An empty pass is conclusive for the current assignment, even if the other
// pass takes longer than the retry interval. Otherwise two long scans can
// keep restarting each other before a lower-priority work giver gets a turn.
internal struct DroneGrowerOrder
{
    private bool harvested;
    private bool sown;

    internal readonly bool Completed(bool sowing) => sowing ? sown : harvested;

    internal SearchProgress Observe(bool sowing, SearchProgress status)
    {
        ref bool completed = ref (sowing ? ref sown : ref harvested);
        if (status == SearchProgress.Exhausted) completed = true;
        return completed ? SearchProgress.Exhausted : status;
    }
}
