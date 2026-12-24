using System;

namespace ProjectRimFactory.Drones;

// Reserve consecutive ticks in arrival order. Keep no station references:
// a cancelled or despawned station simply leaves one unused tick.
internal sealed class DroneLaunchSchedule
{
    private int next;

    internal int Reserve(int tick)
    {
        int slot = Math.Max(tick, next);
        next = slot + 1;
        return slot;
    }
}
