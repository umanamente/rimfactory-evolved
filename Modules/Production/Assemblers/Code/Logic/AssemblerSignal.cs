using System;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    public enum AssemblerModel { Universal, Adaptive, Improved, Overclocked, Database }

    internal struct AssemblerSignal
    {
        private const int SweepTicks = 42;
        private int peakTick;
        private bool observed;
        internal int Level { get; private set; }

        // A skill decays between the game's 60-tick training updates. A narrow
        // release margin prevents flashing without granting an extra step early.
        internal void Update(AssemblerModel model, float reading, int tick)
        {
            int next = 0;
            if (float.IsFinite(reading) && reading > 0)
            {
                if (model == AssemblerModel.Overclocked)
                {
                    ReadOnlySpan<float> thresholds = [3, 6, 10, 15, 20];
                    while (next < thresholds.Length &&
                           reading >= thresholds[next] * (next < Level ? .9995f : 1f))
                        next++;
                }
                else if (model is AssemblerModel.Adaptive or AssemblerModel.Improved)
                {
                    next = (int)(Math.Min(1f, reading) * 8);
                    if (next < Level && reading >= Level / 8f - .0005f)
                        next = Level;
                }
            }

            // A restored machine that already knows the recipe starts fully lit.
            if (next == 8 && Level != 8)
                peakTick = observed ? tick : tick - SweepTicks;
            observed = true;
            Level = next;
        }

        internal float Sweep(int tick) => Math.Clamp((tick - peakTick) / (float)SweepTicks, 0f, 1f);
    }
}
