using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ProjectRimFactory.Industry.Drills;

public enum DrillModel { AugerMkI, PulseMkI, PulseMkII, Plasma }

// One bit per game tick, newest first. Only transitions write to the history.
// The longest shutdown plus the last chip flight fits in 160 ticks.
[InlineArray(5)]
internal struct DrillHistory
{
    private uint first;
}

internal struct DrillSignal
{
    internal DrillHistory History;
    internal int Edge, Epoch;
    internal bool On;
    private bool initialized;

    // Integer-tick samples of lampLevel in RFE_DrillSignal.glsl. The shader's
    // per-machine speed cancels out of edgeAge / stepTime.
    internal static int LampTicks(DrillModel model) => model switch
    {
        DrillModel.PulseMkII => 10,
        DrillModel.Plasma => 14,
        _ => 7
    };

    // Sections use the same history as the indicator shader. The low 14
    // bits count previous on ticks. Bit 14 is the destination.
    internal readonly uint LampCommand(DrillModel model) =>
        (History[0] & 0x3fffu) | (On ? 1u << 14 : 0u) | ((uint)LampTicks(model) << 16);

    internal bool Set(bool on, int tick)
    {
        if (initialized && On == on && tick >= Edge) return false;
        int elapsed = tick - Edge;
        if (!initialized || elapsed < 0 || (on && elapsed >= 180))
        {
            History = default;
            Epoch = tick;
            initialized = true;
        }
        else if (elapsed > 0)
        {
            uint fill = On ? uint.MaxValue : 0u;
            int skip = Math.Min(5, elapsed / 32);
            int shift = elapsed & 31;
            for (int i = 4; i >= 0; i--)
            {
                int j = i - skip;
                uint hi = j >= 0 ? History[j] : fill;
                uint lo = j > 0 ? History[j - 1] : fill;
                History[i] = shift == 0 ? hi : (hi << shift) | (lo >> (32 - shift));
            }
        }
        Edge = tick;
        On = on;
        return true;
    }
}

// std430 record consumed by RFE_DrillSignal.glsl. Use uint fields so the
// command bits survive even when they spell a NaN in floating point.
[StructLayout(LayoutKind.Sequential)]
internal struct DrillInstance
{
    internal Vector4 Position;
    internal uint Command, Epoch, Settings, Oldest;
    internal uint Recent, Prior, Older, Earlier;

    internal DrillInstance(Vector4 position, uint settings, in DrillSignal signal)
    {
        Position = position;
        Command = (uint)signal.Edge | (signal.On ? 0x80000000u : 0u);
        Epoch = (uint)signal.Epoch;
        Settings = settings;
        Oldest = signal.History[4];
        Recent = signal.History[0];
        Prior = signal.History[1];
        Older = signal.History[2];
        Earlier = signal.History[3];
    }
}
