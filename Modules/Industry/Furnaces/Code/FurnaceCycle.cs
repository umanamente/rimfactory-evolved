using System;

namespace ProjectRimFactory.SAL3.Things.Assemblers;

// Absolute values match the drive selector in RFE_Furnace.frag.glsl.
internal enum FurnaceKind { Blast = 0, Industrial = 1, Induction = 2 }

// The heat belongs to the run, not to a single bill. Only a conclusive idle
// search may end it, including when the tick budget delayed that search.
internal sealed class FurnaceCycle
{
    internal int Started = -1;
    internal int Stopped = -1;
    internal bool Running => Started >= 0 && Stopped < 0;

    internal void Begin(int now)
    {
        if (Running) return;
        Started = now;
        Stopped = -1;
    }

    internal void Idle(int now)
    {
        if (Running) Stopped = now;
    }

    internal void Reset() => Started = Stopped = -1;

    internal static int Logs(float fraction) => (int)MathF.Ceiling(Math.Clamp(fraction, 0, 1) * 10);

    internal readonly record struct Frame(float Seconds, float Duration, int Firing, int Cooling);

    internal Frame Clock(int now)
    {
        if (Started < 0 || now < Started) return default;
        int cooling = Running ? 0 : Math.Max(0, now - Stopped);
        if (cooling >= 240) return default;

        // Only steam emission needs seconds on the CPU. Freeze firing at shutdown.
        int firing = Math.Max(0, now - Started - cooling);
        return new((now - Started) / 60f, (firing + (Running ? 90 : 0)) / 60f, firing, cooling);
    }
}
