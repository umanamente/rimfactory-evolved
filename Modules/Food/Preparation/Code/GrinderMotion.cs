using System;

namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    // The motor belongs to a production run. A new bill only resets the work meter.
    internal struct GrinderMotion
    {
        private const int RampTicks = 48;
        private int start, stop;
        internal bool Running { get; private set; }
        private bool braking;

        internal void Start(int now)
        {
            if (Running) return;
            start = now;
            Running = true;
            braking = false;
        }

        internal void Idle(int now)
        {
            if (!Running) return;
            stop = now;
            Running = false;
            braking = true;
        }

        internal readonly bool Clock(int now, out int age, out int coast)
        {
            coast = braking ? Math.Clamp(now - stop, 0, RampTicks) : 0;
            age = Math.Max(0, (braking ? stop : now) - start);
            if (!Running && (!braking || coast == RampTicks)) return false;
            // After ramp-up both drives repeat every LCM(72,105) ticks.
            // Reduce before float conversion even for very old running orders.
            if (age >= RampTicks) age = RampTicks + (age - RampTicks) % 2520;
            return true;
        }
    }
}
