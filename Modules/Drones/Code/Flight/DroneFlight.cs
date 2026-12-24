namespace ProjectRimFactory.Drones;

// Visual history only. It is deliberately absent from saves and pathfinding.
internal struct DroneFlight
{
    internal readonly record struct Step(int X, int Z);
    internal Step Current { get; private set; }
    internal Step Previous { get; private set; }
    internal Step Earlier { get; private set; }
    internal int Changed { get; private set; }
    internal int PreviousChange { get; private set; }
    internal int LastSeen { get; private set; }
    private bool observed;

    internal int? LaunchTick;
    internal bool Returned { get; set; }

    // Positive on pickup, negative on delivery. Offset by one so zero means no event.
    internal int CargoChange { get; private set; }

    // The item may already be on the map while the airframe is descending.
    internal float CargoHeight { get; private set; }

    internal void ObserveCargo(int tick, float height)
    {
        bool loaded = height > 0f;
        if (loaded) CargoHeight = height;
        // Stop submitting the carrier uniforms once the descent has finished.
        if (CargoChange < 0 && tick + CargoChange >= 24) CargoChange = 0;
        if (loaded != (CargoChange > 0))
            CargoChange = loaded ? tick + 1 : -tick - 1;
    }

    internal void Observe(int tick, int x, int z, bool finalCell, float costLeft)
    {
        if (tick < LastSeen) CargoChange = 0;
        // Retire the event after a full launch interval. The shader owns its timing.
        if (LaunchTick is int launch && (tick < launch || tick - launch >= 60)) LaunchTick = null;
        // Begin braking before the path is cleared, even for Touch destinations.
        var step = finalCell && costLeft <= 5f ? default : new Step(x, z);
        if (!observed || tick - LastSeen > 24 || tick < LastSeen)
        {
            Earlier = Previous = Current = step;
            PreviousChange = Changed = tick;
            observed = true;
        }
        else if (step != Current)
        {
            Earlier = Previous;
            Previous = Current;
            PreviousChange = Changed;
            Current = step;
            Changed = tick;
        }
        LastSeen = tick;
    }
}

// One opening per station, shared by all incoming drones.
internal struct HatchApproach
{
    // Tune the cultivator here. Each remaining path step counts as one cell,
    // including diagonals. Fractional values use progress along the current step.
    internal const float OpenDistanceCells = 2f;

    internal static bool InRange(int nodesLeft, float progress) =>
        nodesLeft > 0 && nodesLeft - progress <= OpenDistanceCells;

    internal int FirstTick { get; private set; }
    internal int CloseTick { get; private set; }

    internal bool Signal(int tick, float stepCostLeft)
    {
        // The final step into a building can be much slower than open ground.
        // Cover the current step plus a handoff to the landing animation.
        // Only refresh near expiry, even with multiple simultaneous returns.
        const int refreshLead = 8;
        const int landingOverlap = 15;
        if (tick < FirstTick || tick >= CloseTick) FirstTick = tick;
        else if (CloseTick - tick > refreshLead) return false;
        CloseTick = tick + System.Math.Max(0, (int)stepCostLeft) + landingOverlap;
        return true;
    }
}
