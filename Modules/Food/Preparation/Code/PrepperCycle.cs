namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    // Only the drive's start and interruptions need tracking. The shader runs the motor.
    internal struct PrepperCycle
    {
        private int start, lastWorking;
        private int? stopped;
        internal bool Visible { get; private set; }
        internal readonly int Clock => stopped.HasValue ? stopped.Value - start : start;

        internal bool Update(int tick, bool loaded, bool powered, bool pending)
        {
            // A new order normally starts at the next 60-tick ingredient search.
            if (!loaded && !(Visible && powered && pending && tick - lastWorking <= 60))
            {
                this = default;
                return false;
            }

            if (!Visible) start = tick;
            Visible = true;
            if (loaded) lastWorking = tick;
            if (!powered) stopped ??= tick;
            else if (stopped.HasValue)
            {
                start += tick - stopped.Value;
                stopped = null;
            }
            return true;
        }
    }
}
