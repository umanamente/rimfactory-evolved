namespace ProjectRimFactory.AnimalStation
{
    // A harvest owns one visual cycle, shorter than the 250-tick scan interval.
    internal static partial class ShearMotion
    {
        internal const int Duration = 230;
        // Stable across redraws, without consuming any of the simulation's random stream.
        internal static uint Seed(int machine, int animal, int tick)
        {
            unchecked
            {
                uint x = (uint)machine * 0x9e3779b9u ^ (uint)animal * 0x85ebca6bu ^ (uint)tick;
                x = (x ^ (x >> 16)) * 0x7feb352du;
                x = (x ^ (x >> 15)) * 0x846ca68bu;
                return x ^ (x >> 16);
            }
        }

        // The first 13 bits select path, delay and width. Keep the separate
        // 16-bit particle seed exact when passing both as shader floats.
        internal static int PathBits(uint seed) => (int)(seed & 8191);
        internal static int ParticleBits(uint seed) => (int)(seed >> 16);
        internal const int RetractionTicks = 32;
        internal static bool Visible(int age, int detached, uint seed)
        {
            int elapsed = age - (int)((seed >> 2) & 7);
            return elapsed is > 0 and < 222 && detached < RetractionTicks;
        }
    }
}
