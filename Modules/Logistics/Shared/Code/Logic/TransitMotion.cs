using System;

namespace ProjectRimFactory.AutoMachineTool;

internal readonly record struct ArmRoute(int Input, int Output)
{
    // RimWorld carries the facing through construction. Only the bend needs saving.
    public int Facing => (Input + 2) & 3;
    public int Bend => (Output - Facing + 4) & 3;
    public static ArmRoute FromFacing(int facing, int offset, bool sides, bool right = false) =>
        new((facing + 2) & 3, (facing + (offset < 0 ? TransitMotion.DefaultOutput(sides, right) : offset)) & 3);

    public ArmRoute Swap() => new(Output, Input);
    public ArmRoute At(bool take, int dir) => take
        ? dir == Output ? Swap() : new(dir, Output)
        : dir == Input ? Swap() : new(Input, dir);
}

internal static class TransitMotion
{
    internal const int Period = 10000;
    internal static int DefaultOutput(bool sides, bool right) => sides ? right ? 1 : 3 : 0;

    internal static bool ValidOutput(int offset) => offset is -1 or 0 or 1 or 3;

    // The tick manager can be up to one tick ahead of real time. A short
    // repeating clock keeps the fractional part precise even on old colonies.
    internal static float Clock(int tick, float remainder) =>
        tick % Period + Math.Clamp(remainder, -1, 0);

    internal static float Travel(int tick, float start, float initial, float rate, int epoch = 0)
    {
        float elapsed = (tick / Period - epoch) * (float)Period + (tick % Period - start);
        return Math.Clamp(initial + Math.Max(0, elapsed) * rate, 0, 1);
    }

    internal static float Ease(float value)
    {
        float t = Math.Clamp(value, 0, 1);
        return t * t * (3 - 2 * t);
    }

    // A stack that a machine takes from a belt slides on at about the speed of a basic belt.
    // One that already waits at the machine still needs a moment to disappear.
    internal static int IntakeTicks(float distance) => 14 + (int)MathF.Round(26 * Math.Clamp(distance, 0, 2));

    internal static int Turn(int from, int to) => ((to - from + 5) & 3) - 1;

    // Local coordinates along the incoming and outgoing headings of a quarter turn.
    internal static (float Incoming, float Outgoing) Corner(float u)
    {
        float angle = Math.Clamp(u, 0, 1) * (MathF.PI / 2);
        return ((MathF.Sin(angle) - 1) * .5f, (1 - MathF.Cos(angle)) * .5f);
    }

    /// <summary>
    /// The whole pose of a second-level arm. Matches the arm modes of RFE_TransitSprite.vert.glsl.
    /// An empty arm goes back from 1 to 0 and waits there with a shorter reach.
    /// </summary>
    internal static (float Angle, float Radius, float Grip) Arm(int from, int to, float t, bool carrying)
    {
        t = Math.Clamp(t, 0, 1);
        int delta = Turn(from, to);
        float f = Ease(carrying ? (t - .16f) / .76f : t);
        float radius = 1 - (Math.Abs(delta) == 2 ? .245f : .115f) * MathF.Sin(f * MathF.PI);
        float stroke = carrying ? Ease(t / .08f) : f;
        return ((from + delta * f) * 90, radius * (.79f + .21f * stroke),
            carrying ? Ease((t - .05f) / .11f) * (1 - Ease((t - .92f) / .08f)) : 0);
    }

    internal static (float Angle, float Radius) Reach(int from, int to, float t)
    {
        int delta = Turn(from, to);
        float f = Ease((t - .16f) / .76f);
        return ((from + delta * f) * 90, 1 - (delta == 2 ? .245f : .115f) * MathF.Sin(f * MathF.PI));
    }
}

