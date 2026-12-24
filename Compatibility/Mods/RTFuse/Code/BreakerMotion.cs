using System;

namespace ProjectRimFactory.Industry.Machines;

// The switch controls the return to normal drawing and when sparks are possible.
// Individual atlas frames and the two independent spark clocks run on the GPU.
internal static partial class BreakerMotion
{
    internal const int Warning = 15;
    internal const int FramesPerSecond = 30;
    internal static int Step(float elapsed) => (int)(Math.Max(0, elapsed) * FramesPerSecond);
    internal static bool ClosedAt(bool on, int step) => on && step >= 23;
    internal static bool OpenAt(bool on, int step) => !on && step >= Warning;
}
