using System;

namespace ProjectRimFactory.Industry.Machines
{
    internal static class MachineMotion
    {
        internal static float Ramp(float p, float a, float b)
        {
            float u = Math.Clamp((p - a) / (b - a), 0, 1);
            return u * u * (3 - 2 * u);
        }

        internal static float PrintScale(int cells, float drawing) =>
            Math.Clamp(.55f + .2f * MathF.Log2(Math.Max(1, cells)) +
                .125f * MathF.Log2(Math.Max(1, drawing)), .55f, 1f);

        // Mix out the shared low bits of jobs starting at fixed tick intervals.
        internal static int Variant(int seed, int count)
        {
            uint hash = unchecked((uint)seed);
            hash = unchecked((hash ^ (hash >> 16)) * 0x7feb352dU);
            hash = unchecked((hash ^ (hash >> 15)) * 0x846ca68bU);
            return (int)((hash ^ (hash >> 16)) % (uint)count);
        }

        internal static float TurnsPerSecond(float rate) =>
            rate >= 6 ? .5625f : rate >= 5 ? .515625f : rate >= 3 ? .45f : .3375f;

        // Keep the press stroke and the assembler's quarter turn legible on fast forward.
        internal static float AdvanceCycle(float phase, float seconds, float rate)
        {
            float frequency = rate >= 5 ? .5f : rate >= 3 ? .375f : rate > 0 ? .25f : 0;
            phase += seconds * frequency;
            return phase - MathF.Floor(phase);
        }
    }

    // Keep the current cut after the scoring lines appear. Repartition only
    // the remaining work when the player changes speed, including mid-stroke.
    internal struct MasonStroke
    {
        internal float Start, End;
        internal int From, Target, Step;
        internal readonly float Phase(float progress) =>
            Math.Clamp((progress - Start) / Math.Max(.00001f, End - Start), 0, 1);
        internal readonly int Stage(float progress) => Phase(progress) >= .4f ? Target : From;

        private void Schedule(float position, float phase, int step)
        {
            Step = step;
            Target = (From / step + 1) * step;
            int remaining = (4 - Target) / step + 1;
            float span = (1 - position) / (remaining - phase);
            Start = position - span * phase;
            End = remaining == 1 ? 1 : Start + span;
        }

        internal void Update(float progress, float speed)
        {
            int step = speed >= 5 ? 4 : speed >= 3 ? 2 : 1;
            if (Target == 0)
                Schedule(0, 0, step);
            while (progress >= End && Target < 4)
            {
                From = Target;
                Schedule(End, 0, step);
            }
            float phase = Phase(progress);
            if (Step != step && phase < .273f)
                Schedule(progress, phase, step);
        }
    }
}