/// <summary>
/// The way of one stack over its belt, from 0 at the center to 1 at the center of the next cell.
/// The simulation moves a stack once per cell, at a tick that is known in advance. The picture is timed to
/// arrive at exactly that tick with the speed of the belt, so it neither waits for the handoff nor jumps.
/// Matches cargoTravel in RFE_TransitPath.glsl.
/// </summary>
/// <param name="From">Position at the start.</param>
/// <param name="Speed">Speed at the start, in cells per tick. The approach continues it.</param>
/// <param name="Span">Length of the move in ticks.</param>
/// <param name="Rate">Speed at the handoff. Zero if the stack comes to rest instead.</param>
/// <param name="Rest">The place at the end. Only a late handoff lets the stack roll past it.</param>
internal readonly record struct CargoMotion(float From, float Speed, float Span, float Rate, float Rest)
{
    // The way a stack still rolls when its path is suddenly blocked, and past a handoff that is late.
    private const float Roll = .1f;
    // A blocked stack moves back at about a third of the belt speed.
    private const float ReturnPace = .3f;

    internal static CargoMotion Still(float at) => new(at, 0, 1, 0, at);

    // A stack from a much faster belt would otherwise brake too hard and almost stop halfway.
    internal static CargoMotion Arrive(float from, float speed, int ticks, float rate)
    {
        ticks = Math.Max(1, ticks);
        if (from < .5f) speed = Math.Min(speed, 2 * (1 - from) / ticks);
        // Do not pull a stack back for an instant. The next belt continues from where it is.
        return new(from, speed, ticks, rate, ticks < 8 ? Math.Max(1, from) : 1);
    }

    internal static CargoMotion Settle(float from, float speed, float rest, float pace)
    {
        float way = rest - from;
        float span = way < 0 ? Math.Max(.6f, (Roll - way) / ReturnPace) : Rolls(speed, way) ? .6f : Math.Min(.6f + .9f * way, 3 * way);
        return new(from, speed, span / pace, 0, rest);
    }

    internal static CargoMotion Brake(float from, float speed) =>
        speed > 0 ? new(from, speed, 8, 0, from + Roll) : Still(from);

    private static bool Rolls(float speed, float way) => speed > 0 && way < .15f;

    internal float At(float elapsed)
    {
        // The displayed clock can be up to one tick behind the handoff.
        if (elapsed <= 0) return From + Speed * Math.Max(elapsed, -1);
        float u = Math.Min(elapsed / Span, 1);
        float ease = u * u * (3 - 2 * u);
        float back = 1 - u;
        if (Rate == 0 && Rolls(Speed, Rest - From))
            return From + Roll * (1 - MathF.Exp(-Speed * elapsed / Roll)) + (Rest - From - Roll) * ease;
        // A late handoff slows the stack down gently instead of stopping it.
        return From + (Rest - From) * ease + Span * u * back * (Speed * back - Rate * u)
            + Roll * (1 - MathF.Exp(-Rate * Math.Max(0, elapsed - Span) / Roll));
    }

    internal float SpeedAt(float elapsed) => 4 * (At(elapsed + .125f) - At(elapsed - .125f));

    /// <summary>
    /// A stack turns smoothly on a table instead of stopping at its center. It rolls on a little in the old
    /// direction while it already picks up speed in the new one. Matches cargoPosition in RFE_TransitPath.glsl.
    /// </summary>
    internal static (float Incoming, float Outgoing) Table(float t)
    {
        if (t <= 0) return (t, 0);
        float rest = 1 - t / .4f, u = (t - .1f) / .9f;
        return (t < .4f ? t * rest * rest : 0,
            t >= 1 ? t : u <= 0 ? 0 : u * u * (3 - 2 * u) + .9f * u * u * (u - 1));
    }
}

// All belt surfaces share one short visual cycle. Cargo follows the simulation
// clock above, including when the game runs many ticks per rendered frame.
internal struct BeltClock
{
    private const double ResponseSeconds = .12;
    private double cycle, rate;
    internal readonly float Cycle => (float)cycle;

    internal void Advance(float seconds, float tickRate)
    {
        if (!(tickRate > 0) || !(seconds > 0)) return;
        // Normal, fast and superfast. Night speed and debug boosts share the cap.
        double target = tickRate <= 1 ? .30 : tickRate <= 3 ? .375 : .45;
        double dt = Math.Min(seconds, .05);
        if (rate == 0) rate = target;

        // Integrate a smooth speed change without rescaling elapsed time.
        double next = target + (rate - target) * Math.Exp(-dt / ResponseSeconds);
        cycle += target * dt + (rate - next) * ResponseSeconds;
        cycle -= Math.Floor(cycle);
        rate = next;
    }

    // Match RFE_TransitBelt.vert.glsl when freezing a jammed or unpowered strip.
    internal readonly float Phase(int tier)
    {
        float turns = Cycle * (tier + 1);
        return turns - MathF.Floor(turns);
    }
}
