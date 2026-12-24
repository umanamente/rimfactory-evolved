using System;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    internal static class CookerTiming
    {
        // The next ordinary output check is ten ticks after a batch finishes.
        internal const int OutputInterval = 10;
        // Keep the display readable at high simulation speeds. An ordinary floor exit
        // starts before placement. A transfer to storage starts on confirmation.
        internal static float ExitPhase(double elapsed, bool transfer)
            => (float)Math.Clamp(elapsed / (transfer ? .240 : .150), 0, 1);

        internal static float Fraction(float left, float total)
        {
            if (!(total > 0) || !float.IsFinite(total) || !float.IsFinite(left)) return 0;
            return Math.Clamp(1f - left / total, 0f, 1f);
        }
    }
}
