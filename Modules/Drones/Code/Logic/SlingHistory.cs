namespace ProjectRimFactory.Drones;

// The renderer only records changes to the path. Velocity, impulses and
// pendulum motion are evaluated by the vertex shader in game time.
internal sealed class SlingHistory
{
    internal const int Capacity = 7;
    internal readonly record struct Segment(DroneFlight.Step Step, float Cost, int Tick);
    private readonly Segment[] segments = new Segment[Capacity];
    internal Segment this[int index] => segments[index];
    internal int Count { get; private set; }
    private int lastSeen;

    internal void Clear() => Count = 0;

    internal void Observe(int tick, DroneFlight.Step step, float cost)
    {
        if (step == default) cost = 0;
        if (Count == 0 || tick < lastSeen || tick - lastSeen > 24)
        {
            // Never play the old impulse when the camera returns to a loaded drone.
            segments[0] = new Segment(Count == 0 ? default : step, Count == 0 ? 0 : cost, -1);
            Count = 1;
        }
        lastSeen = tick;
        if (segments[0].Step == step && segments[0].Cost == cost) return;
        if (Count < Capacity) Count++;
        for (int i = Count - 1; i > 0; i--) segments[i] = segments[i - 1];
        segments[0] = new Segment(step, cost, tick);
    }
}
