namespace ProjectRimFactory.SAL3.Things.Assemblers
{
    internal enum TankLamp { Off, Waiting, Brewing, Full }
    internal enum TankTap { Off, Ready, Full }

    internal readonly record struct FermenterState(float Level, TankLamp Lamp, TankTap Tap, bool Powered)
    {
        // A negative level means empty. A freshly loaded batch is already visible at zero progress.
        internal static FermenterState Read(bool powered, float? progress, bool requested, bool queued, bool full)
        {
            float level = progress ?? (queued || full ? 1f : -1f);
            if (!powered) return new(level, TankLamp.Off, TankTap.Off, false);

            // A finished batch can wait at the outlet while the next one is fermenting.
            var tap = full ? TankTap.Full : queued ? TankTap.Ready : TankTap.Off;
            var lamp = full ? TankLamp.Full : progress.HasValue ? TankLamp.Brewing :
                requested && !queued ? TankLamp.Waiting : TankLamp.Off;
            return new(level, lamp, tap, true);
        }
    }
}
