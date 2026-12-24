using System;

namespace ProjectRimFactory.Industry.Machines
{
    // Offline reference for the two breaker modes in RFE_Industry.vert.glsl.
    internal static partial class BreakerMotion
    {
        internal const int Closed = -1;
        internal const int Dark = 16;
        private const int ResetStart = 17, FrameCount = 40;
        private const int FlashPeriod = 5;
        internal const int SparkFrames = 12, SparkVariants = 8;

        internal static int SparkFrame(int pose, float elapsed, int thingId, int blade)
        {
            // Both resting poses have an open gap, regardless of the warning lamp.
            if (pose != Warning && pose != Dark) return -1;

            // Independent clocks with a short, varying delay before each burst.
            // Derive the phase from the building ID without consuming game RNG.
            int tick = Math.Max(0, (int)(elapsed * FramesPerSecond) - Warning);
            int period = blade == 0 ? 17 : 19;
            int slot = tick / period;
            int sequence = blade == 0 ? slot + thingId : 5 * slot + 3 * thingId + 1;
            int variant = sequence & (SparkVariants - 1);
            ReadOnlySpan<byte> delays = blade == 0 ? [0, 4, 1, 5, 2, 0, 5, 3] : [6, 3, 7, 0, 5, 1, 7, 4];
            int age = tick % period - delays[variant];
            return age >= 0 && age < SparkFrames ? variant * SparkFrames + age : -1;
        }

        internal static int Frame(bool on, bool tripped, bool waiting, float elapsed)
        {
            int step = Step(elapsed);
            if (on)
                return step < FrameCount - ResetStart ? ResetStart + step : Closed;

            if (step < Warning)
            {
                // A deliberate shutdown lifts the blades without an electrical arc.
                if (tripped) return step;
                return ResetStart + (Warning - step) * 20 / Warning;
            }

            // At 30 fps, three bright and two dark frames give six flashes per second.
            return !waiting || step % FlashPeriod < 3 ? Warning : Dark;
        }
    }
}
