using System;
using System.Collections.Generic;

namespace ProjectRimFactory.AnimalStation;

internal static class FarmCycle
{
    // Published during initialization, then read by both the pawn and station
    // draw phases. Never retain a pawn or carry a pose into the next frame.
    internal readonly record struct DrawSample(int Frame, int Animal, Pose Pose)
    {
        internal bool Matches(int frame, int animal) => Animal != 0 && Frame == frame && Animal == animal;
    }

    // Count only visible, full-size carries. For small groups the extra wait
    // for the engine's parallel jobs can exceed the cost of drawing directly.
    internal struct CarryBatch
    {
        private const int ParallelThreshold = 16;
        private HashSet<int> stations;
        private int frame;
        private int count;

        // Station count is an upper bound. Even with enough stations, only
        // visible animals actually being carried qualify for parallel work.
        internal void Register(int id) => (stations ??= new()).Add(id);
        internal void Unregister(int id) => stations?.Remove(id);
        internal readonly bool CanReachThreshold => stations?.Count >= ParallelThreshold;

        internal void Include(int currentFrame)
        {
            if (frame != currentFrame)
            {
                frame = currentFrame;
                count = 0;
            }
            count++;
        }

        internal readonly bool PrepareInParallel => count >= ParallelThreshold && CanReachThreshold;
    }

    internal static float StackFraction(int count, int limit) =>
        limit <= 0 ? 0 : Math.Clamp((float)count / limit, 0f, 1f);

    internal const int Bundles = 12;

    // Keep an empty rack distinct from even a small remaining portion.
    internal static int BundleCount(float fill) =>
        fill <= 0 ? 0 : Math.Clamp((int)MathF.Round(fill * Bundles), 1, Bundles);

    internal const float LegacyWork = 400f;
    internal const int ProcessingTicks = 120;
    internal const int SprayTicks = 12;
    // The closed doors shudder most strongly at 1/4 and 3/4 of processing.
    internal static int ImpactTick(int duration, int burst) =>
        duration - ProcessingTicks + ProcessingTicks * (1 + 2 * burst) / 4;

    // Snapshot the speed at pickup. The closed chamber always takes two
    // seconds of simulation time, including when the arm runs at double speed.
    internal static int Duration(float speed) =>
        (int)MathF.Ceiling(120f / Math.Clamp(speed, 1f, 2f)) + ProcessingTicks;

    // Only the native pawn renderer needs a position on the CPU. Shader time is
    // in handling units (0..36) and closed-chamber ticks (0..ProcessingTicks).
    internal readonly record struct Pose(float Time, float Closed)
    {
        public bool ArmVisible => Time is > 0 and < 34;
        public bool DoorVisible => Time is > 12 and < 36 || Closed > 0;
        public bool DrawDoorsWithJaws => DoorVisible && ArmVisible && Closed == 0;
        public bool Carrying => Time is > 14 and < 30;
        public bool CarryingFullSize => Carrying && Time <= 26;
        public bool Inside => Time >= 30;
        public float Pull => Ramp((Time - 14) / 12);
        public float Drop => Ramp((Time - 26) / 4);

        private static float Ramp(float x)
        {
            x = Math.Clamp(x, 0, 1);
            return x * x * (3 - 2 * x);
        }
    }

    internal static Pose At(int elapsed, float handlingTicks) =>
        new(elapsed * 36f / handlingTicks, Math.Clamp(elapsed - handlingTicks, 0, ProcessingTicks));
}
