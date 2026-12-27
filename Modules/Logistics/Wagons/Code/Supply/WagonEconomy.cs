using System;

namespace ProjectRimFactory.Wagons;

internal enum Module { Hold, Engine, Jacks, Tank, Tyres, Receiver, Controller, Steering, Clearing, Gateway, DroneBay, NetworkRefuel, PowerLink, Battery }

// What a level of a module gives. The wagon and its window read the same numbers.
internal static class Gain
{
    internal static int Slots(int level, bool network) => network ? 2 + level : level switch { 0 => 4, 1 => 6, 2 => 7, _ => 8 };
    internal static float Speed(int level) => level switch { 0 => 1.5f, 1 => 1.8f, 2 => 2.1f, _ => 2.3f };
    internal static int Setup(int level) => 180 - 30 * level;
    internal static int Range(int level) => level switch { 0 => 30, 1 => 36, 2 => 41, _ => 45 };
    internal static int Interval(int level) => 180 - 15 * level - (level > 0 ? 15 : 0);
    // In units of energy, like the tank.
    internal static int Battery(int level) => level switch { 0 => 20, 1 => 30, 2 => 45, _ => 60 };
    /// <summary>How far away a conduit can charge the wagon. The first battery reaches as far as any device in the game.</summary>
    internal static int WireReach(int level) => 6 + 2 * level;
    internal static int Links(int level) => 3 + level;
    internal static int DroneRadius(int level) => level == 0 ? 0 : 6 + level * 6;
}

internal readonly record struct Price(int Steel, int Silver, int Parts, int Plasteel, int Advanced, int Gold)
{
    internal static Price Purchase(int number, bool network)
    {
        int n = Math.Clamp(number, 1, 10);
        int steel = n switch { 1 => 100, 2 => 1500, 3 => 10000, 4 => 25000, _ => 50000 * (n - 4) };
        int silver = n switch { 1 => 0, 2 => 2000, 3 => 15000, 4 => 40000, _ => 80000 * (n - 4) };
        int parts = n * (n + 1);
        return network ? new Price(n == 1 ? 180 : steel * 3 / 2, silver * 5 / 4, parts + 4, n * 40, 2, 0)
                       : new Price(steel, silver, parts, 0, 0, 0);
    }

    internal static Price Upgrade(Module type) => type switch
    {
        Module.Hold => new(10000, 20000, 24, 250, 3, 50),
        Module.Engine or Module.Steering => new(8000, 16000, 24, 200, 3, 50),
        Module.Jacks or Module.Tyres => new(6000, type == Module.Tyres ? 10000 : 12000, 16, 150, 2, 25),
        Module.Tank or Module.Battery => new(5000, 12000, 16, 125, 2, 25),
        Module.Receiver => new(10000, 25000, 32, 250, 4, 75),
        Module.Controller => new(6000, 18000, 24, 200, 3, 50),
        Module.Clearing or Module.NetworkRefuel or Module.PowerLink => new(8000, 18000, 24, 200, 3, 50),
        Module.Gateway => new(10000, 30000, 32, 250, 5, 75),
        Module.DroneBay => new(15000, 30000, 32, 350, 5, 75),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    internal static int Limit(Module type, bool network) => type switch
    {
        Module.Hold => network ? 2 : 3,
        Module.Receiver or Module.Controller => network ? 2 : 0,
        Module.Tyres => network ? 0 : 2,
        Module.Steering => network ? 4 : 3,
        Module.Clearing => 1,
        Module.Gateway or Module.NetworkRefuel or Module.PowerLink => network ? 1 : 0,
        Module.DroneBay => 3,
        Module.Battery => network ? 3 : 0,
        _ => 3
    };
}
