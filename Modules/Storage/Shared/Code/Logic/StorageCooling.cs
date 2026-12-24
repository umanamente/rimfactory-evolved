using System;

namespace ProjectRimFactory.Storage;

// Temperature inside a refrigerated building, advanced once per rare tick.
internal static class StorageCooling
{
    internal const float CoolingPerStep = 3f, WarmingPerStep = .5f;

    // A cooler never heats. Below the target temperature the contents are as cold as the room.
    internal static float Step(float now, float target, float room, bool powered)
    {
        float goal = powered ? Math.Min(target, room) : room;
        return now > goal ? Math.Max(goal, now - CoolingPerStep) : Math.Min(goal, now + WarmingPerStep);
    }
}
