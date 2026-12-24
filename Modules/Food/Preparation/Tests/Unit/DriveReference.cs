using System;

namespace ProjectRimFactory.SAL3.Things.Assemblers;

// Evaluate the vertex outputs from the shipping CPU clocks for the offline
// timing tests. Visual equivalence also requires a run with the game renderer.
internal static class DriveReference
{
    internal static bool Sample(this GrinderMotion drive, int now, out float angle, out float feed, out float light)
    {
        angle = feed = light = 0;
        if (!drive.Clock(now, out int age, out int coast)) return false;
        double travel = age < 48 ? age * (double)age / 96 : age - 24;
        travel += Math.Min(1d, age / 48d) * coast * (1 - coast / 96d);
        angle = (float)(travel % 72 * (Math.Tau / 72));
        feed = (float)(travel % 105 / 105);
        light = Math.Min(1f, age / 18f) * (1f - coast / 48f);
        return true;
    }

    internal readonly record struct Frame(float Seconds, float Duration, float Heat, float Flame, float Drive);

    internal static Frame Sample(this FurnaceCycle furnace, int now, FurnaceKind kind = FurnaceKind.Blast)
    {
        var (seconds, duration, firing, cooling) = furnace.Clock(now);
        bool motorized = kind != FurnaceKind.Blast;
        float heat = Math.Min(1f, firing / (motorized ? 90f : 125f)) * (1f - cooling / 240f);
        float flame = kind == FurnaceKind.Induction ? 0f :
            Math.Min(1f, firing / 85f) * Math.Max(0f, 1f - cooling / 68f);
        float drive = Math.Min(1f, firing / (motorized ? 42f : 68f)) * Math.Max(0f, 1f - cooling / 36f);
        return new(seconds, duration, heat, flame, drive);
    }
}
